using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityMcp.Tools.Compile;
using UnityMcp.Tools.Console;

namespace UnityMcp.Tools.Verify
{
    /// <summary>
    /// 検証（コンパイル→テスト）の進行状態と結果。ドメインリロードを跨いでSessionStateに保持する。
    /// </summary>
    public class VerificationReport
    {
        public const string Compiling = "compiling";
        public const string Testing = "testing";
        public const string Completed = "completed";

        [JsonProperty("status")]
        public string Status { get; set; } = Compiling;

        /// <summary>完了時のみ。"passed" 以外は成功と扱ってはならない。</summary>
        [JsonProperty("verdict")]
        public string Verdict { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("testMode")]
        public string TestMode { get; set; } = "EditMode";

        [JsonProperty("changedFilesOnly")]
        public bool ChangedFilesOnly { get; set; }

        [JsonProperty("startedAt")]
        public DateTime StartedAt { get; set; }

        [JsonProperty("sinceToken")]
        public long SinceToken { get; set; }

        [JsonProperty("compileErrors")]
        public JArray CompileErrors { get; set; }

        [JsonProperty("tests")]
        public JObject Tests { get; set; }

        [JsonProperty("newConsoleErrors")]
        public JObject NewConsoleErrors { get; set; }

        [JsonIgnore]
        public bool IsCompleted => Status == Completed;

        /// <summary>
        /// 結果を確定させる
        /// </summary>
        public void Finish(string verdict, string message)
        {
            Status = Completed;
            Verdict = verdict;
            Message = message;
        }

        /// <summary>
        /// テスト結果から判定する。1件も実行されなかった場合は成功にしない。
        /// </summary>
        public void FinishWithTests(JObject tests)
        {
            Tests = tests;
            if (tests.Value<string>("status") == "error")
            {
                Finish("error", tests.Value<string>("message"));
                return;
            }

            if (tests.Value<int>("failCount") > 0)
            {
                Finish("tests_failed", tests.Value<string>("summary"));
                return;
            }

            if (tests.Value<int>("passCount") == 0)
            {
                Finish("no_tests_run", "No test was executed, so the change is not verified.");
                return;
            }

            Finish("passed", tests.Value<string>("summary"));
        }
    }
}
