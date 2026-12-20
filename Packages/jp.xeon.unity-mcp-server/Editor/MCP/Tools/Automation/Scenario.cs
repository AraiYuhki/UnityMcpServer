using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// 自動テストのシナリオ。手順はツール名と引数の並びで、JSONファイルに保存する。
    /// </summary>
    public class Scenario
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        /// <summary>開始前に読み込むシーン。省略すると今のシーンから始める。</summary>
        [JsonProperty("scene", NullValueHandling = NullValueHandling.Ignore)]
        public string Scene { get; set; }

        /// <summary>手順の間に進めるフレーム数</summary>
        [JsonProperty("framesPerStep")]
        public int FramesPerStep { get; set; } = 2;

        [JsonProperty("steps")]
        public List<ScenarioStep> Steps { get; set; } = new();
    }

    public class ScenarioStep
    {
        public ScenarioStep()
        {
        }

        public ScenarioStep(string tool, object args)
        {
            Tool = tool;
            Args = JObject.FromObject(args);
        }

        [JsonProperty("tool")]
        public string Tool { get; set; }

        [JsonProperty("args", NullValueHandling = NullValueHandling.Ignore)]
        public JObject Args { get; set; }
    }
}
