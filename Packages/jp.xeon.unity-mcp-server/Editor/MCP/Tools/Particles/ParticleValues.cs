using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityMcp.Tools.Build;
using UnityMcp.Tools.Common;

namespace UnityMcp.Tools.Particles
{
    /// <summary>
    /// ParticleSystem の値を JSON から読む。数値と色は、一定・2つの間でランダム・時間変化のどれでも指定できる。
    /// </summary>
    internal static class ParticleValues
    {
        /// <param name="token">数値、[最小,最大]、または [{time,value}]</param>
        /// <param name="scale">度からラジアンへの変換など、単位を合わせるための倍率</param>
        public static ParticleSystem.MinMaxCurve ReadCurve(JToken token, float scale = 1f)
        {
            if (IsNumber(token))
            {
                return new ParticleSystem.MinMaxCurve(token.Value<float>() * scale);
            }

            if (token is JArray { Count: 2 } range && range.All(IsNumber))
            {
                return new ParticleSystem.MinMaxCurve(range[0].Value<float>() * scale, range[1].Value<float>() * scale);
            }

            if (token is JArray { Count: > 0 } keys && keys.All(key => key is JObject))
            {
                return Normalize(CurveAndGradient.ParseCurve(keys), scale);
            }

            throw new InvalidOperationException(
                $"Invalid value: {token}. Use a number, [min,max] or a curve [{{\"time\":0,\"value\":1}},...] (time 0-1).");
        }

        public static ParticleSystem.MinMaxGradient ReadGradient(JToken token)
        {
            if (token is JArray { Count: 2 } range && range.All(item => item.Type == JTokenType.String))
            {
                return new ParticleSystem.MinMaxGradient(JsonVector.ReadColor(range[0]), JsonVector.ReadColor(range[1]));
            }

            return token is JArray
                ? new ParticleSystem.MinMaxGradient(CurveAndGradient.ParseGradient(token))
                : new ParticleSystem.MinMaxGradient(JsonVector.ReadColor(token));
        }

        public static T ReadEnum<T>(JToken token) where T : struct, Enum
        {
            if (Enum.TryParse<T>(token.Value<string>(), true, out var value) && Enum.IsDefined(typeof(T), value))
            {
                return value;
            }

            throw new InvalidOperationException(
                $"Invalid {typeof(T).Name}: '{token}'. Use one of: {string.Join(", ", Enum.GetNames(typeof(T)))}.");
        }

        public static Vector3 ReadVector(JToken token, Vector3 fallback)
        {
            return token is JObject json
                ? JsonVector.Read(json, fallback)
                : throw new InvalidOperationException($"Invalid vector: {token}. Use {{x,y,z}}.");
        }

        /// <summary>知らない名前を黙って無視しないよう、使える名前を添えてエラーにする</summary>
        public static void Apply(string section, JToken token, IReadOnlyDictionary<string, Action<JToken>> setters)
        {
            if (token is not JObject json)
            {
                throw new InvalidOperationException($"{section} must be an object with: {string.Join(", ", setters.Keys)}.");
            }

            foreach (var property in json.Properties())
            {
                if (!setters.TryGetValue(property.Name, out var setter))
                {
                    throw new InvalidOperationException(
                        $"Unknown {section} setting: '{property.Name}'. Use: {string.Join(", ", setters.Keys)}.");
                }

                setter(property.Value);
            }
        }

        // インスペクターはカーブを -1〜1 と倍率に分けて扱うため、それに合わせる
        private static ParticleSystem.MinMaxCurve Normalize(AnimationCurve curve, float scale)
        {
            var keys = curve.keys;
            var peak = Mathf.Max(1f, keys.Max(key => Mathf.Abs(key.value)));
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i].value /= peak;
                keys[i].inTangent /= peak;
                keys[i].outTangent /= peak;
            }

            return new ParticleSystem.MinMaxCurve(peak * scale, new AnimationCurve(keys));
        }

        private static bool IsNumber(JToken token)
        {
            return token.Type == JTokenType.Integer || token.Type == JTokenType.Float;
        }
    }
}
