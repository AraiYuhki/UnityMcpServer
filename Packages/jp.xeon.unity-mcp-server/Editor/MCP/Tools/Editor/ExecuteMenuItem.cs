using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityMcp.Tools.Console;

namespace UnityMcp.Tools.Editor
{
    /// <summary>
    /// Editorのメニューを実行するツール。専用のツールが無いEditor操作や、プロジェクト独自のメニューに使う。
    /// </summary>
    public class ExecuteMenuItem : IMcpTool
    {
        // サーバーごと終了するものと、許可設定を自分で変えられるもの
        private static readonly string[] Blocked = { "File/Exit", "File/Quit", "Tools/Allow MCP" };

        public string Name => MenuExecutionPermission.ToolName;

        public string Description =>
            "Run an Editor menu item. Avoid items that open a dialog: it blocks the server until the user closes it.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"menuPath\":{\"type\":\"string\",\"description\":\"e.g. 'Assets/Reimport All'\"}" +
            "},\"required\":[\"menuPath\"]}";

        public static bool IsBlocked(string menuPath)
        {
            return Blocked.Any(blocked => menuPath.Trim().StartsWith(blocked, StringComparison.OrdinalIgnoreCase));
        }

        public Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<ExecuteMenuItemArgs>(args ?? "{}") ?? new ExecuteMenuItemArgs();
            var path = parameters.MenuPath;
            if (string.IsNullOrEmpty(path) || IsBlocked(path))
            {
                throw new InvalidOperationException($"This menu item cannot be run: '{path}'");
            }

            var sinceToken = ConsoleLogCache.Checkpoint();
            if (!EditorApplication.ExecuteMenuItem(path))
            {
                throw new InvalidOperationException($"Menu item not found or disabled: '{path}'");
            }

            return Task.FromResult<object>(new
            {
                ok = true,
                menuPath = path,
                newConsoleErrors = ConsoleErrorDigest.Capture(sinceToken)
            });
        }
    }

    internal class ExecuteMenuItemArgs
    {
        [JsonProperty("menuPath")]
        public string MenuPath { get; set; }
    }
}
