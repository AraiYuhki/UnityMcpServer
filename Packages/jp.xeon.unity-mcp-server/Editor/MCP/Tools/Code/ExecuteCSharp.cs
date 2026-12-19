using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityMcp.Tools.Console;

namespace UnityMcp.Tools.Code
{
    /// <summary>
    /// Editor上で任意のC#コードを実行するツール。利用者が許可した場合のみ使える。
    /// </summary>
    public class ExecuteCSharp : IMcpTool
    {
        public string Name => CodeExecutionPermission.ToolName;

        public string Description =>
            "Run C# code inside the Unity Editor without a domain reload. " +
            "Use it only for operations no other tool covers. " +
            "'code' is a method body; use 'return' to get a value back. " +
            "System, System.Linq, System.Collections.Generic, UnityEngine and UnityEditor are already imported. " +
            "Changes are not undoable unless the code registers them with Undo, " +
            "and the code runs on the main thread, so an endless loop freezes the Editor.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"code\":{\"type\":\"string\",\"description\":\"C# method body (e.g. 'return Selection.activeObject?.name;')\"}," +
            "\"usings\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"Additional namespaces to import\"}" +
            "},\"required\":[\"code\"]}";

        public async Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<ExecuteCSharpArgs>(args ?? "{}") ?? new ExecuteCSharpArgs();
            if (string.IsNullOrWhiteSpace(parameters.Code))
            {
                throw new InvalidOperationException("code is required.");
            }

            var source = CodeSnippet.BuildSource(parameters.Code, parameters.Usings);
            var references = CodeSnippet.CollectReferences();
            var compiler = new CSharpCompiler(EditorApplication.applicationContentsPath);

            // コンパイルは別スレッドで行い、Editorを止めない。実行はawait後のメインスレッドで行う
            var assembly = await Task.Run(() => compiler.Compile(source, references));

            var sinceToken = ConsoleLogCache.Checkpoint();
            var value = CodeSnippet.Invoke(assembly);
            return new { result = ToJson(value), consoleErrors = ConsoleErrorDigest.Capture(sinceToken) };
        }

        /// <summary>
        /// 戻り値をJSONにする。UnityのオブジェクトなどJSONにできない値は文字列にする。
        /// </summary>
        private static JToken ToJson(object value)
        {
            if (value == null)
            {
                return JValue.CreateNull();
            }

            if (value is UnityEngine.Object unityObject)
            {
                return unityObject.ToString();
            }

            try
            {
                return JToken.FromObject(value);
            }
            catch (JsonException)
            {
                return value.ToString();
            }
        }
    }

    internal class ExecuteCSharpArgs
    {
        [JsonProperty("code")]
        public string Code { get; set; } = string.Empty;

        [JsonProperty("usings")]
        public List<string> Usings { get; set; }
    }
}
