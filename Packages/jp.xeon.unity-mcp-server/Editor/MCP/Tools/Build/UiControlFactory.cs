#if MCP_UGUI
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// Editor の GameObject > UI メニューと同じ構成で uGUI の部品を作る。
    /// TextMeshPro の設定が取り込まれていれば、文字は TextMeshPro にする。
    /// </summary>
    internal static class UiControlFactory
    {
        private const string SkinFolder = "UI/Skin/";

        public static void Register(Dictionary<string, Func<ObjectSpec, GameObject>> factories)
        {
            factories["Canvas"] = _ => CreateCanvas();
            factories["EventSystem"] = _ => CreateEventSystem();
            factories["Panel"] = _ => DefaultControls.CreatePanel(Skin());
            factories["Image"] = _ => DefaultControls.CreateImage(Skin());
            factories["RawImage"] = _ => DefaultControls.CreateRawImage(Skin());
            factories["Text"] = _ => UiText.Create(Skin(), DefaultControls.CreateText);
            factories["Button"] = _ => UiText.CreateButton(Skin());
            factories["Toggle"] = _ => DefaultControls.CreateToggle(Skin());
            factories["Slider"] = _ => DefaultControls.CreateSlider(Skin());
            factories["Scrollbar"] = _ => DefaultControls.CreateScrollbar(Skin());
            factories["InputField"] = _ => UiText.CreateInputField(Skin());
            factories["Dropdown"] = _ => UiText.CreateDropdown(Skin());
            factories["ScrollView"] = _ => DefaultControls.CreateScrollView(Skin());
        }

        public static GameObject CreateEventSystem()
        {
#if MCP_INPUT_SYSTEM
            var module = typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule);
#else
            var module = typeof(StandaloneInputModule);
#endif
            return new GameObject("EventSystem", typeof(EventSystem), module);
        }

        private static GameObject CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static DefaultControls.Resources Skin()
        {
            return new DefaultControls.Resources
            {
                standard = Load("UISprite.psd"),
                background = Load("Background.psd"),
                inputField = Load("InputFieldBackground.psd"),
                knob = Load("Knob.psd"),
                checkmark = Load("Checkmark.psd"),
                dropdown = Load("DropdownArrow.psd"),
                mask = Load("UIMask.psd")
            };
        }

        private static Sprite Load(string file)
        {
            return AssetDatabase.GetBuiltinExtraResource<Sprite>(SkinFolder + file);
        }
    }
}
#endif
