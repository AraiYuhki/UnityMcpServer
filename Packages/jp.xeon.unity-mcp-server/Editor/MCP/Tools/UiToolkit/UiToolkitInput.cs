#if MCP_UITOOLKIT
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using UnityMcp.Tools.Editor;

namespace UnityMcp.Tools.UiToolkit
{
    /// <summary>
    /// UI Toolkitの要素へイベントを送る。座標はスクリーン座標（左下原点のピクセル）で受け取る。
    /// </summary>
    public static class UiToolkitInput
    {
        /// <summary>
        /// 実際のユーザーがこの要素を押せない理由を返す。押せるならnull。
        /// </summary>
        public static string FindObstacle(VisualElement element)
        {
            if (!element.enabledInHierarchy)
            {
                return "The element is disabled.";
            }

            var picked = element.panel.Pick(element.worldBound.center);
            if (picked != null && element.Contains(picked))
            {
                return null;
            }

            if (picked == null)
            {
                return "A pointer at its center would hit nothing.";
            }

            var name = string.IsNullOrEmpty(picked.name) ? picked.GetType().Name : picked.name;
            return $"It is covered by '{name}'.";
        }

        public static void PointerDown(VisualElement element, int button)
        {
            using var down = PointerDownEvent.GetPooled(
                MouseEvent(EventType.MouseDown, element.worldBound.center, button));
            Send(element, down);
        }

        public static void PointerUp(VisualElement element, int button)
        {
            using var up = PointerUpEvent.GetPooled(MouseEvent(EventType.MouseUp, element.worldBound.center, button));
            Send(element, up);
        }

        /// <summary>
        /// 要素を押し、指定位置まで動かして離す。fromがnullなら要素の中心から始める。
        /// </summary>
        public static async Task<(Vector2 From, Vector2 To)> Drag(
            VisualElement element, Vector2? from, Vector2 to, int steps, int button)
        {
            var space = UiToolkitScreenSpace.Of(element.panel.visualTree);
            var start = from ?? space.ToScreen(element.worldBound.center);
            var previous = space.ToPanel(start);
            // スライダーなどは内側の要素が反応するので、実際のポインタと同じくその位置の要素へ送る
            element = InnermostAt(element, previous);
            using (var down = PointerDownEvent.GetPooled(MouseEvent(EventType.MouseDown, previous, button)))
            {
                Send(element, down);
            }

            for (var i = 1; i <= steps; i++)
            {
                var current = space.ToPanel(Vector2.Lerp(start, to, (float)i / steps));
                Move(element, current, current - previous, button);
                previous = current;
                await PlayerLoopDriver.WaitForNextFrameAsync();
            }

            using var up = PointerUpEvent.GetPooled(MouseEvent(EventType.MouseUp, previous, button));
            Send(element, up);
            return (start, to);
        }

        private static VisualElement InnermostAt(VisualElement element, Vector2 panelPosition)
        {
            var picked = element.panel.Pick(panelPosition);
            return picked != null && element.Contains(picked) ? picked : element;
        }

        /// <summary>
        /// 文字列の入力欄へ値を設定する。submitならEnterを押した場合と同じイベントも送る。
        /// </summary>
        public static string SetText(VisualElement element, string text, bool submit)
        {
            if (element is not BaseField<string> field)
            {
                throw new InvalidOperationException($"{element.GetType().Name} is not a text field.");
            }

            field.value = text;
            if (submit)
            {
                using var keyDown = KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None);
                Send(field, keyDown);
                using var navigation = NavigationSubmitEvent.GetPooled();
                Send(field, navigation);
            }

            return field.value;
        }

        /// <summary>
        /// ホバー、ダブルクリック、ホイール操作のイベントを送る。deltaは上が正。
        /// </summary>
        public static void Gesture(VisualElement element, string action, Vector2 delta)
        {
            switch (action)
            {
                case "scroll":
                    Wheel(element, delta);
                    break;
                case "double_click":
                    Click(element, 1);
                    Click(element, 2);
                    break;
                default:
                    Hover(element, action == "hover");
                    break;
            }
        }

        private static void Click(VisualElement element, int count)
        {
            var source = MouseEvent(EventType.MouseDown, element.worldBound.center, 0);
            source.clickCount = count;
            using (var down = PointerDownEvent.GetPooled(source))
            {
                Send(element, down);
            }

            source.type = EventType.MouseUp;
            using var up = PointerUpEvent.GetPooled(source);
            Send(element, up);
        }

        private static void Wheel(VisualElement element, Vector2 delta)
        {
            // IMGUIのイベントは下が正
            var source = MouseEvent(EventType.ScrollWheel, element.worldBound.center, 0);
            source.delta = new Vector2(delta.x, -delta.y) * 3f;
            using var wheel = WheelEvent.GetPooled(source);
            Send(element, wheel);
        }

        private static void Hover(VisualElement element, bool entered)
        {
            var source = MouseEvent(EventType.MouseMove, element.worldBound.center, 0);
            if (entered)
            {
                using var enter = PointerEnterEvent.GetPooled(source);
                Send(element, enter);
                return;
            }

            using var leave = PointerLeaveEvent.GetPooled(source);
            Send(element, leave);
        }

        private static void Move(VisualElement element, Vector2 position, Vector2 delta, int button)
        {
            var source = MouseEvent(EventType.MouseDrag, position, button);
            source.delta = delta;
            using var move = PointerMoveEvent.GetPooled(source);
            Send(element, move);
        }

        private static Event MouseEvent(EventType type, Vector2 panelPosition, int button)
        {
            return new Event { type = type, mousePosition = panelPosition, button = button, clickCount = 1 };
        }

        private static void Send(VisualElement element, EventBase e)
        {
            e.target = element;
            element.SendEvent(e);
        }
    }
}
#endif
