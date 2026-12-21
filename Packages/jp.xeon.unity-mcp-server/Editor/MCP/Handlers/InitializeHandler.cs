using UnityMcp.JsonRpc;
using UnityMcp.Models;

namespace UnityMcp.Handlers
{
    public class InitializeHandler
    {
        private const string SupportedProtocolVersion = "2025-03-26";

        public JsonRpcResponse Handle(JsonRpcRequest request, McpSession session)
        {
            var initParams = request.Params?.ToObject<InitializeParams>();
            var clientProtocol = initParams?.ProtocolVersion;
            var clientInfo = initParams?.ClientInfo;

            session.MarkInitializing(clientProtocol, clientInfo);

            var result = new InitializeResult
            {
                ProtocolVersion = SupportedProtocolVersion,
                ServerInfo = ServerIdentity.Create(),
                Instructions = ServerIdentity.Instructions,
                Capabilities = new ServerCapabilities
                {
                    Tools = new ToolsCapability
                    {
                        ListChanged = true
                    },
                    Resources = new { },
                    Prompts = new { }
                }
            };

            return JsonRpcResponse.Success(request.Id, result);
        }
    }
}
