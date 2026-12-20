using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// 手順をまとめて実行するシナリオテスト。保存したファイルやフォルダを再実行して回帰確認に使う。
    /// </summary>
    public class RunScenario : IMcpTool
    {
        public string Name => "run_scenario";

        public string Description =>
            "Run a scripted test: tool calls executed in order, stopping at the first failure (tool error, unmet wait_for, " +
            "console error) with a screenshot. Give steps, or the path of a saved scenario file or folder. Use savePath " +
            "to keep steps as a regression test. Play Mode steps require entering Play Mode first.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"steps\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"tool\":{\"type\":\"string\"},\"args\":{\"type\":\"object\"}}}," +
            "\"description\":\"e.g. [{\\\"tool\\\":\\\"simulate_ui_click\\\",\\\"args\\\":{\\\"gameObjectPath\\\":\\\"Canvas/Start\\\"}}]; assert with wait_for\"}," +
            "\"path\":{\"type\":\"string\",\"description\":\"Saved scenario file or folder, e.g. 'McpScenarios'\"}," +
            "\"scene\":{\"type\":\"string\",\"description\":\"Scene to load first\"}," +
            "\"savePath\":{\"type\":\"string\",\"description\":\"e.g. 'McpScenarios/login.json'\"}," +
            "\"overwrite\":{\"type\":\"boolean\"}," +
            "\"failOnConsoleError\":{\"type\":\"boolean\",\"default\":true}," +
            "\"failOnWarning\":{\"type\":\"boolean\",\"description\":\"Fail if a click could not be made by a user\",\"default\":false}" +
            "},\"required\":[]}";

        public async Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<RunScenarioArgs>(args ?? "{}") ?? new RunScenarioArgs();
            var scenarios = Resolve(parameters);
            var runner = new ScenarioRunner(parameters.FailOnConsoleError, parameters.FailOnWarning);
            var reports = new List<ScenarioReport>();
            foreach (var scenario in scenarios)
            {
                reports.Add(await runner.Run(scenario));
            }

            return new
            {
                passed = reports.All(report => report.Passed),
                total = reports.Count,
                failed = reports.Count(report => !report.Passed),
                scenarios = reports
            };
        }

        private static List<Scenario> Resolve(RunScenarioArgs parameters)
        {
            var hasSteps = parameters.Steps != null && parameters.Steps.Count > 0;
            if (hasSteps == !string.IsNullOrEmpty(parameters.Path))
            {
                throw new InvalidOperationException("Specify either steps or path.");
            }

            if (!hasSteps)
            {
                return ScenarioFiles.Load(parameters.Path);
            }

            var scenario = new Scenario { Name = "inline", Scene = parameters.Scene, Steps = parameters.Steps };
            if (!string.IsNullOrEmpty(parameters.SavePath))
            {
                scenario.Name = System.IO.Path.GetFileNameWithoutExtension(parameters.SavePath);
                ScenarioFiles.Save(scenario, parameters.SavePath, parameters.Overwrite);
            }

            return new List<Scenario> { scenario };
        }
    }

    internal class RunScenarioArgs
    {
        [JsonProperty("steps")]
        public List<ScenarioStep> Steps { get; set; }

        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("scene")]
        public string Scene { get; set; }

        [JsonProperty("savePath")]
        public string SavePath { get; set; }

        [JsonProperty("overwrite")]
        public bool Overwrite { get; set; }

        [JsonProperty("failOnConsoleError")]
        public bool FailOnConsoleError { get; set; } = true;

        [JsonProperty("failOnWarning")]
        public bool FailOnWarning { get; set; }
    }
}
