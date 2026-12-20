#if MCP_UITOOLKIT
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityMcp.Tools.UiToolkit
{
    /// <summary>
    /// UIDocument内の要素の指定と一覧。要素は名前、または子の番号を並べたパス（"0/2/1"）で指定する。
    /// </summary>
    public static class UiToolkitElements
    {
        private const int MaxElements = 200;
        private static readonly Regex IndexPath = new(@"^\d+(/\d+)*$");

        public static VisualElement Require(GameObject target, string selector)
        {
            var root = RequireRoot(target);
            var element = IndexPath.IsMatch(selector) ? FindByIndex(root, selector) : root.Q(selector);
            return element ?? throw new InvalidOperationException(
                $"UI element '{selector}' not found. List the elements with get_canvas_info.");
        }

        public static List<UiElementInfo> Describe(GameObject target)
        {
            var root = RequireRoot(target);
            var space = UiToolkitScreenSpace.Of(root);
            var result = new List<UiElementInfo>();
            Collect(root, root, string.Empty, space, result);
            return result;
        }

        public static string TextOf(VisualElement element)
        {
            if (element is TextElement textElement && !string.IsNullOrEmpty(textElement.text))
            {
                return textElement.text;
            }

            return element is BaseField<string> field ? field.value : null;
        }

        private static VisualElement RequireRoot(GameObject target)
        {
            var document = target.GetComponent<UIDocument>();
            if (document == null || document.rootVisualElement?.panel == null)
            {
                throw new InvalidOperationException(
                    $"'{target.name}' has no active UIDocument. UI Toolkit elements exist only while it is enabled.");
            }

            return document.rootVisualElement;
        }

        private static VisualElement FindByIndex(VisualElement root, string path)
        {
            var current = root;
            foreach (var index in path.Split('/').Select(int.Parse))
            {
                if (index >= current.hierarchy.childCount)
                {
                    return null;
                }

                current = current.hierarchy[index];
            }

            return current;
        }

        private static void Collect(
            VisualElement root, VisualElement parent, string parentPath, UiToolkitScreenSpace space, List<UiElementInfo> result)
        {
            for (var i = 0; i < parent.hierarchy.childCount && result.Count < MaxElements; i++)
            {
                var element = parent.hierarchy[i];
                // 非表示の要素は配置が決まらず操作もできないので、子も含めて省く
                if (element.resolvedStyle.display == DisplayStyle.None)
                {
                    continue;
                }

                var path = parentPath.Length == 0 ? i.ToString() : $"{parentPath}/{i}";
                result.Add(UiElementInfo.Create(element, SelectorOf(root, element, path), space));
                Collect(root, element, path, space, result);
            }
        }

        private static string SelectorOf(VisualElement root, VisualElement element, string path)
        {
            // 同じ名前が複数あると別の要素を指すので、その場合は番号のパスを返す
            return !string.IsNullOrEmpty(element.name) && root.Q(element.name) == element ? element.name : path;
        }
    }

    public class UiElementInfo
    {
        [JsonProperty("element")]
        public string Selector { get; private set; }

        [JsonProperty("type")]
        public string Type { get; private set; }

        [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
        public string Text { get; private set; }

        /// <summary>中心のスクリーン座標（左下原点のピクセル）</summary>
        [JsonProperty("x")]
        public float X { get; private set; }

        [JsonProperty("y")]
        public float Y { get; private set; }

        [JsonProperty("enabled")]
        public bool Enabled { get; private set; }

        internal static UiElementInfo Create(VisualElement element, string selector, UiToolkitScreenSpace space)
        {
            var center = space.ToScreen(element.worldBound.center);
            return new UiElementInfo
            {
                Selector = selector,
                Type = element.GetType().Name,
                Text = UiToolkitElements.TextOf(element),
                X = center.x,
                Y = center.y,
                Enabled = element.enabledInHierarchy
            };
        }
    }
}
#endif
