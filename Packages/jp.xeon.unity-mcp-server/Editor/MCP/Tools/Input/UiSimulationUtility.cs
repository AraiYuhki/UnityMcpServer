#if MCP_UGUI
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UnityMcp.Tools.InputSimulation
{
    /// <summary>
    /// simulate_ui_* ツールで共有するuGUI操作の補助処理。
    /// </summary>
    internal static class UiSimulationUtility
    {
        /// <summary>
        /// シーンルートからの階層パスでGameObjectを探す。見つからない場合は例外を投げる。
        /// </summary>
        public static GameObject RequireGameObject(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new InvalidOperationException("gameObjectPath is required.");
            }

            var target = GameObjectLocator.Find(path);
            if (target == null)
            {
                throw new InvalidOperationException($"GameObject not found: '{path}'");
            }

            return target;
        }

        /// <summary>
        /// 対象のスクリーン座標を推定する。RectTransformでなければゼロを返す。
        /// </summary>
        public static Vector2 ResolveScreenPosition(GameObject target)
        {
            var rectTransform = target.transform as RectTransform;
            if (rectTransform == null)
            {
                return Camera.main == null ? Vector2.zero : (Vector2)Camera.main.WorldToScreenPoint(target.transform.position);
            }

            // Screen Space - Camera と World Space の Canvas では、ワールド座標はスクリーン座標と一致しない
            var canvas = target.GetComponentInParent<Canvas>();
            var camera = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : canvas.rootCanvas.worldCamera;
            var center = rectTransform.TransformPoint(rectTransform.rect.center);
            return RectTransformUtility.WorldToScreenPoint(camera, center);
        }

        /// <summary>
        /// 実際のユーザーがこの要素を押せない理由を返す。押せるならnull。
        /// </summary>
        public static string FindObstacle(GameObject target, PointerEventData eventData)
        {
            if (!target.activeInHierarchy)
            {
                return "The target is inactive.";
            }

            var selectable = target.GetComponentInParent<Selectable>();
            if (selectable != null && !selectable.IsInteractable())
            {
                return "The target is not interactable.";
            }

            if (EventSystem.current == null)
            {
                return "There is no EventSystem in the scene.";
            }

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, hits);
            if (hits.Count == 0)
            {
                return "No raycast hit at its position (raycastTarget, GraphicRaycaster, or off screen).";
            }

            var top = hits[0].gameObject.transform;
            return top.IsChildOf(target.transform) ? null : $"It is covered by '{top.name}'.";
        }

        /// <summary>
        /// ポインタイベントデータを組み立てる
        /// </summary>
        public static PointerEventData BuildPointerData(GameObject target, string button, Vector2 position)
        {
            return new PointerEventData(EventSystem.current)
            {
                button = ParseButton(button),
                position = position,
                pressPosition = position,
                pointerPress = target,
                pointerCurrentRaycast = new RaycastResult { gameObject = target },
                pointerPressRaycast = new RaycastResult { gameObject = target }
            };
        }

        public static PointerEventData.InputButton ParseButton(string button)
        {
            switch (button)
            {
                case "left":
                    return PointerEventData.InputButton.Left;
                case "right":
                    return PointerEventData.InputButton.Right;
                case "middle":
                    return PointerEventData.InputButton.Middle;
                default:
                    throw new InvalidOperationException(
                        $"Invalid button: '{button}'. Use 'left', 'right', or 'middle'.");
            }
        }
    }
}
#endif
