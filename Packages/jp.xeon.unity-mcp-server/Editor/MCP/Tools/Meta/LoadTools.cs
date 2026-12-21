using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityMcp.Transport;

namespace UnityMcp.Tools.Meta
{
    /// <summary>
    /// 一覧に無いツールを、分類かツール名で読み込む。読み込んだツールの定義も返す。
    /// </summary>
    public class LoadTools : IMcpTool
    {
        public string Name => ToolLoading.LoadToolName;

        // 分類の一覧は、登録済みのツールから作る
        public string Description =>
            "Only common tools are listed at first. Load more by group or tool name; their definitions are returned " +
            "and, if the client supports it, they are added to the tool list. Otherwise call them with call_tool. " +
            "Groups: " + string.Join("; ", ToolLoading.Groups(EnabledToolNames()).Select(g => g.Key + " (" + string.Join(", ", g.Value) + ")"));

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{\"names\":{\"type\":\"array\",\"items\":{\"type\":\"string\"}," +
            "\"description\":\"Group or tool names\"}},\"required\":[\"names\"]}";

        public Task<object> Execute(string args)
        {
            return Execute(args, null);
        }

        public Task<object> Execute(string args, string sessionId)
        {
            var names = JObject.Parse(args ?? "{}")["names"]?.ToObject<List<string>>() ?? new List<string>();
            var loaded = ToolLoading.Load(sessionId, names, EnabledToolNames());
            if (loaded.Count == 0)
            {
                throw new InvalidOperationException("No tools matched. Pass group or tool names from this tool's description.");
            }

            var notified = SessionStreams.Notify(sessionId, "notifications/tools/list_changed");
            return Task.FromResult<object>(new
            {
                loaded = loaded.Select(Describe).ToList(),
                listUpdated = notified,
                message = notified
                    ? "Added to the tool list. If they do not appear, call them with call_tool."
                    : "Call these with call_tool {name, arguments}."
            });
        }

        private static object Describe(string name)
        {
            var tool = McpToolRouter.GetToolList().First(t => t.Name == name);
            return new { name, description = tool.Description, inputSchema = JObject.Parse(tool.InputSchema) };
        }

        private static IEnumerable<string> EnabledToolNames()
        {
            return McpToolRouter.GetToolList().Select(tool => tool.Name).Where(ToolAvailability.IsEnabled);
        }
    }
}
