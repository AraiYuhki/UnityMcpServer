using System.Collections.Generic;
using System.Linq;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace UnityMcp.Tools.Profiling
{
    /// <summary>
    /// 記録済みフレームのメインスレッドの階層から、名前ごとの自己時間と GC 割り当てを合計する。
    /// </summary>
    internal sealed class FrameSampler
    {
        private readonly Dictionary<string, MarkerTotal> totals = new();
        private readonly List<float> frameTimes = new();

        public IReadOnlyList<float> FrameTimes => frameTimes;

        public void Add(int frameIndex)
        {
            using (var view = ProfilerDriver.GetHierarchyFrameDataView(
                       frameIndex, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                       HierarchyFrameDataView.columnSelfTime, false))
            {
                if (view == null || !view.valid)
                {
                    return;
                }

                frameTimes.Add(view.frameTimeMs);
                Walk(view, view.GetRootItemID(), new List<int>());
            }
        }

        public IEnumerable<object> Top(int count)
        {
            var frames = System.Math.Max(1, frameTimes.Count);
            return totals
                .OrderByDescending(pair => pair.Value.SelfMs)
                .Take(count)
                .Select(pair => new
                {
                    name = pair.Key,
                    selfMsPerFrame = System.Math.Round(pair.Value.SelfMs / frames, 3),
                    gcBytesPerFrame = (long)(pair.Value.GcBytes / frames),
                    calls = pair.Value.Calls / frames
                });
        }

        private void Walk(HierarchyFrameDataView view, int id, List<int> children)
        {
            view.GetItemChildren(id, children);
            foreach (var child in children.ToArray())
            {
                Accumulate(view, child);
                Walk(view, child, children);
            }
        }

        private void Accumulate(HierarchyFrameDataView view, int id)
        {
            var name = view.GetItemName(id);
            // Editor 自体の処理はゲームの計測から外す
            if (name == "EditorLoop")
            {
                return;
            }

            if (!totals.TryGetValue(name, out var total))
            {
                total = new MarkerTotal();
                totals[name] = total;
            }

            total.SelfMs += view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
            total.GcBytes += view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnGcMemory);
            total.Calls += (int)view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnCalls);
        }

        private sealed class MarkerTotal
        {
            public double SelfMs { get; set; }
            public double GcBytes { get; set; }
            public int Calls { get; set; }
        }
    }
}
