using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// uGUIとUI Toolkitの操作できる要素をまとめて、名前順で返す。順序を固定して、乱数の種で再現できるようにする。
    /// </summary>
    public static class InteractableFinder
    {
        public static List<Interactable> Find(string include = null, string exclude = null)
        {
            var items = new List<Interactable>();
#if MCP_UGUI
            items.AddRange(UguiInteractableFinder.Find());
#endif
#if MCP_UITOOLKIT && MCP_UGUI
            items.AddRange(UiToolkitInteractableFinder.Find());
#endif
            return items
                .Where(item => string.IsNullOrEmpty(include) || IsMatch(item, include))
                .Where(item => string.IsNullOrEmpty(exclude) || !IsMatch(item, exclude))
                .OrderBy(item => item.GameObjectPath, StringComparer.Ordinal)
                .ThenBy(item => item.Element, StringComparer.Ordinal)
                .ToList();
        }

        private static bool IsMatch(Interactable item, string pattern)
        {
            return Regex.IsMatch($"{item.GameObjectPath} {item.Element} {item.Label}", pattern);
        }
    }
}
