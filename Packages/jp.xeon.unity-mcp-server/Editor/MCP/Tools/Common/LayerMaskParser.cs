using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UnityMcp.Tools
{
    /// <summary>
    /// JSONの値とLayerMaskのビットマスクを相互に変換する。
    /// 整数はマスク値そのもの、文字列はレイヤー名（または 'Nothing' / 'Everything'）、配列は複数レイヤー名。
    /// </summary>
    public static class LayerMaskParser
    {
        public static int Parse(JToken token)
        {
            if (token.Type == JTokenType.Integer)
            {
                return unchecked((int)token.Value<long>());
            }

            if (token is JArray names)
            {
                return Combine(names);
            }

            return FromName(token.Value<string>());
        }

        /// <summary>
        /// ビットマスクを Parse に渡せる形式にする。'Nothing'、'Everything'、レイヤー名の配列のいずれか。
        /// 名前の無いレイヤーを含む場合は、情報が落ちないよう整数のまま返す。
        /// </summary>
        public static object Format(int mask)
        {
            if (mask == 0)
            {
                return "Nothing";
            }

            if (mask == ~0)
            {
                return "Everything";
            }

            var names = new List<string>();
            var named = 0;
            for (var layer = 0; layer < 32; layer++)
            {
                var name = LayerMask.LayerToName(layer);
                if ((mask & (1 << layer)) != 0 && !string.IsNullOrEmpty(name))
                {
                    names.Add(name);
                    named |= 1 << layer;
                }
            }

            return named == mask ? names : mask;
        }

        private static int Combine(JArray names)
        {
            var mask = 0;
            foreach (var name in names)
            {
                mask |= FromName(name.Value<string>());
            }

            return mask;
        }

        private static int FromName(string name)
        {
            if (string.Equals(name, "Nothing", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(name, "Everything", StringComparison.OrdinalIgnoreCase))
            {
                return ~0;
            }

            var layer = string.IsNullOrEmpty(name) ? -1 : LayerMask.NameToLayer(name);
            if (layer < 0)
            {
                throw new InvalidOperationException($"Unknown layer: '{name}'");
            }

            return 1 << layer;
        }
    }
}
