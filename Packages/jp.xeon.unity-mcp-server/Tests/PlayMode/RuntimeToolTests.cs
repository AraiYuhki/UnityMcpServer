using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityMcp.Tools.Editor;
using UnityMcp.Tools.Runtime;

namespace UnityMcp.PlayModeTests
{
    public class RuntimeToolTests
    {
        private const string Name = "McpRuntimeTest";

        private readonly ToolInvoker invoker = new();
        private Probe probe;

        [SetUp]
        public void SetUp()
        {
            probe = new GameObject(Name).AddComponent<Probe>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.Destroy(probe.gameObject);
        }

        private IEnumerator Read(string member, string componentType = nameof(Probe))
        {
            return invoker.Invoke(new GetRuntimeValue(), new { gameObjectPath = Name, componentType, member });
        }

        private IEnumerator Wait(object args)
        {
            return invoker.Invoke(new WaitFor(), args);
        }

        [UnityTest]
        public IEnumerator ReadsPrivateNestedAndIndexedMembers()
        {
            yield return Read("frames");
            Assert.AreEqual(JTokenType.Integer, invoker.Result["value"].Type);

            yield return Read("Position.y");
            Assert.AreEqual(2f, (float)invoker.Result["value"]);

            yield return Read("items[1]");
            Assert.AreEqual("b", (string)invoker.Result["value"]);

            yield return Read("activeInHierarchy", null);
            Assert.IsTrue((bool)invoker.Result["value"]);
        }

        [Test]
        public void ReadingMaterialIsRefused()
        {
            var renderer = probe.gameObject.AddComponent<MeshRenderer>();

            Assert.Throws<InvalidOperationException>(() => RuntimeMemberReader.Read(renderer, "material"));
        }

        [UnityTest]
        public IEnumerator WaitsUntilTheValueReachesTheThreshold()
        {
            var target = Time.frameCount + 5;
            yield return Wait(new
            {
                gameObjectPath = Name,
                componentType = nameof(Probe),
                member = "frames",
                greaterThan = 4
            });

            Assert.IsTrue((bool)invoker.Result["met"]);
            Assert.GreaterOrEqual(Time.frameCount, target - 1);
        }

        [UnityTest]
        public IEnumerator ReportsTheActualValueOnTimeout()
        {
            yield return Wait(new
            {
                gameObjectPath = Name,
                componentType = nameof(Probe),
                member = "Position",
                equals = new { x = 9 },
                timeoutMs = 100
            });

            Assert.IsFalse((bool)invoker.Result["met"]);
            Assert.AreEqual(1f, (float)invoker.Result["actual"]["x"]);
        }

        [UnityTest]
        public IEnumerator WaitsForAnObjectToDisappear()
        {
            UnityEngine.Object.Destroy(probe.gameObject, 0.1f);

            yield return Wait(new { gameObjectPath = Name, gone = true });

            Assert.IsTrue((bool)invoker.Result["met"]);
            probe = new GameObject(Name).AddComponent<Probe>();
        }

        [UnityTest]
        public IEnumerator WaitsForALogMessage()
        {
            // ログの収集は batchmode では行わない
            Assume.That(!Application.isBatchMode);
            probe.LogAfterFrames = 3;

            yield return Wait(new { logContains = "McpRuntimeTest logged" });

            Assert.IsTrue((bool)invoker.Result["met"]);
        }

        [UnityTest]
        public IEnumerator TimeScaleIsApplied()
        {
            var original = Time.timeScale;

            yield return invoker.Invoke(new SetTimeControl(), new { timeScale = 3 });

            Assert.AreEqual(3f, Time.timeScale);
            Time.timeScale = original;
        }

        private class Probe : MonoBehaviour
        {
            private readonly string[] items = { "a", "b" };
            private int frames;

            public int LogAfterFrames { get; set; } = -1;

            public Vector3 Position => new(1f, 2f, 3f);

            private void Update()
            {
                frames++;
                if (frames == LogAfterFrames)
                {
                    Debug.Log($"{Name} logged ({items.Length})");
                }
            }
        }
    }
}
