#if MCP_UGUI
using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityMcp.Tools.Editor;
#if MCP_UITOOLKIT
using UnityMcp.Tools.UiToolkit;
#endif

namespace UnityMcp.Tools.InputSimulation
{
    /// <summary>
    /// クリックとドラッグ以外のポインタ操作（ホバー、ダブルクリック、ホイール）。
    /// </summary>
    public class SimulateUiGesture : IMcpTool
    {
        public string Name => "simulate_ui_gesture";

        public string Description => "Play Mode: hover, unhover, double click or wheel-scroll a uGUI or UI Toolkit element.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path or '#<instanceId>'.\"}," +
            "\"element\":{\"type\":\"string\",\"description\":\"UI Toolkit element (name or index path)\"}," +
            "\"action\":{\"type\":\"string\",\"enum\":[\"hover\",\"unhover\",\"double_click\",\"scroll\"]}," +
            "\"delta\":{\"type\":\"object\",\"properties\":{\"x\":{\"type\":\"number\"},\"y\":{\"type\":\"number\"}},\"description\":\"Scroll: wheel notches, positive y is up\"}" +
            "},\"required\":[\"gameObjectPath\",\"action\"]}";

        public async Task<object> Execute(string args)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("simulate_ui_gesture requires Play Mode. Enter Play Mode first.");
            }

            var parameters = JsonConvert.DeserializeObject<SimulateUiGestureArgs>(args ?? "{}") ?? new SimulateUiGestureArgs();
            var target = UiSimulationUtility.RequireGameObject(parameters.GameObjectPath);
            RequireKnownAction(parameters.Action);
            Perform(target, parameters);
            await PlayerLoopDriver.WaitForNextFrameAsync();
            return new { ok = true, action = parameters.Action };
        }

        private static void RequireKnownAction(string action)
        {
            if (action is not ("hover" or "unhover" or "double_click" or "scroll"))
            {
                throw new InvalidOperationException($"Unknown action: '{action}'.");
            }
        }

        private static void Perform(GameObject target, SimulateUiGestureArgs parameters)
        {
            var delta = parameters.Delta == null
                ? Vector2.zero
                : new Vector2(parameters.Delta.Value<float>("x"), parameters.Delta.Value<float>("y"));
#if MCP_UITOOLKIT
            if (!string.IsNullOrEmpty(parameters.Element))
            {
                UiToolkitInput.Gesture(UiToolkitElements.Require(target, parameters.Element), parameters.Action, delta);
                return;
            }
#endif
            var data = UiSimulationUtility.BuildPointerData(target, "left", UiSimulationUtility.ResolveScreenPosition(target));
            data.scrollDelta = delta;
            PerformOnGameObject(target, data, parameters.Action);
        }

        private static void PerformOnGameObject(GameObject target, PointerEventData data, string action)
        {
            switch (action)
            {
                case "hover":
                    ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerEnterHandler);
                    break;
                case "unhover":
                    ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerExitHandler);
                    break;
                case "scroll":
                    ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.scrollHandler);
                    break;
                default:
                    DoubleClick(target, data);
                    break;
            }
        }

        private static void DoubleClick(GameObject target, PointerEventData data)
        {
            for (var count = 1; count <= 2; count++)
            {
                data.clickCount = count;
                ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
            }
        }
    }

    internal class SimulateUiGestureArgs
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; set; }

        [JsonProperty("element")]
        public string Element { get; set; }

        [JsonProperty("action")]
        public string Action { get; set; }

        [JsonProperty("delta")]
        public Newtonsoft.Json.Linq.JObject Delta { get; set; }
    }
}
#endif
