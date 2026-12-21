using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityMcp.Tools.Animation;
using UnityMcp.Tools.Asset;
using UnityMcp.Tools.Automation;
using UnityMcp.Tools.Build;
using UnityMcp.Tools.Code;
using UnityMcp.Tools.Compile;
using UnityMcp.Tools.Console;
using UnityMcp.Tools.Editor;
using UnityMcp.Tools.Material;
using UnityMcp.Tools.Prefab;
using UnityMcp.Tools.Runtime;
using UnityMcp.Tools.Scene;
using UnityMcp.Tools.Verify;
#if MCP_INPUT_SYSTEM || MCP_UGUI
using UnityMcp.Tools.InputSimulation;
#endif

namespace UnityMcp
{
    /// <summary>
    /// MCPツールのルーティングを管理するクラス
    /// ツールの登録と実行を担当する
    /// </summary>
    public static class McpToolRouter
    {
        /// <summary>
        /// 登録されたツールの辞書
        /// キー: ツール名、値: IMcpToolインスタンス
        /// </summary>
        private static Dictionary<string, IMcpTool> toolList = new();

        /// <summary>
        /// ツールリストを初期化し、デフォルトのツールを登録する
        /// サーバー起動時に呼び出される
        /// </summary>
        public static void Initialize()
        {
            toolList.Clear();
            var editModeTestTool = new RunTests(
                "run_editmode_tests",
                "Start EditMode tests. Filter with testNames/groupNames/categoryNames/assemblyNames, onlyFailures or changedFilesOnly; all tests otherwise. Returns once started; poll 'get_editmode_test_results'.",
                TestMode.EditMode);
            var playModeTestTool = new RunTests(
                "run_playmode_tests",
                "Start PlayMode tests. Filter with testNames/groupNames/categoryNames/assemblyNames, onlyFailures or changedFilesOnly; all tests otherwise. Returns once started; poll 'get_playmode_test_results'.",
                TestMode.PlayMode);
            var getEditModeTestResultsTool = new GetTestResults(
                "get_editmode_test_results",
                "Result of 'run_editmode_tests': status 'running', 'not_started', 'error', or 'completed' with failures.",
                TestMode.EditMode,
                "run_editmode_tests");
            var getPlayModeTestResultsTool = new GetTestResults(
                "get_playmode_test_results",
                "Result of 'run_playmode_tests': status 'running', 'not_started', 'error', or 'completed' with failures.",
                TestMode.PlayMode,
                "run_playmode_tests");
            TryRegisterTool(new CheckStatus());
            TryRegisterTool(editModeTestTool);
            TryRegisterTool(playModeTestTool);
            TryRegisterTool(getEditModeTestResultsTool);
            TryRegisterTool(getPlayModeTestResultsTool);
            TryRegisterTool(new GetCompileErrors());
            TryRegisterTool(new CompileAndWait());
            TryRegisterTool(new GetSceneHierarchy());
            TryRegisterTool(new FindMissingReferences());
            TryRegisterTool(new GetAssetList());
            TryRegisterTool(new GetConsoleLogs());
            TryRegisterTool(new GetComponentInfo());
            TryRegisterTool(new SetComponentProperty());
            TryRegisterTool(new OpenScene());
            TryRegisterTool(new SaveScene());
            TryRegisterTool(new SaveSceneAs());
            TryRegisterTool(new TakeScreenshot());
            TryRegisterTool(new AddComponent());
            TryRegisterTool(new RemoveComponent());
            TryRegisterTool(new CreateGameObject());
            TryRegisterTool(new DeleteGameObject());
            TryRegisterTool(new MoveGameObject());
            TryRegisterTool(new DuplicateGameObject());
            TryRegisterTool(new GetPrefabHierarchy());
            TryRegisterTool(new GetPrefabComponentInfo());
            TryRegisterTool(new CreatePrefab());
            TryRegisterTool(new SetPrefabComponentProperty());
            TryRegisterTool(new CreateScript());
            TryRegisterTool(new ReadScript());
            TryRegisterTool(new CreateAsset());
            TryRegisterTool(new DeleteAsset());
            TryRegisterTool(new MoveAsset());
            TryRegisterTool(new ImportAsset());
            TryRegisterTool(new EnterPlayMode());
            TryRegisterTool(new ExitPlayMode());
            TryRegisterTool(new GetPlayModeState());
            TryRegisterTool(new StepFrames());
            TryRegisterTool(new UndoOperation());
            TryRegisterTool(new RedoOperation());
            TryRegisterTool(new GetMaterialProperties());
            TryRegisterTool(new SetMaterialProperty());
            TryRegisterTool(new GetCanvasInfo());
            TryRegisterTool(new SetRectTransform());
            TryRegisterTool(new GetAnimatorParameters());
            TryRegisterTool(new GetAnimationClips());
            TryRegisterTool(new Raycast());
            TryRegisterTool(new BakeNavMesh());
            TryRegisterTool(new GetBuildSettings());
            TryRegisterTool(new BuildProject());
            TryRegisterTool(new ExecuteCSharp());
            TryRegisterTool(new ExecuteMenuItem());
            TryRegisterTool(new SetTimeControl());
            TryRegisterTool(new GetRuntimeValue());
            TryRegisterTool(new WaitFor());
            TryRegisterTool(new Tools.Meta.LoadTools());
            TryRegisterTool(new Tools.Meta.CallTool());
            TryRegisterTool(new BuildObjects());
            TryRegisterTool(new Tools.Particles.EditParticles());
            TryRegisterTool(new Tools.Docs.LookupApi());
            TryRegisterTool(new Tools.Profiling.ProfileFrames());
            TryRegisterTool(new Tools.Scene.BakeLighting());
            TryRegisterTool(new Tools.Animation.CreateAnimationClip());
            TryRegisterTool(new Tools.Animation.CreateAnimatorController());
            TryRegisterTool(new GetAssetProperties());
            TryRegisterTool(new SetAssetProperties());
            TryRegisterTool(new Tools.Script.EditScript());
            TryRegisterTool(new Tools.Script.ValidateScript());
            TryRegisterTool(new Tools.Package.ManagePackages());
            TryRegisterTool(new CreateMaterial());
            TryRegisterTool(new CreateSprite());
            TryRegisterTool(new GetInteractables());
            TryRegisterTool(new RunScenario());
            TryRegisterTool(new RunMonkeyTest());
            TryRegisterTool(new VerifyChanges());
            TryRegisterTool(new GetVerificationResult());
#if MCP_INPUT_SYSTEM
            TryRegisterTool(new SimulateKeyboard());
            TryRegisterTool(new SimulateMouse());
            TryRegisterTool(new SimulateGamepad());
            TryRegisterTool(new SimulateTouch());
#endif
#if MCP_UGUI
            TryRegisterTool(new SimulateUiClick());
            TryRegisterTool(new SimulateUiDrag());
            TryRegisterTool(new SimulateUiGesture());
            TryRegisterTool(new SimulateUiTextInput());
#endif
            RegisterDiscoveredTools();
        }

