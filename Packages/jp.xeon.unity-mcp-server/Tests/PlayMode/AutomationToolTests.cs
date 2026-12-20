#if MCP_UITOOLKIT && MCP_UGUI
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityMcp.Tools.Automation;
using UnityMcp.Tools.InputSimulation;

namespace UnityMcp.PlayModeTests
{
    public class AutomationToolTests
    {
        private const string Root = "McpAutomationTest";
        private const string OkPath = Root + "/Canvas/Ok";
        private const string SavePath = "Temp/McpTests/scenario.json";
        private const string Only = "^McpAutomationTest";

        private readonly ToolInvoker invoker = new();
        private GameObject root;
        private Text label;
        private int clicks;

        // シナリオはツール名で呼ぶ。batchmode ではサーバーが起動せず登録されないため、ここで登録する
        [OneTimeSetUp]
        public void RegisterTools()
        {
            McpToolRouter.Initialize();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            clicks = 0;
            root = new GameObject(Root, typeof(EventSystem));
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(root.transform);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            label = new GameObject("Label", typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(canvas.transform, false);
            label.raycastTarget = false;
            label.text = "0";
            AddButton(canvas, "Ok", new Vector2(0f, 100f), () => label.text = (++clicks).ToString());
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }

            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static Button AddButton(Canvas canvas, string name, Vector2 position, Action onClick)
        {
            var button = new GameObject(name, typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(canvas.transform, false);
            ((RectTransform)button.transform).anchoredPosition = position;
            button.onClick.AddListener(() => onClick());
            return button;
        }

        private void AddBrokenButton()
        {
            var canvas = root.GetComponentInChildren<Canvas>();
            AddButton(canvas, "Broken", new Vector2(0f, -100f), () => Debug.LogError("McpMonkey found the bug"));
        }

        private static object Click(string path)
        {
            return new { tool = "simulate_ui_click", args = new { gameObjectPath = path } };
        }

        private static object WaitForLabel(string text)
        {
            return new
            {
                tool = "wait_for",
                args = new
                {
                    gameObjectPath = Root + "/Canvas/Label", componentType = "Text", member = "text",
                    equals = text, timeoutMs = 200
                }
            };
        }

        private IEnumerator RunScenario(object args)
        {
            return invoker.Invoke(new RunScenario(), args);
        }

        private JToken Failure => invoker.Result["scenarios"][0]["failure"];

        [UnityTest]
        public IEnumerator ListsInteractablesWithReachability()
        {
            yield return invoker.Invoke(new GetInteractables(), new { include = Only });

            var item = invoker.Result["items"].Single();
            Assert.AreEqual(OkPath, (string)item["gameObjectPath"]);
            Assert.AreEqual("click", (string)item["actions"][0]);
            Assert.IsNull(item["blocked"]);
        }

        [UnityTest]
        public IEnumerator ScenarioPassesAndCanBeReplayedFromFile()
        {
            yield return RunScenario(new { steps = new[] { Click(OkPath), WaitForLabel("1") }, savePath = SavePath });
            Assert.IsTrue((bool)invoker.Result["passed"], invoker.Result.ToString());

            label.text = "0";
            clicks = 0;
            yield return RunScenario(new { path = SavePath });

            Assert.IsTrue((bool)invoker.Result["passed"], invoker.Result.ToString());
            Assert.AreEqual(1, clicks);
        }

        [UnityTest]
        public IEnumerator ScenarioStopsAtAnUnmetCondition()
        {
            yield return RunScenario(new { steps = new[] { WaitForLabel("5"), Click(OkPath) } });

            Assert.IsFalse((bool)invoker.Result["passed"]);
            Assert.AreEqual(1, (int)Failure["step"]);
            Assert.AreEqual(0, clicks);
        }

        [UnityTest]
        public IEnumerator ScenarioFailsOnConsoleError()
        {
            LogAssert.ignoreFailingMessages = true;
            AddBrokenButton();

            yield return RunScenario(new { steps = new[] { Click(Root + "/Canvas/Broken") } });

            Assert.IsFalse((bool)invoker.Result["passed"]);
            StringAssert.Contains("found the bug", (string)Failure["consoleErrors"][0]);
        }

        [UnityTest]
        public IEnumerator ScenarioRefusesStepsThatReloadTheDomain()
        {
            yield return RunScenario(new { steps = new[] { new { tool = "exit_play_mode" } } });

            StringAssert.Contains("cannot be a scenario step", (string)Failure["error"]);
        }

        [UnityTest]
        public IEnumerator MonkeyTestRunsTheRequestedSteps()
        {
            yield return invoker.Invoke(new RunMonkeyTest(), new { steps = 5, seed = 1, include = Only });

            Assert.IsTrue((bool)invoker.Result["passed"], invoker.Result.ToString());
            Assert.AreEqual("completed", (string)invoker.Result["stoppedReason"]);
            Assert.AreEqual(5, (int)invoker.Result["executedSteps"]);
        }

        [UnityTest]
        public IEnumerator MonkeyTestFindsAnErrorAndTheScenarioReproducesIt()
        {
            LogAssert.ignoreFailingMessages = true;
            AddBrokenButton();
            yield return null;

            yield return invoker.Invoke(new RunMonkeyTest(),
                new { steps = 50, seed = 3, include = Only, savePath = SavePath });

            Assert.AreEqual("error", (string)invoker.Result["stoppedReason"], invoker.Result.ToString());
            // テスト用のシーンを読み直すとテスト自体が失われるため、開始シーンの指定を外して再現する
            var scenario = ScenarioFiles.Load(SavePath)[0];
            scenario.Scene = null;
            ScenarioFiles.Save(scenario, SavePath, true);
            yield return RunScenario(new { path = SavePath });

            Assert.IsFalse((bool)invoker.Result["passed"]);
            StringAssert.Contains("found the bug", (string)Failure["consoleErrors"][0]);
        }

        [UnityTest]
        public IEnumerator GestureDoubleClicks()
        {
            yield return invoker.Invoke(new SimulateUiGesture(), new { gameObjectPath = OkPath, action = "double_click" });

            Assert.AreEqual(2, clicks);
        }
    }
}
#endif
