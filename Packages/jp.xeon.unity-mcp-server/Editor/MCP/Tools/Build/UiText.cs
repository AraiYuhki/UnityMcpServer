#if MCP_UGUI
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
#if MCP_TMP
using TMPro;
#endif

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// 文字を含むuGUI部品の作成と、表示文字列の設定。
    /// TextMeshPro は Essential Resources が無いと取り込み画面を開くため、そのときは従来の Text を使う。
    /// </summary>
    internal static class UiText
    {
#if MCP_TMP
        public static bool UsesTextMeshPro => Resources.Load<TMP_Settings>("TMP Settings") != null;

        public static GameObject Create(DefaultControls.Resources skin, Func<DefaultControls.Resources, GameObject> legacy)
        {
            return UsesTextMeshPro ? TMP_DefaultControls.CreateText(Convert(skin)) : legacy(skin);
        }

        public static GameObject CreateButton(DefaultControls.Resources skin)
        {
            return UsesTextMeshPro ? TMP_DefaultControls.CreateButton(Convert(skin)) : DefaultControls.CreateButton(skin);
        }

        public static GameObject CreateInputField(DefaultControls.Resources skin)
        {
            return UsesTextMeshPro ? TMP_DefaultControls.CreateInputField(Convert(skin)) : DefaultControls.CreateInputField(skin);
        }

        public static GameObject CreateDropdown(DefaultControls.Resources skin)
        {
            return UsesTextMeshPro ? TMP_DefaultControls.CreateDropdown(Convert(skin)) : DefaultControls.CreateDropdown(skin);
        }

        private static TMP_DefaultControls.Resources Convert(DefaultControls.Resources skin)
        {
            return new TMP_DefaultControls.Resources
            {
                standard = skin.standard,
                background = skin.background,
                inputField = skin.inputField,
                knob = skin.knob,
                checkmark = skin.checkmark,
                dropdown = skin.dropdown,
                mask = skin.mask
            };
        }
#else
        public static bool UsesTextMeshPro => false;

        public static GameObject Create(DefaultControls.Resources skin, Func<DefaultControls.Resources, GameObject> legacy)
        {
            return legacy(skin);
        }

        public static GameObject CreateButton(DefaultControls.Resources skin)
        {
            return DefaultControls.CreateButton(skin);
        }

        public static GameObject CreateInputField(DefaultControls.Resources skin)
        {
            return DefaultControls.CreateInputField(skin);
        }

        public static GameObject CreateDropdown(DefaultControls.Resources skin)
        {
            return DefaultControls.CreateDropdown(skin);
        }
#endif

        /// <summary>
        /// 表示文字列を設定する。入力欄ではプレースホルダー、それ以外は最初の文字部品。
        /// </summary>
        public static bool TrySetLabel(GameObject go, string text)
        {
            var placeholder = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Placeholder");
            var target = placeholder != null ? placeholder.gameObject : go;
            var graphic = target.GetComponentsInChildren<Graphic>(true).FirstOrDefault(IsText);
            if (graphic == null)
            {
                return false;
            }

            graphic.GetType().GetProperty("text", typeof(string))?.SetValue(graphic, text);
            return true;
        }

        private static bool IsText(Graphic graphic)
        {
            return graphic.GetType().GetProperty("text", typeof(string)) != null;
        }
    }
}
#endif
