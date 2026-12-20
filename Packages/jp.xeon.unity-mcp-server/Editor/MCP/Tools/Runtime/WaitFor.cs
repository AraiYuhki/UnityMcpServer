using System.Diagnostics;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityMcp.Tools.Editor;

namespace UnityMcp.Tools.Runtime
{
    /// <summary>
    /// 条件が満たされるまでゲームを進めて待つツール。ポーリングの往復を無くす。
    /// </summary>
    public class WaitFor : IMcpTool
    {
        private const int DefaultTimeoutMs = 5000;
        private const int MaxTimeoutMs = 60000;
        private const int EditModeIntervalMs = 50;

        public string Name => "wait_for";

        public string Description =>
            "Wait until a condition holds, advancing Play Mode: an object is active (or gone), a member or UI element " +
            "text matches, or a log appears. Returns met=false on timeout, so it also works as an assertion.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path or '#<instanceId>'.\"}," +
            "\"componentType\":{\"type\":\"string\"}," +
            "\"member\":{\"type\":\"string\",\"description\":\"As in get_runtime_value\"}," +
            "\"element\":{\"type\":\"string\",\"description\":\"UI Toolkit element; compares its text\"}," +
            "\"equals\":{\"description\":\"Expected value\"}," +
            "\"contains\":{\"type\":\"string\"}," +
            "\"greaterThan\":{\"type\":\"number\"}," +
            "\"lessThan\":{\"type\":\"number\"}," +
            "\"gone\":{\"type\":\"boolean\",\"description\":\"Wait until it is missing or inactive\"}," +
            "\"logContains\":{\"type\":\"string\"}," +
            "\"sinceToken\":{\"type\":\"integer\",\"description\":\"For logContains: nextToken taken before the action; now if omitted\"}," +
            "\"timeoutMs\":{\"type\":\"integer\",\"description\":\"(max: 60000)\",\"default\":5000}" +
            "},\"required\":[]}";

        public async Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<WaitForArgs>(args ?? "{}") ?? new WaitForArgs();
            var condition = new WaitCondition(parameters);
            var timeout = ResolveTimeout(parameters.TimeoutMs);
            var stopwatch = Stopwatch.StartNew();

            var met = condition.Evaluate();
            while (!met && stopwatch.ElapsedMilliseconds < timeout)
            {
                await Advance();
                met = condition.Evaluate();
            }

            return new WaitForResult(met, stopwatch.ElapsedMilliseconds, condition.Actual);
        }

        private static Task Advance()
        {
            return EditorApplication.isPlaying
                ? PlayerLoopDriver.WaitForNextFrameAsync()
                : Task.Delay(EditModeIntervalMs);
        }

        private static int ResolveTimeout(int requested)
        {
            if (requested <= 0)
            {
                return DefaultTimeoutMs;
            }

            return requested > MaxTimeoutMs ? MaxTimeoutMs : requested;
        }
    }

    internal class WaitForArgs
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; set; }

        [JsonProperty("componentType")]
        public string ComponentType { get; set; }

        [JsonProperty("member")]
        public string Member { get; set; }

        [JsonProperty("element")]
        public string Element { get; set; }

        [JsonProperty("equals")]
        public JToken EqualsValue { get; set; }

        [JsonProperty("contains")]
        public string Contains { get; set; }

        [JsonProperty("greaterThan")]
        public double? GreaterThan { get; set; }

        [JsonProperty("lessThan")]
        public double? LessThan { get; set; }

        [JsonProperty("gone")]
        public bool Gone { get; set; }

        [JsonProperty("logContains")]
        public string LogContains { get; set; }

        [JsonProperty("sinceToken")]
        public long? SinceToken { get; set; }

        [JsonProperty("timeoutMs")]
        public int TimeoutMs { get; set; }
    }

    internal class WaitForResult
    {
        public WaitForResult(bool met, long elapsedMs, JToken actual)
        {
            Met = met;
            ElapsedMs = elapsedMs;
            Actual = actual;
        }

        [JsonProperty("met")]
        public bool Met { get; private set; }

        [JsonProperty("elapsedMs")]
        public long ElapsedMs { get; private set; }

        [JsonProperty("actual")]
        public JToken Actual { get; private set; }
    }
}
