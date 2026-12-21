using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityMcp.JsonRpc;

namespace UnityMcp.Handlers
{
    /// <summary>
    /// MCP の resources。クライアントが会話に添付できる、プロジェクトの現在の状態。
    /// </summary>
    public class ResourcesHandler
    {
        private static readonly (string Uri, string Name, string Description, string Tool, string Args)[] Resources =
        {
            ("unity://project", "Project", "Unity version, render pipeline, open scenes and packages", null, null),
            ("unity://scene/hierarchy", "Scene hierarchy", "Objects in the open scenes (3 levels)", "get_scene_hierarchy", "{\"maxDepth\":3}"),
            ("unity://console/errors", "Console errors", "Recent errors and exceptions", "get_console_logs", "{\"onlyErrors\":true,\"maxCount\":30}"),
            ("unity://compile", "Compile result", "Compile errors and warnings", "get_compile_errors", "{}")
        };

        public JsonRpcResponse List(JsonRpcRequest request)
        {
            var resources = Resources.Select(r => new JObject
            {
                ["uri"] = r.Uri,
                ["name"] = r.Name,
                ["description"] = r.Description,
                ["mimeType"] = "application/json"
            });
            return JsonRpcResponse.Success(request.Id, new JObject { ["resources"] = new JArray(resources) });
        }

        public async Task<JsonRpcResponse> Read(JsonRpcRequest request)
        {
            var uri = request.Params?.Value<string>("uri");
            var resource = Resources.FirstOrDefault(r => r.Uri == uri);
            if (resource.Uri == null)
            {
                return JsonRpcResponse.Failure(request.Id, new JsonRpcError
                {
                    Code = JsonRpcErrorCodes.InvalidParams,
                    Message = $"Unknown resource: {uri}"
                });
            }

            var value = resource.Tool == null ? ProjectInfo() : await McpToolRouter.Execute(resource.Tool, resource.Args);
            var content = new JObject
            {
                ["uri"] = uri,
                ["mimeType"] = "application/json",
                ["text"] = JsonConvert.SerializeObject(value)
            };
            return JsonRpcResponse.Success(request.Id, new JObject { ["contents"] = new JArray(content) });
        }

        private static object ProjectInfo()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            return new
            {
                unityVersion = Application.unityVersion,
                productName = Application.productName,
                renderPipeline = pipeline == null ? "Built-in" : pipeline.GetType().Name,
                activeScene = SceneManager.GetActiveScene().path,
                isPlaying = EditorApplication.isPlaying,
                packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                    .Where(p => p.isDirectDependency)
                    .OrderBy(p => p.name)
                    .Select(p => p.name + "@" + p.version)
            };
        }
    }
}
