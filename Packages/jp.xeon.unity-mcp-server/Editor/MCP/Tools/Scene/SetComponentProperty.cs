using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityMcp.Tools.Scene
{
    /// <summary>
    /// シーン上のGameObjectのコンポーネントプロパティを編集するツール
    /// </summary>
    public class SetComponentProperty : IMcpTool
    {
        public string Name => "set_component_property";

        public string Description =>
            "Set a serialized property of a component. Get propertyPath from get_component_info. Supports primitives, enum names, vectors, Color, asset paths, and LayerMask (name, names, 'Nothing', 'Everything' or bitmask).";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path or '#<instanceId>'.\"}," +
            "\"componentType\":{\"type\":\"string\",\"description\":\"e.g. 'Transform'\"}," +
            "\"propertyPath\":{\"type\":\"string\",\"description\":\"e.g. 'm_LocalPosition'\"}," +
            "\"value\":{\"description\":\"Matches the property type, e.g. {\\\"x\\\":1,\\\"y\\\":2,\\\"z\\\":3}\"}" +
            "},\"required\":[\"gameObjectPath\",\"componentType\",\"propertyPath\",\"value\"]}";

        public Task<object> Execute(string args)
        {
            var json = JObject.Parse(args);
            var gameObjectPath = json.Value<string>("gameObjectPath");
            var componentType = json.Value<string>("componentType");
            var propertyPath = json.Value<string>("propertyPath");
            var valueToken = json["value"];

            ValidateArgs(gameObjectPath, componentType, propertyPath, valueToken);

            var go = GameObjectLocator.Find(gameObjectPath);
            if (go == null)
            {
                throw new InvalidOperationException($"GameObject not found: '{gameObjectPath}'");
            }

            var component = FindComponent(go, componentType);
            if (component == null)
            {
                throw new InvalidOperationException(
                    $"Component '{componentType}' not found on '{gameObjectPath}'");
            }

            var so = new SerializedObject(component);
            var prop = so.FindProperty(propertyPath);
            if (prop == null)
            {
                throw new InvalidOperationException(
                    $"Property '{propertyPath}' not found on component '{componentType}'");
            }

            SerializedPropertyWriter.Apply(prop, valueToken);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(go.scene);

            var newValue = SerializedPropertyExtractor.GetPropertyValue(prop);
            var result = new SetComponentPropertyResult(gameObjectPath, componentType, propertyPath, newValue);
            return Task.FromResult<object>(result);
        }

        private static void ValidateArgs(string goPath, string compType, string propPath, JToken value)
        {
            if (string.IsNullOrEmpty(goPath))
            {
                throw new InvalidOperationException("gameObjectPath is required.");
            }

            if (string.IsNullOrEmpty(compType))
            {
                throw new InvalidOperationException("componentType is required.");
            }

            if (string.IsNullOrEmpty(propPath))
            {
                throw new InvalidOperationException("propertyPath is required.");
            }

            if (value == null)
            {
                throw new InvalidOperationException("value is required.");
            }
        }

        private static Component FindComponent(GameObject go, string typeName)
        {
            foreach (var component in go.GetComponents<Component>())
            {
                if (component == null)
                {
                    continue;
                }

                if (component.GetType().Name == typeName || component.GetType().FullName == typeName)
                {
                    return component;
                }
            }

            return null;
        }
    }

    internal class SetComponentPropertyResult
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; private set; }

        [JsonProperty("componentType")]
        public string ComponentType { get; private set; }

        [JsonProperty("propertyPath")]
        public string PropertyPath { get; private set; }

        [JsonProperty("newValue")]
        public object NewValue { get; private set; }

        [JsonProperty("message")]
        public string Message { get; private set; }

        public SetComponentPropertyResult(string goPath, string compType, string propPath, object newValue)
        {
            GameObjectPath = goPath;
            ComponentType = compType;
            PropertyPath = propPath;
            NewValue = newValue;
            Message = $"Property '{propPath}' on '{compType}' set to {JsonConvert.SerializeObject(newValue)}.";
        }
    }
}
