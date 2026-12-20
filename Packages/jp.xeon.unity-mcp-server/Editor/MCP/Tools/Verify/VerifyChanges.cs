using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tools.Verify
{
    /// <summary>
    /// コンパイル、テスト、コンソールエラーの確認をまとめて行い、判定を返すツール。
    /// </summary>
    public class VerifyChanges : IMcpTool
    {
        private const int DefaultTimeoutSeconds = 120;
        private const int MaxTimeoutSeconds = 600;

        public string Name => "verify_changes";

        public string Description =>
            "Compile, test and collect new console errors; call after editing scripts. Only verdict 'passed' is success. If the response is dropped or unfinished, call 'get_verification_result'.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"testMode\":{\"type\":\"string\",\"enum\":[\"EditMode\",\"PlayMode\"],\"description\":\"Tests to run (default: EditMode)\",\"default\":\"EditMode\"}," +
            "\"changedFilesOnly\":{\"type\":\"boolean\",\"description\":\"Only tests affected by uncommitted changes\",\"default\":false}," +
            "\"autoSave\":{\"type\":\"boolean\",\"description\":\"Save scenes first\",\"default\":false}," +
            "\"discard\":{\"type\":\"boolean\",\"description\":\"Discard scene changes first\",\"default\":false}," +
            "\"timeoutSeconds\":{\"type\":\"integer\",\"description\":\"Max wait (max: 600)\",\"default\":120}" +
            "},\"required\":[]}";

        public async Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<VerifyChangesArgs>(args ?? "{}") ?? new VerifyChangesArgs();

            // 実行中の検証へ合流する場合、テストが使っているシーンを保存・破棄してはならない
            if (!VerificationRunner.IsInProgress)
            {
                SceneDirtyGuard.Resolve(Name, parameters.AutoSave, parameters.Discard);
            }

            var testMode = string.Equals(parameters.TestMode, "PlayMode", StringComparison.OrdinalIgnoreCase)
                ? "PlayMode"
                : "EditMode";
            VerificationRunner.StartIfIdle(testMode, parameters.ChangedFilesOnly);
            await WaitUntilCompleted(ResolveTimeoutSeconds(parameters.TimeoutSeconds));

            return VerificationRunner.Current;
        }

        private static async Task WaitUntilCompleted(int timeoutSeconds)
        {
            var completion = new TaskCompletionSource<bool>();

            void OnUpdate()
            {
                if (VerificationRunner.Current.IsCompleted)
                {
                    completion.TrySetResult(true);
                }
            }

            EditorApplication.update += OnUpdate;
            await Task.WhenAny(completion.Task, Task.Delay(timeoutSeconds * 1000));
            EditorApplication.update -= OnUpdate;
        }

        private static int ResolveTimeoutSeconds(int requested)
        {
            return requested <= 0 ? DefaultTimeoutSeconds : Math.Min(requested, MaxTimeoutSeconds);
        }
    }

    internal class VerifyChangesArgs
    {
        [JsonProperty("testMode")]
        public string TestMode { get; set; } = "EditMode";

        [JsonProperty("changedFilesOnly")]
        public bool ChangedFilesOnly { get; set; }

        [JsonProperty("autoSave")]
        public bool AutoSave { get; set; }

        [JsonProperty("discard")]
        public bool Discard { get; set; }

        [JsonProperty("timeoutSeconds")]
        public int TimeoutSeconds { get; set; }
    }
}
