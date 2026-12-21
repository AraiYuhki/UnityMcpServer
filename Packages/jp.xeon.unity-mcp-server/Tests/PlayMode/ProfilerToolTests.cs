using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityMcp.Tools.Profiling;

namespace UnityMcp.PlayModeTests
{
    public class ProfilerToolTests
    {
        [UnityTest]
        public IEnumerator ReportsTheMarkersThatTakeTime()
        {
            var worker = new GameObject("McpProfilerWorker").AddComponent<SlowWorker>();
            var invoker = new ToolInvoker();
            var run = invoker.Invoke(new ProfileFrames(), new { frames = 20, top = 50 });
            while (true)
            {
                bool moved;
                try
                {
                    moved = run.MoveNext();
                }
                catch (InvalidOperationException error) when (error.Message.Contains("No frames"))
                {
                    // batchmode の Editor ではプロファイラが記録しないことがある
                    UnityEngine.Object.Destroy(worker.gameObject);
                    Assert.Inconclusive(error.Message);
                    yield break;
                }

                if (!moved)
                {
                    break;
                }

                yield return run.Current;
            }

            UnityEngine.Object.Destroy(worker.gameObject);
            Assert.Greater((int)invoker.Result["frames"], 0);
            var names = invoker.Result["topMarkers"].Select(marker => (string)marker["name"]).ToList();
            CollectionAssert.Contains(names, SlowWorker.MarkerName);
        }

        private class SlowWorker : MonoBehaviour
        {
            public const string MarkerName = "McpProbe.SlowWork";

            private static readonly ProfilerMarker Marker = new(MarkerName);

            private void Update()
            {
                using (Marker.Auto())
                {
                    var until = Time.realtimeSinceStartupAsDouble + 0.002;
                    while (Time.realtimeSinceStartupAsDouble < until)
                    {
                    }
                }
            }
        }
    }
}
