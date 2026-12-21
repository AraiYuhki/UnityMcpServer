using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityMcp.JsonRpc;
using UnityMcp.Models;

namespace UnityMcp.Handlers
{
    public class ToolsListHandler
    {
        // セッションを持たない方式では null
        private readonly McpSession session;

        public ToolsListHandler(McpSession session = null)
        {
            this.session = session;
        }

        public JsonRpcResponse Handle(JsonRpcRequest request)
        {
            var tools = McpToolRouter.GetToolList();
            var toolInfos = new List<ToolInfo>();
            var listAll = McpServerSetting.LoadFromProject()?.ListAllTools ?? false;

            foreach (var tool in tools)
            {
                if (ToolAvailability.IsEnabled(tool.Name) && ToolLoading.IsListed(tool.Name, session?.SessionId, listAll))
                {
                    toolInfos.Add(ConvertToToolInfo(tool));
                }
            }

            var result = new ToolsListResult
            {
                Tools = toolInfos
            };

            return JsonRpcResponse.Success(request.Id, result);
        }

        private static ToolInfo ConvertToToolInfo(IMcpTool tool)
        {
            return new ToolInfo
            {
                Name = tool.Name,
                Description = tool.Description,
                InputSchema = JObject.Parse(tool.InputSchema),
                Annotations = ToolCatalog.GetAnnotations(tool.Name)
            };
        }
    }
}
