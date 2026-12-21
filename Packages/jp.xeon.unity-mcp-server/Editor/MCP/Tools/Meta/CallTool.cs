using System;
using System.Threading.Tasks;

namespace UnityMcp.Tools.Meta
{
    /// <summary>
    /// 一覧に載っていないツールを名前で呼ぶ。実際の振り分けは ToolsCallHandler が行う。
    /// </summary>
    public class CallTool : IMcpTool
    {
        public string Name => ToolLoading.CallToolName;

        public string Description => "Call any tool by name, including ones loaded with load_tools but not in your tool list.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{\"name\":{\"type\":\"string\"}," +
            "\"arguments\":{\"type\":\"object\"}},\"required\":[\"name\"]}";

        public Task<object> Execute(string args)
        {
            throw new InvalidOperationException("call_tool is handled by the server.");
        }
    }
}
