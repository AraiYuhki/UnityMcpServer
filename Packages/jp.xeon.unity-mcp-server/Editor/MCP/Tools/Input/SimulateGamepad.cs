#if MCP_INPUT_SYSTEM
using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace UnityMcp.Tools.InputSimulation
{
    /// <summary>
    /// ゲームパッドの入力を注入するツール。指定しなかったボタンやスティックは離した状態になる。
    /// </summary>
    public class SimulateGamepad : IMcpTool
    {
        private const int MaxHoldMs = 30000;

        public string Name => "simulate_gamepad";

        public string Description => "Play Mode gamepad input via the Input System. Unspecified controls are released.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"buttons\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"e.g. 'South', 'Start', 'DpadUp', 'LeftShoulder'\"}," +
            "\"leftStick\":{\"type\":\"object\",\"properties\":{\"x\":{\"type\":\"number\"},\"y\":{\"type\":\"number\"}}}," +
            "\"rightStick\":{\"type\":\"object\",\"properties\":{\"x\":{\"type\":\"number\"},\"y\":{\"type\":\"number\"}}}," +
            "\"leftTrigger\":{\"type\":\"number\"},\"rightTrigger\":{\"type\":\"number\"}," +
            "\"action\":{\"type\":\"string\",\"enum\":[\"tap\",\"press\",\"release\",\"hold\"],\"description\":\"(default: tap)\"}," +
            "\"durationMs\":{\"type\":\"integer\",\"description\":\"For hold (max: 30000)\",\"default\":500}" +
            "},\"required\":[]}";

        public async Task<object> Execute(string args)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("simulate_gamepad requires Play Mode. Enter Play Mode first.");
            }

            var parameters = JsonConvert.DeserializeObject<SimulateGamepadArgs>(args ?? "{}") ?? new SimulateGamepadArgs();
            var state = BuildState(parameters);
            InputFocusOverride.Apply();
            var gamepad = Gamepad.current ?? InputSystem.AddDevice<Gamepad>();

            await Apply(gamepad, state, parameters);
            return new { ok = true, action = parameters.Action };
        }

        private static async Task Apply(Gamepad gamepad, GamepadState state, SimulateGamepadArgs parameters)
        {
            if (parameters.Action != "tap" && parameters.Action != "hold"
                && parameters.Action != "press" && parameters.Action != "release")
            {
                throw new InvalidOperationException($"Unknown action: '{parameters.Action}'.");
            }

            Queue(gamepad, parameters.Action == "release" ? default : state);
            await InputSimulationUtility.HoldAsync(ResolveDuration(parameters));
            if (parameters.Action is "tap" or "hold")
            {
                Queue(gamepad, default);
                await InputSimulationUtility.WaitForNextPlayerLoopFrameAsync();
            }
        }

        private static int ResolveDuration(SimulateGamepadArgs parameters)
        {
            return parameters.Action == "hold" ? Mathf.Clamp(parameters.DurationMs, 0, MaxHoldMs) : 0;
        }

        private static void Queue(Gamepad gamepad, GamepadState state)
        {
            InputSystem.QueueStateEvent(gamepad, state);
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private static GamepadState BuildState(SimulateGamepadArgs parameters)
        {
            var state = new GamepadState
            {
                leftStick = ToVector(parameters.LeftStick),
                rightStick = ToVector(parameters.RightStick),
                leftTrigger = parameters.LeftTrigger,
                rightTrigger = parameters.RightTrigger
            };

            return (parameters.Buttons ?? Array.Empty<string>())
                .Aggregate(state, (current, name) => current.WithButton(ParseButton(name)));
        }

        private static Vector2 ToVector(Point point)
        {
            return point == null ? Vector2.zero : new Vector2(point.X, point.Y);
        }

        private static GamepadButton ParseButton(string name)
        {
            if (Enum.TryParse<GamepadButton>(name, true, out var button))
            {
                return button;
            }

            throw new InvalidOperationException($"Invalid button name: '{name}'.");
        }
    }

    internal class Point
    {
        [JsonProperty("x")]
        public float X { get; set; }

        [JsonProperty("y")]
        public float Y { get; set; }
    }

    internal class SimulateGamepadArgs
    {
        [JsonProperty("buttons")]
        public string[] Buttons { get; set; }

        [JsonProperty("leftStick")]
        public Point LeftStick { get; set; }

        [JsonProperty("rightStick")]
        public Point RightStick { get; set; }

        [JsonProperty("leftTrigger")]
        public float LeftTrigger { get; set; }

        [JsonProperty("rightTrigger")]
        public float RightTrigger { get; set; }

        [JsonProperty("action")]
        public string Action { get; set; } = "tap";

        [JsonProperty("durationMs")]
        public int DurationMs { get; set; } = 500;
    }
}
#endif
