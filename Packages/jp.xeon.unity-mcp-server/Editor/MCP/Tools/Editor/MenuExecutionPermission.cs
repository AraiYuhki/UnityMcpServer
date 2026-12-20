using UnityEditor;

namespace UnityMcp.Tools.Editor
{
    /// <summary>
    /// メニュー実行の許可設定。メニューは何でも起こせるため、C#実行と同様に既定は無効。
    /// </summary>
    public static class MenuExecutionPermission
    {
        public const string ToolName = "execute_menu_item";

        private const string Key = "UnityMcp.AllowMenuExecution";
        private const string MenuPath = "Tools/Allow MCP Menu Execution";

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
