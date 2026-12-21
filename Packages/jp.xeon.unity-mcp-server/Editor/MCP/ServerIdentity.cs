using UnityEditor.PackageManager;
using UnityMcp.Models;

namespace UnityMcp
{
    /// <summary>
    /// クライアントへ名乗るサーバー情報
    /// </summary>
    public static class ServerIdentity
    {
        /// <summary>
        /// 実行時にオブジェクトを組み立てるコードを書くより、Editorで配置して保存するほうを選ぶよう伝える
        /// </summary>
        public const string Instructions =
            "Tools for the Unity Editor that is open on this project. " +
            "Build content in the Editor, not in code: place objects with build_objects in the scene or directly inside " +
            "prefab assets, make materials and simple sprites with create_material and create_sprite, then save. " +
            "Write scripts for behaviour, not to spawn or lay out objects that could be placed in a scene or prefab " +
            "(instantiate prefabs at runtime only for things created during play). " +
            "Only common tools are listed at first: use load_tools for tests, prefabs, assets, input, automation and more. " +
            "Before using an unfamiliar Unity API, check it with lookup_api; check script changes with validate_script. " +
            "After editing scripts, call verify_changes. For Play Mode testing use get_interactables, run_scenario and run_monkey_test.";

        /// <summary>
        /// package.json のバージョンを持つサーバー情報を作る。メインスレッドから呼ぶこと。
        /// </summary>
        public static ServerInfo Create()
        {
            var package = PackageInfo.FindForAssembly(typeof(ServerIdentity).Assembly);
            return new ServerInfo
            {
                Name = "unity-mcp-server",
                Version = package?.version ?? "unknown"
            };
        }
    }
}
