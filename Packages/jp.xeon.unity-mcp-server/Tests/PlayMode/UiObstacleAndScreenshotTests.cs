#if MCP_UITOOLKIT && MCP_UGUI
using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.UIElements;
using UnityMcp.Tools.InputSimulation;
using UnityMcp.Tools.Scene;
using Image = UnityEngine.UI.Image;

namespace UnityMcp.PlayModeTests
{
    public class UiObstacleAndScreenshotTests
    {
        private const string ThemePath = "Packages/jp.xeon.unity-mcp-server/Tests/PlayMode/TestTheme.tss";

        private readonly ToolInvoker invoker = new();
        private GameObject root;
        private PanelSettings settings;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("McpUiTest");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(settings);
        }

        private UnityEngine.UI.Button BuildCanvas(RenderMode mode, Camera camera)
        {
            root.AddComponent<EventSystem>();
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(root.transform);
            canvas.renderMode = mode;
            canvas.worldCamera = camera;
            var button = new GameObject("Button", typeof(Image), typeof(UnityEngine.UI.Button));
            button.transform.SetParent(canvas.transform, false);
            return button.GetComponent<UnityEngine.UI.Button>();
        }

        private Camera BuildCamera()
        {
            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(root.transform);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.red;
            return camera;
        }

        private IEnumerator ClickButton()
        {
            yield return null;
            yield return invoker.Invoke(new SimulateUiClick(), new { gameObjectPath = "McpUiTest/Canvas/Button" });
        }

        [UnityTest]
        public IEnumerator ReachableButtonHasNoWarning()
        {
            BuildCanvas(RenderMode.ScreenSpaceOverlay, null);

            yield return ClickButton();

            Assert.IsNull(invoker.Result["warning"]);
        }

        [UnityTest]
        public IEnumerator ButtonOnCameraCanvasHasNoWarning()
        {
            BuildCanvas(RenderMode.ScreenSpaceCamera, BuildCamera());

            yield return ClickButton();

            Assert.IsNull(invoker.Result["warning"], (string)invoker.Result["warning"]);
        }

        [UnityTest]
        public IEnumerator DisabledAndCoveredButtonsAreReported()
        {
            var button = BuildCanvas(RenderMode.ScreenSpaceOverlay, null);
            button.interactable = false;
            yield return ClickButton();
            StringAssert.Contains("not interactable", (string)invoker.Result["warning"]);

            button.interactable = true;
            var cover = new GameObject("Cover", typeof(Image));
            cover.transform.SetParent(button.transform.parent, false);
            yield return ClickButton();
            StringAssert.Contains("Cover", (string)invoker.Result["warning"]);
        }

        [UnityTest]
        public IEnumerator ScreenshotContainsUiToolkit()
        {
            BuildCamera();
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            var document = new GameObject("Document").AddComponent<UIDocument>();
            document.transform.SetParent(root.transform);
            document.panelSettings = settings;
            var box = new VisualElement();
            box.style.backgroundColor = Color.green;
            box.style.height = Length.Percent(50);
            document.rootVisualElement.Add(box);
            yield return null;

            yield return invoker.Invoke(new TakeScreenshot(), new { view = "game", includeUi = true, width = 64, height = 64 });

            var image = new Texture2D(2, 2);
            image.LoadImage(Convert.FromBase64String((string)invoker.Result["content"][0]["data"]));
            var top = image.GetPixel(32, 56);
            var bottom = image.GetPixel(32, 8);
            UnityEngine.Object.Destroy(image);
            Assert.Greater(top.g, 0.5f, $"top={top}");
            Assert.Greater(bottom.r, 0.5f, $"bottom={bottom}");
            Assert.IsNull(settings.targetTexture);
        }
    }
}
#endif
