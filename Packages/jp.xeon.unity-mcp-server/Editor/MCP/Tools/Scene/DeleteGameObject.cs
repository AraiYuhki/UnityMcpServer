using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityMcp.Tools.Scene
{
    /// <summary>
    /// シーン上のGameObjectを削除するツール
    /// </summary>
    public class DeleteGameObject : IMcpTool
    {
        public string Name => "delete_gameobject";

        public string Description =>
            "Delete a GameObject (undoable).";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path or '#<instanceId>'.\"}" +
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

            var scene = go.scene;
            Undo.DestroyObjectImmediate(go);
            EditorSceneManager.MarkSceneDirty(scene);

            var result = new DeleteGameObjectResult(parameters.GameObjectPath);
            return Task.FromResult<object>(result);
        }

        private static DeleteGameObjectArgs ParseArgs(string args)
        {
            if (string.IsNullOrEmpty(args))
            {
                return new DeleteGameObjectArgs();
            }

            return JsonConvert.DeserializeObject<DeleteGameObjectArgs>(args) ?? new DeleteGameObjectArgs();
        }
    }

    internal class DeleteGameObjectArgs
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; set; } = string.Empty;
    }

    internal class DeleteGameObjectResult
    {
        [JsonProperty("deletedPath")]
        public string DeletedPath { get; private set; }

        [JsonProperty("message")]
        public string Message { get; private set; }

        public DeleteGameObjectResult(string deletedPath)
        {
            DeletedPath = deletedPath;
            Message = $"GameObject '{deletedPath}' has been deleted.";
        }
    }
}
