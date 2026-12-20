#if MCP_INPUT_SYSTEM
using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace UnityMcp.Tools.InputSimulation
{
    /// <summary>
    /// タッチ操作（タップ、スワイプ、2本指のピンチ）を注入するツール。
    /// </summary>
    public class SimulateTouch : IMcpTool
    {
        private const int DefaultSteps = 10;
        private const int MaxSteps = 120;

        public string Name => "simulate_touch";

        public string Description => "Play Mode touch input via the Input System: tap, swipe or two-finger pinch.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"action\":{\"type\":\"string\",\"enum\":[\"tap\",\"swipe\",\"pinch\"],\"description\":\"(default: tap)\"}," +
            "\"position\":{\"type\":\"object\",\"properties\":{\"x\":{\"type\":\"number\"},\"y\":{\"type\":\"number\"}},\"description\":\"Pixels from bottom-left; pinch center\"}," +
            "\"to\":{\"type\":\"object\",\"properties\":{\"x\":{\"type\":\"number\"},\"y\":{\"type\":\"number\"}},\"description\":\"Swipe end\"}," +
            "\"startDistance\":{\"type\":\"number\",\"description\":\"Pinch: finger distance in pixels\"}," +
            "\"endDistance\":{\"type\":\"number\"}," +
            "\"steps\":{\"type\":\"integer\",\"description\":\"Frames to move (max: 120)\",\"default\":10}" +
            "},\"required\":[\"position\"]}";

        public async Task<object> Execute(string args)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("simulate_touch requires Play Mode. Enter Play Mode first.");
            }

            var parameters = JsonConvert.DeserializeObject<SimulateTouchArgs>(args ?? "{}") ?? new SimulateTouchArgs();
            if (parameters.Position == null)
            {
                throw new InvalidOperationException("position is required.");
            }

            var fingers = BuildPaths(parameters);
            InputFocusOverride.Apply();
            var screen = Touchscreen.current ?? InputSystem.AddDevice<Touchscreen>();
            var steps = fingers[0].From == fingers[0].To ? 0 : ResolveSteps(parameters.Steps);

            await Move(screen, fingers, steps);
            return new { ok = true, action = parameters.Action };
        }

        private static (Vector2 From, Vector2 To)[] BuildPaths(SimulateTouchArgs parameters)
        {
            var start = new Vector2(parameters.Position.X, parameters.Position.Y);
            switch (parameters.Action)
            {
                case "tap":
                    return new[] { (start, start) };
                case "swipe":
                    return new[] { (start, RequireEnd(parameters)) };
                case "pinch":
                    return PinchPaths(start, parameters);
                default:
                    throw new InvalidOperationException($"Unknown action: '{parameters.Action}'.");
            }
        }

        private static Vector2 RequireEnd(SimulateTouchArgs parameters)
        {
            if (parameters.To == null)
            {
                throw new InvalidOperationException("'to' is required for swipe.");
            }

            return new Vector2(parameters.To.X, parameters.To.Y);
        }

        private static (Vector2, Vector2)[] PinchPaths(Vector2 center, SimulateTouchArgs parameters)
        {
            var from = Vector2.right * (parameters.StartDistance / 2f);
            var to = Vector2.right * (parameters.EndDistance / 2f);
            return new[] { (center - from, center - to), (center + from, center + to) };
        }

        private static async Task Move(Touchscreen screen, (Vector2 From, Vector2 To)[] fingers, int steps)
        {
            var positions = Send(screen, fingers, 0f, TouchPhase.Began, null);
            await InputSimulationUtility.WaitForNextPlayerLoopFrameAsync();
            for (var i = 1; i <= steps; i++)
            {
                positions = Send(screen, fingers, (float)i / steps, TouchPhase.Moved, positions);
                await InputSimulationUtility.WaitForNextPlayerLoopFrameAsync();
            }

            Send(screen, fingers, 1f, TouchPhase.Ended, positions);
            await InputSimulationUtility.WaitForNextPlayerLoopFrameAsync();
        }

        private static Vector2[] Send(
            Touchscreen screen, (Vector2 From, Vector2 To)[] fingers, float progress, TouchPhase phase, Vector2[] previous)
        {
            var positions = new Vector2[fingers.Length];
            for (var i = 0; i < fingers.Length; i++)
            {
                positions[i] = Vector2.Lerp(fingers[i].From, fingers[i].To, progress);
                InputSystem.QueueStateEvent(screen, new TouchState
                {
                    touchId = i + 1,
                    phase = phase,
                    position = positions[i],
                    delta = previous == null ? Vector2.zero : positions[i] - previous[i]
                });
            }

            EditorApplication.QueuePlayerLoopUpdate();
            return positions;
        }

        private static int ResolveSteps(int requested)
        {
            return requested <= 0 ? DefaultSteps : Math.Min(requested, MaxSteps);
        }
    }

    internal class SimulateTouchArgs
    {
        [JsonProperty("action")]
        public string Action { get; set; } = "tap";

        [JsonProperty("position")]
        public Point Position { get; set; }

        [JsonProperty("to")]
        public Point To { get; set; }

        [JsonProperty("startDistance")]
        public float StartDistance { get; set; } = 200f;

        [JsonProperty("endDistance")]
        public float EndDistance { get; set; } = 400f;

        [JsonProperty("steps")]
        public int Steps { get; set; }
    }
}
#endif
