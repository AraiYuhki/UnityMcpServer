#if MCP_UITOOLKIT
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityMcp.Tools.UiToolkit
{
    /// <summary>
    /// パネル座標（左上原点・スケール後）と、スクリーン座標（左下原点のピクセル）の相互変換。
    /// </summary>
    internal readonly struct UiToolkitScreenSpace
    {
        private const float Sample = 100f;

        private readonly Vector2 origin;
        private readonly Vector2 scale;
        private readonly float screenHeight;

        private UiToolkitScreenSpace(Vector2 origin, Vector2 scale, float screenHeight)
        {
            this.origin = origin;
            this.scale = scale;
            this.screenHeight = screenHeight;
        }

        public static UiToolkitScreenSpace Of(VisualElement root)
        {
            var panel = root.panel;
            var origin = RuntimePanelUtils.ScreenToPanel(panel, Vector2.zero);
            var scale = (RuntimePanelUtils.ScreenToPanel(panel, Vector2.one * Sample) - origin) / Sample;
            var screenHeight = panel.visualTree.worldBound.height / scale.y;
            return new UiToolkitScreenSpace(origin, scale, screenHeight);
        }

        public Vector2 ToScreen(Vector2 panelPosition)
        {
            var topLeft = (panelPosition - origin) / scale;
            return new Vector2(topLeft.x, screenHeight - topLeft.y);
        }

        public Vector2 ToPanel(Vector2 screenPosition)
        {
            var topLeft = new Vector2(screenPosition.x, screenHeight - screenPosition.y);
            return origin + topLeft * scale;
        }
    }
}
#endif
