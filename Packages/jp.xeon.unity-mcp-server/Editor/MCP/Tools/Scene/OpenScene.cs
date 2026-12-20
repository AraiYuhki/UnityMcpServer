using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityMcp.Tools.Editor;
using UnityMcp.Tools.Console;

namespace UnityMcp.Tools.Scene
{
    /// <summary>
    /// 指定パスのシーンをUnity Editorで開くツール
    /// </summary>
    public class OpenScene : IMcpTool
    {
        public string Name => "open_scene";

        public string Description =>
            "Open a scene. Refuses if there are unsaved changes (never shows a dialog). Reports new console errors.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"scenePath\":{\"type\":\"string\",\"description\":\"e.g. 'Assets/Scenes/Main.unity'\"}," +
            "\"additive\":{\"type\":\"boolean\",\"description\":\"Keep the current scene open\",\"default\":false}," +
            "\"autoSave\":{\"type\":\"boolean\",\"description\":\"Save changes first\",\"default\":false}," +
            "\"discard\":{\"type\":\"boolean\",\"description\":\"Discard changes first\",\"default\":false}," +
            "\"failOnNewError\":{\"type\":\"boolean\",\"description\":\"Fail on new console errors\",\"default\":false}" +
            "},\"required\":[\"scenePath\"]}";

        public async Task<object> Execute(string args)
        {
            var parameters = ParseArgs(args);
            ValidateArgs(parameters);

            // Play Mode 中の変更は保存できず、抜けるときに元へ戻るため、確認しない
            var dirtyResolution = EditorApplication.isPlaying
                ? null
                : SceneDirtyGuard.Resolve("open_scene", parameters.AutoSave, parameters.Discard);
            var sinceToken = ConsoleLogCache.Checkpoint();

            var mode = parameters.Additive ? OpenSceneMode.Additive : OpenSceneMode.Single;
            var scene = EditorApplication.isPlaying
                ? await LoadInPlayMode(parameters.ScenePath, mode)
                : EditorSceneManager.OpenScene(parameters.ScenePath, mode);

            var digest = ConsoleErrorDigest.Capture(sinceToken);
            FailOnNewErrors(parameters, digest);

            var result = new OpenSceneResult(scene.name, scene.path, parameters.Additive)
            {
                DirtySceneResolution = dirtyResolution,
                NewConsoleErrors = digest
            };
            return result;
        }

        // ビルド設定に無いシーンも読める。読み込みは次のフレーム以降に終わる
        private static async Task<UnityEngine.SceneManagement.Scene> LoadInPlayMode(string path, OpenSceneMode mode)
        {
            var loadMode = mode == OpenSceneMode.Additive ? LoadSceneMode.Additive : LoadSceneMode.Single;
            var scene = EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(loadMode));
            while (!scene.isLoaded)
            {
                await PlayerLoopDriver.WaitForNextFrameAsync();
            }

            // Start まで実行させる
            await PlayerLoopDriver.WaitForNextFrameAsync();
            return scene;
        }

        private static void ValidateArgs(OpenSceneArgs parameters)
        {
            if (string.IsNullOrEmpty(parameters.ScenePath))
            {
                throw new InvalidOperationException("scenePath is required.");
            }

            if (!parameters.ScenePath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"File is not a scene: '{parameters.ScenePath}'");
            }
        }

        private static void FailOnNewErrors(OpenSceneArgs parameters, ConsoleErrorDigest digest)
        {
            if (!parameters.FailOnNewError || !digest.HasErrors())
            {
                return;
            }

            throw new InvalidOperationException(digest.BuildFailureMessage("open_scene"));
        }

        private static OpenSceneArgs ParseArgs(string args)
        {
            if (string.IsNullOrEmpty(args))
            {
                return new OpenSceneArgs();
            }

            return JsonConvert.DeserializeObject<OpenSceneArgs>(args) ?? new OpenSceneArgs();
        }
    }

    internal class OpenSceneArgs
    {
        [JsonProperty("scenePath")]
        public string ScenePath { get; set; } = string.Empty;

        [JsonProperty("additive")]
        public bool Additive { get; set; } = false;

        [JsonProperty("autoSave")]
        public bool AutoSave { get; set; } = false;

        [JsonProperty("discard")]
        public bool Discard { get; set; } = false;

        [JsonProperty("failOnNewError")]
        public bool FailOnNewError { get; set; } = false;
    }

    internal class OpenSceneResult
    {
        [JsonProperty("sceneName")]
        public string SceneName { get; private set; }

        [JsonProperty("scenePath")]
        public string ScenePath { get; private set; }

        [JsonProperty("additive")]
        public bool Additive { get; private set; }

        [JsonProperty("message")]
        public string Message { get; private set; }

        /// <summary>未保存の変更に対して行った処理（保存／破棄）。何も無ければnull。</summary>
        [JsonProperty("dirtySceneResolution")]
        public string DirtySceneResolution { get; set; }

        /// <summary>シーンを開く間に新規発生したコンソールエラーの要約</summary>
        [JsonProperty("newConsoleErrors")]
        public ConsoleErrorDigest NewConsoleErrors { get; set; }

        public OpenSceneResult(string sceneName, string scenePath, bool additive)
        {
            SceneName = sceneName;
            ScenePath = scenePath;
            Additive = additive;
            Message = additive
                ? $"Scene '{sceneName}' opened additively."
                : $"Scene '{sceneName}' opened.";
        }
    }
}
