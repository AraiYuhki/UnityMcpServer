#if MCP_UITOOLKIT && MCP_UGUI
using System;
using System.Collections;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityMcp.Tools.Automation;
using UnityMcp.Tools.InputSimulation;
using UnityMcp.Tools.Scene;

namespace UnityMcp.PlayModeTests
{
    public class UiToolkitToolTests
    {
        private const string Name = "McpUiToolkitTest";
        private const string ThemePath = "Packages/jp.xeon.unity-mcp-server/Tests/PlayMode/TestTheme.tss";

        // 表示倍率は画面のDPIで変わるため固定する。1倍以外にして座標変換も確かめる
        private const float Scale = 1.5f;

        private readonly ToolInvoker invoker = new();
        private GameObject host;
        private PanelSettings settings;
        private Button button;
        private TextField field;
        private Slider slider;
        private int clicks;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            clicks = 0;
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = Scale;
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            host = new GameObject(Name);
            host.SetActive(false);
            host.AddComponent<UIDocument>().panelSettings = settings;
            host.SetActive(true);
            Build(host.GetComponent<UIDocument>().rootVisualElement);
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(settings);
        }

        private void Build(VisualElement root)
        {
            button = new Button(() => clicks++) { name = "Go", text = "Go" };
            field = new TextField { name = "Input" };
            slider = new Slider(0, 100) { name = "Volume" };
            var hidden = new Label("hidden") { name = "Hidden" };
            hidden.style.display = DisplayStyle.None;
            foreach (var element in new VisualElement[] { button, field, slider, hidden })
            {
                element.style.width = 300;
                element.style.height = 40;
                root.Add(element);
            }
        }

        private IEnumerator Click(string element, string action = "click")
        {
            return invoker.Invoke(new SimulateUiClick(), new { gameObjectPath = Name, element, action });
        }

        private IEnumerator List()
        {
            return invoker.Invoke(new GetCanvasInfo(), new { gameObjectPath = Name });
        }

        private JToken Listed(string element)
        {
            return invoker.Result["elements"].FirstOrDefault(e => (string)e["element"] == element);
        }

        [UnityTest]
        public IEnumerator ListContainsVisibleElementsWithScreenPositions()
        {
            yield return List();

            Assert.AreEqual("Go", (string)Listed("Go")["text"]);
            Assert.AreEqual(150f * Scale, (float)Listed("Go")["x"], 10f);
            Assert.Greater((float)Listed("Go")["y"], (float)Listed("Volume")["y"], "左下原点なので上の要素ほどyが大きい");
            Assert.IsNull(Listed("Hidden"));
        }

        [UnityTest]
        public IEnumerator ClickInvokesButtonOnce()
        {
            yield return Click("Go");
            yield return null;

            Assert.AreEqual(1, clicks);
        }

        [UnityTest]
        public IEnumerator PressAndReleaseClickOnRelease()
        {
            yield return Click("Go", "press");
            Assert.AreEqual(0, clicks);

            yield return Click("Go", "release");
            Assert.AreEqual(1, clicks);
        }

        [UnityTest]
        public IEnumerator ElementCanBeSelectedByIndexPath()
        {
            yield return Click("0");
            yield return null;

            Assert.AreEqual(1, clicks);
        }

        [UnityTest]
        public IEnumerator DuplicatedNamesAreListedByIndexPath()
        {
            host.GetComponent<UIDocument>().rootVisualElement.Add(new Label("copy") { name = "Go" });
            yield return null;
            yield return List();

            Assert.AreEqual("copy", (string)Listed("4")["text"]);
        }

        [UnityTest]
        public IEnumerator TextInputSetsValueAndSubmits()
        {
            var submitted = false;
            field.RegisterCallback<KeyDownEvent>(e => submitted |= e.keyCode == KeyCode.Return, TrickleDown.TrickleDown);

            yield return invoker.Invoke(new SimulateUiTextInput(),
                new { gameObjectPath = Name, element = "Input", text = "hello", submit = true });
            yield return null;

            Assert.AreEqual("hello", field.value);
            Assert.IsTrue(submitted);
        }

        [UnityTest]
        public IEnumerator DragMovesSlider()
        {
            yield return List();
            var dragger = Listed("unity-dragger");
            var x = (float)dragger["x"];
            var y = (float)dragger["y"];

            yield return invoker.Invoke(new SimulateUiDrag(), new
            {
                gameObjectPath = Name,
                element = "Volume",
                from = new { x, y },
                to = new { x = x + 150f * Scale, y },
                steps = 5
            });

            Assert.AreEqual(50f, slider.value, 10f);
        }

        [UnityTest]
        public IEnumerator InteractablesListStandardControls()
        {
            button.SetEnabled(false);
            yield return null;
            yield return invoker.Invoke(new GetInteractables(), new { include = Name });

            var items = invoker.Result["items"].ToDictionary(item => (string)item["element"]);
            Assert.AreEqual("click", (string)items["Go"]["actions"][0]);
            Assert.AreEqual("text", (string)items["Input"]["actions"][0]);
            Assert.AreEqual("drag", (string)items["Volume"]["actions"][0]);
            StringAssert.Contains("disabled", (string)items["Go"]["blocked"]);
            Assert.IsFalse(items.ContainsKey("Hidden"));
        }

        [UnityTest]
        public IEnumerator GestureScrollsAndDoubleClicks()
        {
            var wheel = 0f;
            field.RegisterCallback<WheelEvent>(e => wheel = e.delta.y);

            yield return invoker.Invoke(new SimulateUiGesture(),
                new { gameObjectPath = Name, element = "Input", action = "scroll", delta = new { x = 0, y = 1 } });
            yield return invoker.Invoke(new SimulateUiGesture(),
                new { gameObjectPath = Name, element = "Go", action = "double_click" });

            Assert.Less(wheel, 0f, "ホイールを上へ回すと、UI Toolkit の delta は負");
            Assert.AreEqual(2, clicks);
        }

        [UnityTest]
        public IEnumerator UnknownElementFails()
        {
            var task = new SimulateUiClick().Execute(
                JObject.FromObject(new { gameObjectPath = Name, element = "Nope" }).ToString());
            while (!task.IsCompleted)
            {
                yield return null;
            }

            Assert.IsInstanceOf<InvalidOperationException>(task.Exception?.InnerException);
        }
    }
}
#endif
