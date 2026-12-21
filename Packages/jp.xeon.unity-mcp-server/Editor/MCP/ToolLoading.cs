using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityMcp
{
    /// <summary>
    /// 一覧に載せるツールを、よく使うものと、セッションで読み込んだものに絞る。
    /// 全ツールの定義を毎回送るとクライアントの文脈を大きく消費するため。
    /// </summary>
    public static class ToolLoading
    {
        public const string LoadToolName = "load_tools";
        public const string CallToolName = "call_tool";

        private const string StateKeyPrefix = "UnityMcp.LoadedTools.";

        /// <summary>最初から一覧に載せるツール</summary>
        private static readonly HashSet<string> CoreTools = new(StringComparer.Ordinal)
        {
            LoadToolName, CallToolName,
            "check_status", "verify_changes", "get_verification_result", "get_compile_errors", "get_console_logs",
            "get_scene_hierarchy", "get_component_info", "build_objects", "set_component_property", "add_component",
            "open_scene", "save_scene", "enter_play_mode", "exit_play_mode", "take_screenshot", "lookup_api", "validate_script"
        };

        public static bool IsCore(string toolName)
        {
            return CoreTools.Contains(toolName);
        }

        /// <summary>
        /// 一覧に載せるか。sessionId が無い（セッションを持たない方式の）場合は、よく使うものだけ。
        /// </summary>
        public static bool IsListed(string toolName, string sessionId, bool listAll)
        {
            return listAll || IsCore(toolName) || Loaded(sessionId).Contains(toolName);
        }

        /// <summary>
        /// 分類名かツール名を読み込み済みにして、該当したツール名を返す。
        /// </summary>
        public static IReadOnlyList<string> Load(string sessionId, IEnumerable<string> entries, IEnumerable<string> allTools)
        {
            var wanted = new HashSet<string>(entries.Select(entry => entry.Trim()), StringComparer.OrdinalIgnoreCase);
            var matched = allTools
                .Where(tool => !IsCore(tool) && (wanted.Contains(tool) || wanted.Contains(ToolCatalog.GetCategory(tool))))
                .ToList();
            if (sessionId != null && matched.Count > 0)
            {
                Save(sessionId, Loaded(sessionId).Union(matched));
            }

            return matched;
        }

        /// <summary>分類ごとのツール名。よく使うものは除く</summary>
        public static IReadOnlyDictionary<string, List<string>> Groups(IEnumerable<string> allTools)
        {
            return allTools
                .Where(tool => !IsCore(tool))
                .GroupBy(ToolCatalog.GetCategory)
                .OrderBy(group => group.Key)
                .ToDictionary(group => group.Key, group => group.OrderBy(name => name).ToList());
        }

        // ドメインリロード後もセッションは続くため、Editor の SessionState に残す
        private static HashSet<string> Loaded(string sessionId)
        {
            if (sessionId == null)
            {
                return new HashSet<string>();
            }

            var stored = UnityEditor.SessionState.GetString(StateKeyPrefix + sessionId, string.Empty);
            return new HashSet<string>(stored.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static void Save(string sessionId, IEnumerable<string> tools)
        {
            UnityEditor.SessionState.SetString(StateKeyPrefix + sessionId, string.Join(",", tools));
        }
    }
}