        /// <summary>
        /// [McpTool]属性が付与されたツールを収集して登録する。
        /// 組み込みツールの登録後に呼ぶことで、外部ツールが組み込みツールを上書きしないようにする。
        /// </summary>
        private static void RegisterDiscoveredTools()
        {
            var tools = McpToolDiscovery.CollectTools();
            foreach (var tool in tools)
            {
                RegisterDiscoveredTool(tool);
            }
        }

        /// <summary>
        /// 自動収集したツールを登録する。名前が衝突した場合は警告を出して登録しない。
        /// </summary>
        private static void RegisterDiscoveredTool(IMcpTool tool)
        {
            if (TryRegisterTool(tool))
            {
                return;
            }
            Debug.LogWarning($"[MCP] Tool name '{tool.Name}' from {tool.GetType().FullName} is already registered. Skipped.");
        }

        /// <summary>
        /// IMcpToolインスタンスをツールとして登録する
        /// 同名のツールが既に登録されている場合は登録せずfalseを返す
        /// </summary>
        /// <param name="tool">登録するツール</param>
        /// <returns>登録に成功した場合true</returns>
        public static bool TryRegisterTool(IMcpTool tool)
        {
            return toolList.TryAdd(tool.Name, tool);
        }
        
        /// <summary>
        /// 登録されたツールのリストを取得する
        /// </summary>
        /// <returns>登録済みツールの読み取り専用リスト</returns>
        public static IReadOnlyList<IMcpTool> GetToolList()
        {
            return new List<IMcpTool>(toolList.Values);
        }

        /// <summary>
        /// 指定されたツールを実行する
        /// </summary>
        /// <param name="toolName">実行するツール名</param>
        /// <param name="arguments">ツールに渡す引数（JSON文字列）</param>
        /// <returns>ツールの実行結果</returns>
        /// <exception cref="InvalidOperationException">指定されたツールが見つからない場合</exception>
        public static async Task<object> Execute(string toolName, string arguments)
        {
            if (!toolList.TryGetValue(toolName, out var tool))
            {
                throw new InvalidOperationException($"Unknown tool: {toolName}");
            }
            return await tool.Execute(arguments);
        }
    }
}
