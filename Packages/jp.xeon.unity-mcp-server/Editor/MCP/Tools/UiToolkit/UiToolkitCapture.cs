#if MCP_UITOOLKIT
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using UnityMcp.Tools.Editor;

namespace UnityMcp.Tools.UiToolkit
{
    /// <summary>
    /// 画面に表示するUI Toolkitのパネルを、撮影用のRenderTextureへ重ねて描かせる。
    /// パネルはカメラに写らないため、描画先を一時的に差し替えてフレームを進める。
    /// </summary>
    internal static class UiToolkitCapture
    {
        // 差し替えの次のフレームで配置が更新され、その次で描かれる
        private const int FramesToRender = 3;

        public static async Task DrawAsync(RenderTexture target)
        {
            var panels = FindScreenPanels();
            if (panels.Count == 0)
            {
                return;
            }

            var clearColors = panels.Select(panel => panel.clearColor).ToArray();
            try
            {
                foreach (var panel in panels)
                {
                    panel.clearColor = false;
                    panel.targetTexture = target;
                }

                for (var i = 0; i < FramesToRender; i++)
                {
                    await PlayerLoopDriver.WaitForNextFrameAsync();
                }
            }
            finally
            {
                for (var i = 0; i < panels.Count; i++)
                {
                    panels[i].targetTexture = null;
                    panels[i].clearColor = clearColors[i];
                }
            }
        }

        private static List<PanelSettings> FindScreenPanels()
        {
#if UNITY_6000_6_OR_NEWER
            var documents = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude);
#else
            var documents = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
            return documents
                .Select(document => document.panelSettings)
                .Where(panel => panel != null && panel.targetTexture == null)
                .Distinct()
                .ToList();
        }
    }
}
#endif
