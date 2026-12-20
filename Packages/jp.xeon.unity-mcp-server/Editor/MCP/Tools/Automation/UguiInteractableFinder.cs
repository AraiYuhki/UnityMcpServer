#if MCP_UGUI
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityMcp.Tools.InputSimulation;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// ポインタイベントを受け取るGameObject（uGUIと、EventSystemで操作できるワールド上の物体）を集める。
    /// </summary>
    internal static class UguiInteractableFinder
    {
        public static IEnumerable<Interactable> Find()
        {
#if UNITY_6000_6_OR_NEWER
            var behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
#else
            var behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
            return behaviours
                .Where(IsHandler)
                .GroupBy(behaviour => behaviour.gameObject)
                .Select(group => Create(group.Key, group.ToList()))
                .Where(item => item.Actions.Count > 0);
        }

        private static bool IsHandler(MonoBehaviour behaviour)
        {
            // UI Toolkit が EventSystem へ橋渡しする部品は、要素の側で数える
            var space = behaviour.GetType().Namespace;
            return behaviour.isActiveAndEnabled
                   && space != "UnityEngine.UIElements"
                   && behaviour is IEventSystemHandler;
        }

        private static Interactable Create(GameObject go, List<MonoBehaviour> handlers)
        {
            var position = UiSimulationUtility.ResolveScreenPosition(go);
            var size = ScreenSize(go);
            var pointer = UiSimulationUtility.BuildPointerData(go, "left", position);
            return new Interactable
            {
                GameObjectPath = GameObjectLocator.ToPath(go),
                Type = handlers[0].GetType().Name,
                Label = LabelOf(go),
                Actions = handlers.SelectMany(ActionsOf).Distinct().ToList(),
                X = position.x,
                Y = position.y,
                Width = size.x,
                Height = size.y,
                Blocked = UiSimulationUtility.FindObstacle(go, pointer)
            };
        }

        private static IEnumerable<string> ActionsOf(MonoBehaviour handler)
        {
            if (handler is InputField || handler.GetType().Name == "TMP_InputField")
            {
                return new[] { "text" };
            }

            if (handler is EventTrigger trigger)
            {
                return trigger.triggers.Select(entry => ActionOf(entry.eventID)).Where(action => action != null);
            }

            var actions = new List<string>();
            if (handler is IPointerClickHandler || handler is IPointerDownHandler)
            {
                actions.Add("click");
            }

            if (handler is IDragHandler)
            {
                actions.Add("drag");
            }

            if (handler is IScrollHandler)
            {
                actions.Add("scroll");
            }

            return actions;
        }

        private static string ActionOf(EventTriggerType type)
        {
            switch (type)
            {
                case EventTriggerType.PointerClick:
                case EventTriggerType.PointerDown:
                    return "click";
                case EventTriggerType.Drag:
                    return "drag";
                case EventTriggerType.Scroll:
                    return "scroll";
                default:
                    return null;
            }
        }

        private static Vector2 ScreenSize(GameObject go)
        {
            if (go.transform is not RectTransform rectTransform)
            {
                return Vector2.zero;
            }

            var canvas = go.GetComponentInParent<Canvas>();
            var scale = canvas == null ? 1f : canvas.scaleFactor;
            return rectTransform.rect.size * scale;
        }

        // TextMeshPro を参照せずに、"text" を持つ子の部品から表示文字列を得る
        private static string LabelOf(GameObject go)
        {
            foreach (var component in go.GetComponentsInChildren<Graphic>())
            {
                var property = component.GetType().GetProperty("text", typeof(string));
                if (property?.GetValue(component) is string text && text.Length > 0)
                {
                    return text.Length > 60 ? text.Substring(0, 60) : text;
                }
            }

            return null;
        }
    }
}
#endif
