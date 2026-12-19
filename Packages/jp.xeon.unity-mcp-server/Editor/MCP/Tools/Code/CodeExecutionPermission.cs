using UnityEditor;

namespace UnityMcp.Tools.Code
{
    /// <summary>
    /// C#実行の許可設定。既定は無効。
    /// git管理外の UserSettings に保存するため、リポジトリを取得しただけで有効になることはない。
    /// </summary>
    public static class CodeExecutionPermission
    {
        public const string ToolName = "execute_csharp";

        private const string Key = "UnityMcp.AllowCodeExecution";
        private const string MenuPath = "Tools/Allow MCP C# Execution";

        public static bool IsAllowed => EditorUserSettings.GetConfigValue(Key) == "true";

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorUserSettings.SetConfigValue(Key, IsAllowed ? "false" : "true");
        }

        [MenuItem(MenuPath, true)]
        private static bool UpdateMenuCheck()
        {
            Menu.SetChecked(MenuPath, IsAllowed);
            return true;
        }
    }
}
