#if MCP_INPUT_SYSTEM
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityMcp.Tools.InputSimulation;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace UnityMcp.PlayModeTests
{
    public class InputDeviceToolTests
    {
        private readonly ToolInvoker invoker = new();
        private Probe probe;

        [SetUp]
        public void SetUp()
        {
            probe = new GameObject("McpInputTest").AddComponent<Probe>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(probe.gameObject);
        }

        [UnityTest]
        public IEnumerator GamepadTapReachesTheGame()
        {
            yield return invoker.Invoke(new SimulateGamepad(), new { buttons = new[] { "South" } });
            yield return null;

            Assert.AreEqual(1, probe.SouthPresses);
        }

        [UnityTest]
        public IEnumerator GamepadHoldMovesTheStick()
        {
            yield return invoker.Invoke(new SimulateGamepad(),
                new { leftStick = new { x = 1f, y = 0f }, action = "hold", durationMs = 100 });

            Assert.Greater(probe.MaxStickX, 0.9f);
        }

        [UnityTest]
        public IEnumerator KeyboardTapReachesTheGame()
        {
            yield return invoker.Invoke(new SimulateKeyboard(), new { keys = new[] { "Space" } });
            yield return null;

            Assert.AreEqual(1, probe.SpacePresses);
        }

        [UnityTest]
        public IEnumerator TouchSwipeReachesTheGame()
        {
            yield return invoker.Invoke(new SimulateTouch(),
                new { action = "swipe", position = new { x = 10, y = 10 }, to = new { x = 110, y = 10 }, steps = 5 });
            yield return null;

            Assert.AreEqual(1, probe.Touches);
            Assert.AreEqual(110f, probe.LastTouch.x, 1f);
        }

        private class Probe : MonoBehaviour
        {
            public int SouthPresses { get; private set; }

            public int SpacePresses { get; private set; }

            public float MaxStickX { get; private set; }

            public int Touches { get; private set; }

            public Vector2 LastTouch { get; private set; }

            private void Update()
            {
                if (Gamepad.current != null)
                {
                    SouthPresses += Gamepad.current.buttonSouth.wasPressedThisFrame ? 1 : 0;
                    MaxStickX = Mathf.Max(MaxStickX, Gamepad.current.leftStick.ReadValue().x);
                }

                if (Keyboard.current != null)
                {
                    SpacePresses += Keyboard.current.spaceKey.wasPressedThisFrame ? 1 : 0;
                }

                ReadTouch();
            }

            private void ReadTouch()
            {
                if (Touchscreen.current == null)
                {
                    return;
                }

                var touch = Touchscreen.current.primaryTouch;
                var phase = touch.phase.ReadValue();
                if (phase != TouchPhase.None)
                {
                    LastTouch = touch.position.ReadValue();
                }

                Touches += touch.press.wasReleasedThisFrame ? 1 : 0;
            }
        }
    }
}
#endif
