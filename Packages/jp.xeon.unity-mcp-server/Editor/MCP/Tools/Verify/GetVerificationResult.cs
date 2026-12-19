using System.Threading.Tasks;

namespace UnityMcp.Tools.Verify
{
    /// <summary>
    /// verify_changes の進行状況・結果を取得するツール
    /// </summary>
    public class GetVerificationResult : IMcpTool
    {
        public string Name => "get_verification_result";

        public string Description =>
            "Get the progress or result of the verification started by 'verify_changes'. " +
            "While status is 'compiling' or 'testing', poll again shortly.";

        public string InputSchema => "{\"type\":\"object\",\"properties\":{},\"required\":[]}";

        public Task<object> Execute(string args)
        {
            object report = VerificationRunner.Current;
            return Task.FromResult(report ?? new { status = "not_started", message = "Call 'verify_changes' first." });
        }
    }
}
