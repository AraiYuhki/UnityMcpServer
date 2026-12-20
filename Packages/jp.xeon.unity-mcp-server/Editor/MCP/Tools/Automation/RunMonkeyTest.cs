using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// モンキーテストを実行するツール。
    /// </summary>
    public class RunMonkeyTest : IMcpTool
    {
        private const int MaxSteps = 5000;
        private const int MaxTimeoutSeconds = 300;

        public string Name => "run_monkey_test";

        public string Description =>
            "Play Mode monkey test: randomly click, type, drag and scroll reachable UI (optionally keys and screen taps), " +
            "watching for console errors. On failure saves a replay scenario for run_scenario.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"steps\":{\"type\":\"integer\",\"description\":\"(max: 5000)\",\"default\":100}," +
            "\"timeoutSeconds\":{\"type\":\"integer\",\"description\":\"(max: 300)\",\"default\":60}," +
            "\"seed\":{\"type\":\"integer\",\"description\":\"Repeat a run\"}," +
            "\"scene\":{\"type\":\"string\",\"description\":\"Scene to load first\"}," +
            "\"include\":{\"type\":\"string\",\"description\":\"Regex: operate only matching UI\"}," +
            "\"exclude\":{\"type\":\"string\",\"description\":\"Regex: never operate (default: quit, exit, logout, delete, purchase, buy)\"}," +
            "\"keys\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"Also tap these Input System keys\"}," +
            "\"randomTaps\":{\"type\":\"boolean\",\"description\":\"Also click random screen positions (ignores exclude)\"}," +
            "\"framesPerStep\":{\"type\":\"integer\",\"default\":2}," +
            "\"stopOnError\":{\"type\":\"boolean\",\"default\":true}," +
            "\"savePath\":{\"type\":\"string\",\"description\":\"Save all operations as a scenario even on success\"}" +
            "},\"required\":[]}";

        public async Task<object> Execute(string args)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("run_monkey_test requires Play Mode. Enter Play Mode first.");
            }

            var parameters = JsonConvert.DeserializeObject<RunMonkeyTestArgs>(args ?? "{}") ?? new RunMonkeyTestArgs();
            parameters.Steps = Mathf.Clamp(parameters.Steps, 1, MaxSteps);
            parameters.TimeoutSeconds = Mathf.Clamp(parameters.TimeoutSeconds, 1, MaxTimeoutSeconds);
            return await new MonkeyTester(parameters).Run();
        }
    }

    internal class RunMonkeyTestArgs
    {
        private const string DefaultExclude = "(?i)quit|exit|logout|delete|purchase|buy";

        [JsonProperty("steps")]
        public int Steps { get; set; } = 100;

        [JsonProperty("timeoutSeconds")]
        public int TimeoutSeconds { get; set; } = 60;

        [JsonProperty("seed")]
        public int? Seed { get; set; }

        [JsonProperty("scene")]
        public string Scene { get; set; }

        [JsonProperty("include")]
        public string Include { get; set; }

        [JsonProperty("exclude")]
        public string Exclude { get; set; } = DefaultExclude;

        [JsonProperty("keys")]
        public string[] Keys { get; set; }

        [JsonProperty("randomTaps")]
        public bool RandomTaps { get; set; }

        [JsonProperty("framesPerStep")]
        public int FramesPerStep { get; set; } = 2;

        [JsonProperty("stopOnError")]
        public bool StopOnError { get; set; } = true;

        [JsonProperty("savePath")]
        public string SavePath { get; set; }
    }
}
