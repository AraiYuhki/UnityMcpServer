using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// ランダムな操作を繰り返し、Consoleのエラーを探す。
    /// </summary>
    internal class MonkeyTester
    {
        private const int MaxIdle = 30;
        private const int IdleFrames = 10;
        private const int RecentCount = 10;
        private const int MaxErrors = 20;

        private readonly RunMonkeyTestArgs args;
        private readonly int seed;
        private readonly MonkeyActionPicker picker;
        private readonly Scenario record;
        private readonly List<MonkeyError> errors = new();
        private int idle;

        public MonkeyTester(RunMonkeyTestArgs args)
        {
            this.args = args;
            seed = args.Seed ?? System.Environment.TickCount & int.MaxValue;
            picker = new MonkeyActionPicker(seed, args.Keys, args.RandomTaps);
            record = new Scenario
            {
                Name = $"monkey-{seed}",
                Scene = string.IsNullOrEmpty(args.Scene) ? SceneManager.GetActiveScene().path : args.Scene,
                FramesPerStep = args.FramesPerStep
            };
        }

        public async Task<MonkeyReport> Run()
        {
            using var monitor = new ErrorMonitor();
            if (!string.IsNullOrEmpty(args.Scene))
            {
                await OpenScene(monitor);
            }

            var reason = await Loop(monitor);
            return await BuildReport(reason);
        }

        private async Task OpenScene(ErrorMonitor monitor)
        {
            var (error, _) = await StepExecutor.Run(new ScenarioStep("open_scene", new { scenePath = args.Scene }));
            if (error != null)
            {
                throw new System.InvalidOperationException(error);
            }

            Collect(monitor, 0);
        }

        private async Task<string> Loop(ErrorMonitor monitor)
        {
            var stopwatch = Stopwatch.StartNew();
            while (record.Steps.Count < args.Steps)
            {
                var reason = FindStopReason(stopwatch);
                if (reason != null)
                {
                    return reason;
                }

                await Step(monitor);
            }

            return errors.Count > 0 && args.StopOnError ? "error" : "completed";
        }

        private string FindStopReason(Stopwatch stopwatch)
        {
            if (errors.Count > 0 && args.StopOnError)
            {
                return "error";
            }

            if (!EditorApplication.isPlaying)
            {
                return "play_mode_exited";
            }

            if (idle >= MaxIdle)
            {
                return "no_targets";
            }

            return stopwatch.Elapsed.TotalSeconds >= args.TimeoutSeconds ? "timeout" : null;
        }

        private async Task Step(ErrorMonitor monitor)
        {
            var targets = InteractableFinder.Find(args.Include, args.Exclude).Where(t => t.Blocked == null).ToList();
            var step = picker.Pick(targets);
            if (step == null)
            {
                // 読み込みや演出の間は押せる物が無いので、少し待つ
                idle++;
                await StepExecutor.AdvanceFrames(IdleFrames);
                Collect(monitor, record.Steps.Count);
                return;
            }

            idle = 0;
            record.Steps.Add(step);
            // 直前に消えた要素などの操作失敗は、ゲームの不具合ではないので数えない
            await StepExecutor.Run(step);
            await StepExecutor.AdvanceFrames(args.FramesPerStep);
            Collect(monitor, record.Steps.Count);
        }

        private void Collect(ErrorMonitor monitor, int step)
        {
            errors.AddRange(monitor.Drain().Select(message => new MonkeyError(step, message)));
        }

        private async Task<MonkeyReport> BuildReport(string reason)
        {
            var failed = errors.Count > 0;
            var savePath = args.SavePath;
            if (string.IsNullOrEmpty(savePath) && failed)
            {
                savePath = $"{ScenarioFiles.Folder}/monkey/{record.Name}.json";
            }

            return new MonkeyReport
            {
                Passed = !failed,
                Seed = seed,
                ExecutedSteps = record.Steps.Count,
                StoppedReason = reason,
                Operations = record.Steps.GroupBy(s => s.Tool).ToDictionary(g => g.Key, g => g.Count()),
                Errors = errors.Take(MaxErrors).ToList(),
                RecentSteps = record.Steps.Skip(record.Steps.Count - RecentCount).ToList(),
                ScenarioPath = string.IsNullOrEmpty(savePath) ? null : ScenarioFiles.Save(record, savePath, true),
                Screenshot = failed ? await StepExecutor.TryCapture() : null
            };
        }
    }
}
