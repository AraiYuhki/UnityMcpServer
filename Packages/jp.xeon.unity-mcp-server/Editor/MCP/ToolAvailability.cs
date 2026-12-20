using System;
using System.Collections.Generic;
using UnityMcp.Tools.Code;
using UnityMcp.Tools.Editor;

namespace UnityMcp
{
    /// <summary>
    /// 設定で無効化されたツールを判定する。
    /// </summary>
    public static class ToolAvailability
    {
        /// <summary>
        /// ツール名と分類名のどちらも無効化対象に含まれていなければ有効。
        /// </summary>
        public static bool IsEnabled(string toolName, IReadOnlyList<string> disabled)
        {
            var category = ToolCatalog.GetCategory(toolName);
            foreach (var entry in disabled)
            {
                if (Matches(entry, toolName) || Matches(entry, category))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// プロジェクトの設定アセットと利用者の許可設定に従って判定する。メインスレッドから呼ぶこと。
        /// </summary>
        public static bool IsEnabled(string toolName)
        {
            if (toolName == CodeExecutionPermission.ToolName && !CodeExecutionPermission.IsAllowed)
            {
                return false;
            }

            if (toolName == MenuExecutionPermission.ToolName && !MenuExecutionPermission.IsAllowed)
            {
                return false;
            }

            var setting = McpServerSetting.LoadFromProject();
            return setting == null || IsEnabled(toolName, setting.DisabledTools);
        }

        private static bool Matches(string entry, string value)
        {
            return string.Equals(entry?.Trim(), value, StringComparison.OrdinalIgnoreCase);
        }
    }
}
