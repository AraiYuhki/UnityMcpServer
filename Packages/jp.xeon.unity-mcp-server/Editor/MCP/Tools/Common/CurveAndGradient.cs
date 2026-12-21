using System;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityMcp.Tools.Build;

namespace UnityMcp.Tools.Common
{
    /// <summary>
    /// カーブとグラデーションを JSON から読み、短い文字列で表す。
    /// カーブは [{time,value}]、グラデーションは [{time,color}] で、色の透明度もキーになる。
    /// </summary>
    public static class CurveAndGradient
    {
        private const int MaxGradientKeys = 8;

        /// <summary>傾きを省いたキーの間は直線でつなぐ（自動で滑らかにすると、指定した値を行き過ぎるため）</summary>
        public static AnimationCurve ParseCurve(JToken token)
        {
            if (!IsKeyArray(token, "value"))
            {
                throw new InvalidOperationException(
                    "A curve is an array of keys: [{\"time\":0,\"value\":0},{\"time\":1,\"value\":1}] (inTangent/outTangent optional, linear without them).");
            }

            var keys = token.OrderBy(key => key.Value<float>("time")).ToArray();
            var frames = keys.Select((key, i) => new Keyframe(
                key.Value<float>("time"),
                key.Value<float>("value"),
                key.Value<float?>("inTangent") ?? Slope(keys, i - 1),
                key.Value<float?>("outTangent") ?? Slope(keys, i)));
            return new AnimationCurve(frames.ToArray());
        }

        public static Gradient ParseGradient(JToken token)
        {
            if (!IsKeyArray(token, "color"))
            {
                throw new InvalidOperationException(
                    "A gradient is an array of keys: [{\"time\":0,\"color\":\"#FFFFFFFF\"},{\"time\":1,\"color\":\"#FFFFFF00\"}]. Alpha fades too.");
            }

            if (token.Count() > MaxGradientKeys)
            {
                throw new InvalidOperationException($"A gradient has at most {MaxGradientKeys} keys.");
            }

            var keys = token.Select(key => (Time: key.Value<float>("time"), Color: JsonVector.ReadColor(key["color"]))).ToArray();
            var gradient = new Gradient();
            gradient.SetKeys(
                keys.Select(key => new GradientColorKey(key.Color, key.Time)).ToArray(),
                keys.Select(key => new GradientAlphaKey(key.Color.a, key.Time)).ToArray());
            return gradient;
        }

        public static string Format(AnimationCurve curve)
        {
            return "Curve " + string.Join(", ", curve.keys.Select(key => $"{Number(key.time)}:{Number(key.value)}"));
        }

        /// <summary>色と透明度のキーの時刻をまとめ、それぞれの時刻での色を並べる</summary>
        public static string Format(Gradient gradient)
        {
            var times = gradient.colorKeys.Select(key => key.time)
                .Concat(gradient.alphaKeys.Select(key => key.time))
                .Distinct()
                .OrderBy(time => time);
            return "Gradient " + string.Join(", ", times.Select(time => $"{Number(time)}:#{ColorUtility.ToHtmlStringRGBA(gradient.Evaluate(time))}"));
        }

        private static bool IsKeyArray(JToken token, string valueName)
        {
            return token is JArray { Count: > 0 } array
                   && array.All(key => key is JObject && key["time"] != null && key[valueName] != null);
        }

        /// <summary>index 番目のキーから次のキーまでの傾き。端では0</summary>
        private static float Slope(JToken[] keys, int index)
        {
            if (index < 0 || index + 1 >= keys.Length)
            {
                return 0f;
            }

            var duration = keys[index + 1].Value<float>("time") - keys[index].Value<float>("time");
            return duration > 0f ? (keys[index + 1].Value<float>("value") - keys[index].Value<float>("value")) / duration : 0f;
        }

        private static string Number(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
