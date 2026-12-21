#if MCP_INPUT_SYSTEM
using System.Reflection;
using UnityEditor;
using UnityEngine.InputSystem;

namespace UnityMcp.Tools.InputSimulation
{
    /// <summary>
    /// Editorが背面にあっても注入した入力がゲームへ届くよう、Play Modeの間だけInput Systemの設定を変える。
    /// 押しっぱなしは呼び出しをまたぐため、戻すのは Play Mode を抜けるとき。
    /// <para>
    /// 設定を変える前に背面へ回っていた場合、既定の設定によってキーボードなどはすでに無効にされている。
    /// IgnoreFocus は無効にされたデバイスを戻さないため、ここで有効に戻す。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class InputFocusOverride
    {
        private const string Key = "UnityMcp.InputFocusOverride";

        // InputDevice.enabled は Editor の更新中、背面で無効にされたデバイスにも true を返す。
        // ツールは Editor の更新から呼ばれるため、内部のフラグを直接見る
        private static readonly PropertyInfo DisabledWhileInBackground =
            typeof(InputDevice).GetProperty("disabledWhileInBackground", BindingFlags.Instance | BindingFlags.NonPublic);

        static InputFocusOverride()
        {
            EditorApplication.playModeStateChanged += Restore;
        }

        public static void Apply()
        {
            var settings = InputSystem.settings;
            if (string.IsNullOrEmpty(SessionState.GetString(Key, string.Empty)))
            {
                SessionState.SetString(Key,
                    $"{(int)settings.editorInputBehaviorInPlayMode},{(int)settings.backgroundBehavior}");
            }

            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            EnableDevicesDisabledInBackground();
        }

        /// <summary>
        /// 背面で無効にされたデバイスを有効に戻す。無効なデバイスへ送ったイベントは捨てられるため。
        /// 利用者が DisableDevice で止めたデバイスは残す。
        /// </summary>
        private static void EnableDevicesDisabledInBackground()
        {
            foreach (var device in InputSystem.devices)
            {
                if (IsDisabledInBackground(device))
                {
                    InputSystem.EnableDevice(device);
                }
            }
        }

        private static bool IsDisabledInBackground(InputDevice device)
        {
            if (DisabledWhileInBackground != null)
            {
                return (bool)DisabledWhileInBackground.GetValue(device);
            }

            // 内部のフラグが見つからない版では、背面で動けないのに無効なものを対象にする
            return !device.enabled && !device.canRunInBackground;
        }

        private static void Restore(PlayModeStateChange change)
        {
            var saved = SessionState.GetString(Key, string.Empty);
            if (change != PlayModeStateChange.ExitingPlayMode || string.IsNullOrEmpty(saved))
            {
                return;
            }

            var values = saved.Split(',');
            InputSystem.settings.editorInputBehaviorInPlayMode =
                (InputSettings.EditorInputBehaviorInPlayMode)int.Parse(values[0]);
            InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)int.Parse(values[1]);
            SessionState.EraseString(Key);
        }
    }
}
#endif
