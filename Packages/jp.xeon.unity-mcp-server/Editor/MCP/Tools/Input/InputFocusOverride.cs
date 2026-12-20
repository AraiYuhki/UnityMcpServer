#if MCP_INPUT_SYSTEM
using UnityEditor;
using UnityEngine.InputSystem;

namespace UnityMcp.Tools.InputSimulation
{
    /// <summary>
    /// Editorが背面にあっても注入した入力がゲームへ届くよう、Play Modeの間だけInput Systemの設定を変える。
    /// 押しっぱなしは呼び出しをまたぐため、戻すのは Play Mode を抜けるとき。
    /// </summary>
    [InitializeOnLoad]
    internal static class InputFocusOverride
    {
        private const string Key = "UnityMcp.InputFocusOverride";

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
