using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityMcp.Tools.Scene
{
    /// <summary>
    /// 指定GameObjectにアタッチされているコンポーネントの詳細情報を返すツール
    /// </summary>
    public class GetComponentInfo : IMcpTool
    {
        public string Name => "get_component_info";

        public string Description =>
            "Get detailed information about components attached to a specified GameObject. " +
            "Specify the GameObject by its hierarchy path (e.g. 'Canvas/Panel/Button'). " +
            "Returns serialized field values for each component. " +
            "Use get_scene_hierarchy first to find the correct path.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path from scene root (e.g. 'Canvas/Panel/Button') Also accepts '#<instanceId>'.\"}," +
            "\"componentType\":{\"type\":\"string\",\"description\":\"Filter by component type name (e.g. 'Button'). If omitted, all components are returned.\"}" +
            "},\"required\":[\"gameObjectPath\"]}";

        public Task<object> Execute(string args)
        {
            var parameters = ParseArgs(args);

            if (string.IsNullOrEmpty(parameters.GameObjectPath))
            {
                throw new InvalidOperationException("gameObjectPath is required.");
            }

            var go = GameObjectLocator.Find(parameters.GameObjectPath);
            if (go == null)
            {
                throw new InvalidOperationException($"GameObject not found: '{parameters.GameObjectPath}'");
            }

            var components = SerializedPropertyExtractor.CollectComponentDetails(go, parameters.ComponentType);
            var result = ComponentInfoResult.Create(go, parameters.GameObjectPath, components);
            return Task.FromResult<object>(result);
        }

        private static GetComponentInfoArgs ParseArgs(string args)
        {
            if (string.IsNullOrEmpty(args))
            {
                return new GetComponentInfoArgs();
            }

            return JsonConvert.DeserializeObject<GetComponentInfoArgs>(args) ?? new GetComponentInfoArgs();
        }
    }

    internal class GetComponentInfoArgs
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; set; } = string.Empty;

        [JsonProperty("componentType")]
        public string ComponentType { get; set; } = string.Empty;
    }
}
