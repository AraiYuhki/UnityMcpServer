using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityMcp.Tools.Compile;
using UnityMcp.Tools.Console;

namespace UnityMcp.Tools.Verify
{
    /// <summary>
    /// 検証を1段階ずつ進める。[InitializeOnLoad] によりドメインリロード後も続きから再開する。
    /// </summary>
    [InitializeOnLoad]
    public static class VerificationRunner
    {
        /// <summary>これより古い未完了の検証は、結果が届かなくなったものとして破棄する</summary>
        private const int AbandonedMinutes = 15;

        private const string StateKey = "UnityMcp.Verify.Report";

        static VerificationRunner()
        {
            EditorApplication.update += Advance;
        }

        /// <summary>直近の検証。一度も実行していなければnull。</summary>
        public static VerificationReport Current
        {
            get
            {
                var json = SessionState.GetString(StateKey, string.Empty);
                return string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<VerificationReport>(json);
            }
        }

        /// <summary>結果を待っている検証があるか</summary>
        public static bool IsInProgress
        {
            get
            {
                var current = Current;
                return current != null && !current.IsCompleted && !IsAbandoned(current);
            }
        }

        /// <summary>
        /// 検証が進行中でなければ新しく開始する。進行中ならそのまま合流する。
        /// </summary>
        public static void StartIfIdle(string testMode, bool changedFilesOnly)
        {
            if (IsInProgress)
            {
                return;
            }

            var report = new VerificationReport
            {
                TestMode = testMode,
                ChangedFilesOnly = changedFilesOnly,
                StartedAt = DateTime.UtcNow,
                SinceToken = ConsoleLogCache.Checkpoint()
            };
            Save(report);
            AssetDatabase.Refresh();
        }

        private static bool IsAbandoned(VerificationReport report)
        {
            return (DateTime.UtcNow - report.StartedAt).TotalMinutes > AbandonedMinutes;
        }

        private static void Advance()
        {
            var report = Current;
            if (report == null || report.IsCompleted || !EditorReadiness.IsReady)
            {
                return;
            }

            try
            {
                AdvanceOneStep(report);
            }
            catch (Exception e)
            {
                Finalize(report, "error", e.Message);
            }
        }

        private static void AdvanceOneStep(VerificationReport report)
        {
            if (report.Status == VerificationReport.Compiling)
            {
                AdvanceCompile(report);
                return;
            }

            AdvanceTests(report);
        }

        private static void AdvanceCompile(VerificationReport report)
        {
            if (CompilationCache.IsBusy)
            {
                return;
            }

            var errors = CollectCompileErrors();
            if (errors.Count > 0 || CompilationCache.CompilationFailed)
            {
                report.CompileErrors = errors;
                Finalize(report, "compile_failed", "Compilation failed, so no test was run.");
                return;
            }

            StartTests(report);
        }

        private static JArray CollectCompileErrors()
        {
            var errors = new JArray();
            foreach (var message in CompilationCache.GetMessages())
            {
                if (message.Type == "Error")
                {
                    errors.Add(JObject.FromObject(message));
                }
            }

            return errors;
        }

        private static void StartTests(VerificationReport report)
        {
            var mode = report.TestMode == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode;
            var runner = new RunTests("verify_changes", string.Empty, mode);
            var args = JsonConvert.SerializeObject(new { changedFilesOnly = report.ChangedFilesOnly });

            // 開始要求の結果はすぐに確定するため、ここで待っても止まらない
            var status = (TestRunStatus)runner.Execute(args).Result;
            if (status.Status != "started")
            {
                var verdict = status.Status == "not_started" ? "no_tests_run" : "error";
                Finalize(report, verdict, status.Message);
                return;
            }

            report.Status = VerificationReport.Testing;
            Save(report);
        }

        private static void AdvanceTests(VerificationReport report)
        {
            var mode = report.TestMode == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode;
            if (TestRunSessionState.IsRunning(mode))
            {
                return;
            }

            var tests = TestRunSessionState.GetStatus(mode, "verify_changes") as JObject;
            if (tests == null)
            {
                Finalize(report, "error", "The test run ended without a result.");
                return;
            }

            report.FinishWithTests(tests);
            Complete(report);
        }

        private static void Finalize(VerificationReport report, string verdict, string message)
        {
            report.Finish(verdict, message);
            Complete(report);
        }

        private static void Complete(VerificationReport report)
        {
            report.NewConsoleErrors = JObject.FromObject(ConsoleErrorDigest.Capture(report.SinceToken));
            Save(report);
        }

        private static void Save(VerificationReport report)
        {
            SessionState.SetString(StateKey, JsonConvert.SerializeObject(report));
        }
    }
}
