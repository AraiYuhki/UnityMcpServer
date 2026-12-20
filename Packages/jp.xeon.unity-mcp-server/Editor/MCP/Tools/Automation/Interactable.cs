using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// 画面上で操作できる要素1件。座標と大きさはスクリーンのピクセル（左下原点）。
    /// </summary>
    public class Interactable
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; set; }

        [JsonProperty("element", NullValueHandling = NullValueHandling.Ignore)]
        public string Element { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("label", NullValueHandling = NullValueHandling.Ignore)]
        public string Label { get; set; }

        /// <summary>click / text / drag / scroll</summary>
        [JsonProperty("actions")]
        public List<string> Actions { get; set; }

        [JsonProperty("x")]
        public float X { get; set; }

        [JsonProperty("y")]
        public float Y { get; set; }

        [JsonProperty("width")]
        public float Width { get; set; }

        [JsonProperty("height")]
        public float Height { get; set; }

        /// <summary>実際のユーザーが操作できない場合の理由</summary>
        [JsonProperty("blocked", NullValueHandling = NullValueHandling.Ignore)]
        public string Blocked { get; set; }
    }
}
