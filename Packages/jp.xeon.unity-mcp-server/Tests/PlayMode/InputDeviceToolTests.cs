#if MCP_INPUT_SYSTEM
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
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

        // Editor が背面のまま Play Mode に入ると、既定の設定でキーボードが無効にされる
        [UnityTest]
        public IEnumerator KeyboardReachesTheGameAfterBeingDisabledInTheBackground()
        {
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            DisableWhileInBackground(keyboard);

            // MCP のツールは Editor の更新から呼ばれ、そこでは InputDevice.enabled が true を返す
            System.Threading.Tasks.Task<object> task = null;
            void Invoke()
            {
                EditorApplication.update -= Invoke;
                task = new SimulateKeyboard().Execute("{\"keys\":[\"Space\"]}");
            }

            EditorApplication.update += Invoke;
            yield return new WaitUntil(() => task != null && task.IsCompleted);
            yield return null;

            task.GetAwaiter().GetResult();
            Assert.AreEqual(1, probe.SpacePresses);
        }

        // 利用者が止めたデバイスは、入力を送っても止めたまま
        [UnityTest]
        public IEnumerator KeyboardDisabledByTheUserStaysDisabled()
        {
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            InputSystem.DisableDevice(keyboard);
            try
            {
                yield return invoker.Invoke(new SimulateKeyboard(), new { keys = new[] { "Space" } });

                Assert.IsFalse(keyboard.enabled);
            }
            finally
            {
                InputSystem.EnableDevice(keyboard);
            }
        }

        // 一時停止中も入力は届き、一時停止は保たれる。
        // テストのコルーチンは一時停止中に進まないため、ツールの呼び出しと再開は Editor の更新から行う
        [UnityTest]
        public IEnumerator KeyboardTapWhilePausedReachesTheGame()
        {
            var stayedPaused = false;
            var resumed = false;
            System.Threading.Tasks.Task<object> task = null;

            void Drive()
            {
                if (task == null)
                {
                    task = EditorApplication.isPaused ? new SimulateKeyboard().Execute("{\"keys\":[\"Space\"]}") : null;
                    return;
                }

                if (!task.IsCompleted)
                {
                    return;
                }

                EditorApplication.update -= Drive;
                stayedPaused = EditorApplication.isPaused;
                EditorApplication.isPaused = false;
                resumed = true;
            }

            EditorApplication.isPaused = true;
            EditorApplication.update += Drive;
            yield return new WaitUntil(() => resumed);

            task.GetAwaiter().GetResult();
            Assert.IsTrue(stayedPaused);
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

        // Input System がフォーカスを失ったときと同じ方法で無効にする。公開の API には無いため内部を呼ぶ
        private static void DisableWhileInBackground(InputDevice device)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            var manager = typeof(InputSystem).GetField("s_Manager", Flags).GetValue(null);
            var method = manager.GetType().GetMethod("EnableOrDisableDevice", Flags);
            var scope = System.Enum.Parse(method.GetParameters()[2].ParameterType, "TemporaryWhilePlayerIsInBackground");
            method.Invoke(manager, new[] { device, false, scope });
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
