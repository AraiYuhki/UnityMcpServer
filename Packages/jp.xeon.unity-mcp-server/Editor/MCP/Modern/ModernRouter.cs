using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityMcp.Handlers;
using UnityMcp.JsonRpc;

namespace UnityMcp.Modern
{
    /// <summary>
    /// MCP 2026-07-28 のリクエストを処理する。ツールの実行は従来方式のハンドラーを共用し、
    /// この方式で必須になった結果のフィールドを付け足す。
    /// </summary>
    public class ModernRouter
    {
        private const string ServerInfoMetaKey = "io.modelcontextprotocol/serverInfo";

        private readonly ToolsListHandler toolsListHandler = new ToolsListHandler();
        private readonly ToolsCallHandler toolsCallHandler = new ToolsCallHandler();
        private readonly ResourcesHandler resourcesHandler = new ResourcesHandler();
        private readonly PromptsHandler promptsHandler = new PromptsHandler();

        public async Task<JsonRpcResponse> RouteAsync(JsonRpcRequest request)
        {
            switch (request.Method)
            {
                case ModernProtocol.DiscoverMethod:
                    return Discover(request);
                case "tools/list":
                    return Complete(toolsListHandler.Handle(request), cacheable: true);
                case "tools/call":
                    return Complete(await toolsCallHandler.Handle(request), cacheable: false);
                case "resources/list":
                    return Complete(resourcesHandler.List(request), cacheable: true);
                case "resources/read":
                    return Complete(await resourcesHandler.Read(request), cacheable: false);
                case "prompts/list":
                    return Complete(promptsHandler.List(request), cacheable: true);
                case "prompts/get":
                    return Complete(promptsHandler.Get(request), cacheable: false);
                default:
                    return MethodNotFound(request);
            }
        }

        private static JsonRpcResponse Discover(JsonRpcRequest request)
        {
            var result = new
            {
                supportedVersions = new[] { ModernProtocol.Version },
                capabilities = new { tools = new { }, resources = new { }, prompts = new { } }
            };
            return Complete(JsonRpcResponse.Success(request.Id, result), cacheable: true);
        }

        /// <summary>
        /// 成功結果に resultType と serverInfo を、一覧系にはキャッシュ指定を付ける
        /// </summary>
        private static JsonRpcResponse Complete(JsonRpcResponse response, bool cacheable)
        {
            if (response.Error != null)
            {
                return response;
            }

            var result = JObject.FromObject(response.Result);
            result["resultType"] = "complete";
            result["_meta"] = new JObject { [ServerInfoMetaKey] = JObject.FromObject(ServerIdentity.Create()) };
            if (cacheable)
            {
                // ツールの有効・無効は随時変えられるため、キャッシュは使わせない
                result["ttlMs"] = 0;
                result["cacheScope"] = "private";
            }

            return JsonRpcResponse.Success(response.Id, result);
        }

        private static JsonRpcResponse MethodNotFound(JsonRpcRequest request)
        {
            var error = new JsonRpcError
            {
                Code = JsonRpcErrorCodes.MethodNotFound,
                Message = $"Method not found: {request.Method}"
            };
            return JsonRpcResponse.Failure(request.Id, error);
        }
    }
}
