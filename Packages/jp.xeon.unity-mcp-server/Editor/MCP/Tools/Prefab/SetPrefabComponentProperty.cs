using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tools.Prefab
{
    /// <summary>
    /// プレハブアセット内のコンポーネントのシリアライズプロパティを編集するツール
    /// </summary>
    public class SetPrefabComponentProperty : IMcpTool
    {
        public string Name => "set_prefab_component_property";

        public string Description =>
            "Set a serialized property in a prefab and save it. Same value types as set_component_property.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"assetPath\":{\"type\":\"string\",\"description\":\"Prefab path\"}," +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Child path in the prefab; root if omitted\"}," +
            "\"componentType\":{\"type\":\"string\",\"description\":\"e.g. 'Transform'\"}," +
            "\"propertyPath\":{\"type\":\"string\",\"description\":\"From get_prefab_component_info\"}," +
            "\"value\":{\"description\":\"Matches the property type\"}" +
            "},\"required\":[\"assetPath\",\"componentType\",\"propertyPath\",\"value\"]}";

        public Task<object> Execute(string args)
        {
            var json = JObject.Parse(args);
            var assetPath = json.Value<string>("assetPath");
            var gameObjectPath = json.Value<string>("gameObjectPath") ?? string.Empty;
            var componentType = json.Value<string>("componentType");
            var propertyPath = json.Value<string>("propertyPath");
            var valueToken = json["value"];

            ValidateArgs(assetPath, componentType, propertyPath, valueToken);

            var root = PrefabUtility.LoadPrefabContents(assetPath);
            if (root == null)
            {
                throw new InvalidOperationException($"Failed to load Prefab: '{assetPath}'");
            }

            try
            {
                var target = FindTarget(root, gameObjectPath);
                if (target == null)
                {
                    throw new InvalidOperationException(
                        $"GameObject not found in Prefab: '{gameObjectPath}'");
                }

                var component = FindComponent(target, componentType);
                if (component == null)
                {
                    throw new InvalidOperationException(
                        $"Component '{componentType}' not found on '{target.name}'");
                }

                var so = new SerializedObject(component);
                var prop = so.FindProperty(propertyPath);
                if (prop == null)
                {
                    throw new InvalidOperationException(
                        $"Property '{propertyPath}' not found on component '{componentType}'");
                }

                SerializedPropertyWriter.Apply(prop, valueToken, path => FindTarget(root, path));
                so.ApplyModifiedProperties();

                PrefabUtility.SaveAsPrefabAsset(root, assetPath);

                var newValue = SerializedPropertyExtractor.GetPropertyValue(prop);
                var displayPath = string.IsNullOrEmpty(gameObjectPath) ? root.name : $"{root.name}/{gameObjectPath}";
                var result = new SetPrefabComponentPropertyResult(assetPath, displayPath, componentType, propertyPath, newValue);
                return Task.FromResult<object>(result);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ValidateArgs(string assetPath, string compType, string propPath, JToken value)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                throw new InvalidOperationException("assetPath is required.");
            }

            if (!assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Asset is not a Prefab: '{assetPath}'");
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

        private static GameObject FindTarget(GameObject root, string childPath)
        {
            if (string.IsNullOrEmpty(childPath))
            {
                return root;
            }

            var child = root.transform.Find(childPath);
            return child != null ? child.gameObject : null;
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

    internal class SetPrefabComponentPropertyResult
    {
        [JsonProperty("assetPath")]
        public string AssetPath { get; private set; }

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

        public SetPrefabComponentPropertyResult(
            string assetPath,
            string goPath,
            string compType,
            string propPath,
            object newValue)
        {
            AssetPath = assetPath;
            GameObjectPath = goPath;
            ComponentType = compType;
            PropertyPath = propPath;
            NewValue = newValue;
            Message = $"Property '{propPath}' on '{compType}' in Prefab '{assetPath}' set to {JsonConvert.SerializeObject(newValue)}.";
        }
    }
}
