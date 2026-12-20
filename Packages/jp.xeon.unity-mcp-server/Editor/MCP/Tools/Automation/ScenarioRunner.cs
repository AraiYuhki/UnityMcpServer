using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// シナリオを1件実行し、最初の失敗で止める。
    /// </summary>
    internal class ScenarioRunner
    {
        private readonly bool failOnConsoleError;
        private readonly bool failOnWarning;

        public ScenarioRunner(bool failOnConsoleError, bool failOnWarning)
        {
            this.failOnConsoleError = failOnConsoleError;
            this.failOnWarning = failOnWarning;
        }

        public async Task<ScenarioReport> Run(Scenario scenario)
        {
            var report = new ScenarioReport(scenario.Name, scenario.Steps.Count);
            using var monitor = new ErrorMonitor();
            if (!string.IsNullOrEmpty(scenario.Scene))
            {
                var open = new ScenarioStep("open_scene", new { scenePath = scenario.Scene });
                if (!await RunStep(open, 0, scenario.FramesPerStep, monitor, report))
                {
                    return report;
                }
            }

            for (var i = 0; i < scenario.Steps.Count; i++)
            {
                if (!await RunStep(scenario.Steps[i], i + 1, scenario.FramesPerStep, monitor, report))
                {
                    return report;
                }

                report.ExecutedSteps++;
            }

            report.Passed = true;
            return report;
        }

        private async Task<bool> RunStep(
            ScenarioStep step, int number, int frames, ErrorMonitor monitor, ScenarioReport report)
        {
            var (error, warning) = await StepExecutor.Run(step);
            await StepExecutor.AdvanceFrames(frames);
            var consoleErrors = monitor.Drain();
            if (warning != null)
            {
                report.Warnings.Add($"step {number}: {warning}");
                error ??= failOnWarning ? warning : null;
            }

            if (failOnConsoleError && consoleErrors.Count > 0)
            {
                error ??= "Console errors were logged.";
            }

            if (error == null)
            {
                return true;
            }

            report.Failure = new ScenarioFailure
            {
                Step = number,
                Tool = step.Tool,
                Args = step.Args,
                Error = error,
                ConsoleErrors = consoleErrors,
                Screenshot = await StepExecutor.TryCapture()
            };
            return false;
        }
    }

    internal class ScenarioReport
    {
        public ScenarioReport(string name, int totalSteps)
        {
            Name = name;
            TotalSteps = totalSteps;
        }

        [JsonProperty("name")]
        public string Name { get; private set; }

        [JsonProperty("passed")]
        public bool Passed { get; set; }

        [JsonProperty("executedSteps")]
        public int ExecutedSteps { get; set; }

        [JsonProperty("totalSteps")]
        public int TotalSteps { get; private set; }

        [JsonProperty("failure", NullValueHandling = NullValueHandling.Ignore)]
        public ScenarioFailure Failure { get; set; }

        [JsonProperty("warnings")]
        public List<string> Warnings { get; } = new();
    }

    internal class ScenarioFailure
    {
        /// <summary>1始まり。0はシーンの読み込み。</summary>
        [JsonProperty("step")]
        public int Step { get; set; }

        [JsonProperty("tool")]
        public string Tool { get; set; }

        [JsonProperty("args")]
        public JObject Args { get; set; }

        [JsonProperty("error")]
        public string Error { get; set; }

        [JsonProperty("consoleErrors")]
        public List<string> ConsoleErrors { get; set; }

        [JsonProperty("screenshot", NullValueHandling = NullValueHandling.Ignore)]
        public string Screenshot { get; set; }
    }
}
