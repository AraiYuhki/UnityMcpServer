using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityMcp.Tools.Asset;

namespace UnityMcp.Tools.Script
{
    /// <summary>
    /// スクリプトを、保存やドメインリロードをせずにコンパイルして確かめる。
    /// </summary>
    public class ValidateScript : IMcpTool
    {
        public string Name => "validate_script";

        public string Description =>
            "Compile a script with the rest of its assembly without saving or reloading, and return the errors. " +
            "Pass content to check a new version before writing it. Source generators are not run.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\",\"description\":\"'Assets/....cs'\"}," +
            "\"content\":{\"type\":\"string\",\"description\":\"Check this instead of the file\"}" +
            "},\"required\":[\"path\"]}";

        public Task<object> Execute(string args)
        {
            var json = JObject.Parse(args ?? "{}");
            var path = json.Value<string>("path") ?? string.Empty;
            ProjectAssetPath.Require(path, "path");
            var content = json.Value<string>("content") ?? ScriptText.Read(path);
            return Task.FromResult(Report(ScriptCheck.Check(path, content)));
        }

        public static object Report(ScriptCheckResult result)
        {
            return new
            {
                passed = result.Passed,
                assembly = result.Assembly,
                errors = result.Errors.Take(30).Select(e => new { file = e.File, e.Line, e.Column, e.Code, e.Message }),
                errorCount = result.Errors.Count,
                warningCount = result.WarningCount
            };
        }
    }
}
