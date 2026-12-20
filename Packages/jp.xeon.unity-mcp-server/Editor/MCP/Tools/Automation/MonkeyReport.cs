using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityMcp.Tools.Automation
{
    internal class MonkeyReport
    {
        [JsonProperty("passed")]
        public bool Passed { get; set; }

        [JsonProperty("seed")]
        public int Seed { get; set; }

        [JsonProperty("executedSteps")]
        public int ExecutedSteps { get; set; }

        /// <summary>completed / error / timeout / no_targets / play_mode_exited</summary>
        [JsonProperty("stoppedReason")]
        public string StoppedReason { get; set; }

        [JsonProperty("operations")]
        public Dictionary<string, int> Operations { get; set; }

        [JsonProperty("errors")]
        public List<MonkeyError> Errors { get; set; }

        [JsonProperty("recentSteps")]
        public List<ScenarioStep> RecentSteps { get; set; }

        /// <summary>run_scenario の path に渡すと再現できる</summary>
        [JsonProperty("scenarioPath", NullValueHandling = NullValueHandling.Ignore)]
        public string ScenarioPath { get; set; }

        [JsonProperty("screenshot", NullValueHandling = NullValueHandling.Ignore)]
        public string Screenshot { get; set; }
    }

    internal class MonkeyError
    {
        public MonkeyError(int step, string message)
        {
            Step = step;
            Message = message;
        }

        /// <summary>この番号の手順の後に出た。0は開始時。</summary>
        [JsonProperty("step")]
        public int Step { get; private set; }

        [JsonProperty("message")]
        public string Message { get; private set; }
    }
}
