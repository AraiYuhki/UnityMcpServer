using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// build_objects で作る、または変更するGameObject1件の指定。
    /// name なら新規作成、path なら既存のオブジェクトを対象にする。
    /// </summary>
    public class ObjectSpec
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("delete")]
        public bool Delete { get; set; }

        [JsonProperty("kind")]
        public string Kind { get; set; }

        [JsonProperty("prefab")]
        public string Prefab { get; set; }

        [JsonProperty("position")]
        public JObject Position { get; set; }

        [JsonProperty("rotation")]
        public JObject Rotation { get; set; }

        [JsonProperty("scale")]
        public JObject Scale { get; set; }

        [JsonProperty("rect")]
        public JObject Rect { get; set; }

        [JsonProperty("text")]
        public string Text { get; set; }

        [JsonProperty("color")]
        public JToken Color { get; set; }

        [JsonProperty("sprite")]
        public string Sprite { get; set; }

        [JsonProperty("material")]
        public string Material { get; set; }

        [JsonProperty("shape")]
        public JObject Shape { get; set; }

        [JsonProperty("components")]
        public List<ComponentSpec> Components { get; set; }

        [JsonProperty("tag")]
        public string Tag { get; set; }

        [JsonProperty("layer")]
        public string Layer { get; set; }

        [JsonProperty("active")]
        public bool? Active { get; set; }

        [JsonProperty("isStatic")]
        public bool? IsStatic { get; set; }

        [JsonProperty("children")]
        public List<ObjectSpec> Children { get; set; }
    }

    public class ComponentSpec
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        /// <summary>SerializedProperty のパスと値</summary>
        [JsonProperty("properties")]
        public JObject Properties { get; set; }
    }
}
