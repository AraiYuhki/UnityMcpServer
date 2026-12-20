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
            "Serialized field values of a GameObject's components.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path or '#<instanceId>'.\"}," +
            "\"componentType\":{\"type\":\"string\",\"description\":\"Only this component type\"}" +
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
