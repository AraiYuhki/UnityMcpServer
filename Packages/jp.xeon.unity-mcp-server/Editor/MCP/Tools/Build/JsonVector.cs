using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// {"x":1} のように一部だけ指定されたベクトルを、残りを元の値のまま読む。
    /// </summary>
    internal static class JsonVector
    {
        public static Vector3 Read(JObject json, Vector3 fallback)
        {
            return new Vector3(
                json.Value<float?>("x") ?? fallback.x,
                json.Value<float?>("y") ?? fallback.y,
                json.Value<float?>("z") ?? fallback.z);
        }

        public static Vector2 Read(JToken json, Vector2 fallback)
        {
            return json is JObject obj
                ? new Vector2(obj.Value<float?>("x") ?? fallback.x, obj.Value<float?>("y") ?? fallback.y)
                : fallback;
        }

        public static Color ReadColor(JToken token)
        {
            if (token.Type == JTokenType.String && ColorUtility.TryParseHtmlString(token.Value<string>(), out var color))
            {
                return color;
            }

            if (token is JObject obj)
            {
                return new Color(obj.Value<float>("r"), obj.Value<float>("g"), obj.Value<float>("b"), obj.Value<float?>("a") ?? 1f);
            }

            throw new System.InvalidOperationException($"Invalid color: {token}. Use '#RRGGBB(AA)' or {{r,g,b,a}}.");
        }
    }
}
