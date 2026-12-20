#if MCP_UITOOLKIT && MCP_UGUI
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UnityMcp.Tools.UiToolkit;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// UIDocument内の標準の操作部品を集める。独自要素にコールバックを登録しただけのものは判別できない。
    /// </summary>
    internal static class UiToolkitInteractableFinder
    {
        public static IEnumerable<Interactable> Find()
        {
#if UNITY_6000_6_OR_NEWER
            var documents = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude);
#else
            var documents = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
            var result = new List<Interactable>();
            foreach (var document in documents.Where(d => d.isActiveAndEnabled && d.rootVisualElement?.panel != null))
            {
                // 入れ子のUIDocumentは親の走査に含まれる
                if (document.transform.parent == null || document.transform.parent.GetComponentInParent<UIDocument>() == null)
                {
                    Collect(document, document.rootVisualElement, string.Empty, result);
                }
            }

            return result;
        }

        private static void Collect(UIDocument document, VisualElement parent, string parentPath, List<Interactable> result)
        {
            for (var i = 0; i < parent.hierarchy.childCount; i++)
            {
                var element = parent.hierarchy[i];
                if (element.resolvedStyle.display == DisplayStyle.None || element.resolvedStyle.visibility == Visibility.Hidden)
                {
                    continue;
                }

                var path = parentPath.Length == 0 ? i.ToString() : $"{parentPath}/{i}";
                var action = ActionOf(element);
                if (action != null)
                {
                    result.Add(Create(document, element, path, action));
                }

                // スクロール以外の操作部品の中は、部品の内部構造なので辿らない
                if (action == null || action == "scroll")
                {
                    Collect(document, element, path, result);
                }
            }
        }

        private static string ActionOf(VisualElement element)
        {
            switch (element)
            {
                case Button:
                case Toggle:
                case RadioButton:
                case DropdownField:
                    return "click";
                case Slider:
                case SliderInt:
                    return "drag";
                case BaseField<string>:
                    return "text";
                case ScrollView:
                    return "scroll";
                default:
                    return null;
            }
        }

        private static Interactable Create(UIDocument document, VisualElement element, string path, string action)
        {
            var root = document.rootVisualElement;
            var space = UiToolkitScreenSpace.Of(root);
            var center = space.ToScreen(element.worldBound.center);
            var corner = space.ToScreen(element.worldBound.max);
            var unique = !string.IsNullOrEmpty(element.name) && root.Q(element.name) == element;
            return new Interactable
            {
                GameObjectPath = GameObjectLocator.ToPath(document.gameObject),
                Element = unique ? element.name : path,
                Type = element.GetType().Name,
                Label = element is Toggle toggle ? toggle.label : UiToolkitElements.TextOf(element),
                Actions = new List<string> { action },
                X = center.x,
                Y = center.y,
                Width = Mathf.Abs(corner.x - center.x) * 2f,
                Height = Mathf.Abs(corner.y - center.y) * 2f,
                Blocked = UiToolkitInput.FindObstacle(element)
            };
        }
    }
}
#endif
