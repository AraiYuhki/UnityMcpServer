using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace UnityMcp.Tools.Profiling
{
    /// <summary>
    /// Play Mode のフレームを記録して、フレーム時間・描画の統計・重い処理の上位・メモリを返す。
    /// </summary>
    public class ProfileFrames : IMcpTool
    {
        private const int MaxFrames = 1000;

        public string Name => "profile_frames";

        public string Description =>
            "Record frames in Play Mode with the Profiler and summarize: frame time (avg, max, p95), draw calls, batches, " +
            "triangles, GC allocation, memory, and the main-thread markers with the most self time.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"frames\":{\"type\":\"integer\",\"default\":120}," +
            "\"top\":{\"type\":\"integer\",\"default\":15,\"description\":\"How many markers to list\"}" +
            "}}";

        public async Task<object> Execute(string args)
        {
            var json = JObject.Parse(args ?? "{}");
            var frames = Math.Clamp(json.Value<int?>("frames") ?? 120, 1, MaxFrames);
            if (!EditorApplication.isPlaying || EditorApplication.isPaused)
            {
                throw new InvalidOperationException("Enter Play Mode (not paused) first.");
            }

            using (var stats = new RenderStats())
            {
                var range = await Record(frames);
                var sampler = new FrameSampler();
                for (var frame = range.first; frame <= range.last; frame++)
                {
                    sampler.Add(frame);
                }

                return Summarize(sampler, stats, json.Value<int?>("top") ?? 15);
            }
        }

        private static async Task<(int first, int last)> Record(int frames)
        {
            var wasEnabled = ProfilerDriver.enabled;
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.enabled = true;
            try
            {
                var start = Time.frameCount;
                var deadline = DateTime.UtcNow.AddSeconds(30 + frames / 10);
                while (Time.frameCount - start < frames && DateTime.UtcNow < deadline && EditorApplication.isPlaying)
                {
                    await Task.Delay(16);
                }
            }
            finally
            {
                ProfilerDriver.enabled = wasEnabled;
            }

            return (ProfilerDriver.firstFrameIndex, ProfilerDriver.lastFrameIndex);
        }

        private static object Summarize(FrameSampler sampler, RenderStats stats, int top)
        {
            var times = sampler.FrameTimes.OrderBy(t => t).ToList();
            if (times.Count == 0)
            {
                throw new InvalidOperationException("No frames were recorded.");
            }

            return new
            {
                frames = times.Count,
                frameMs = new
                {
                    avg = Math.Round(times.Average(), 2),
                    p95 = Math.Round(times[(int)((times.Count - 1) * 0.95)], 2),
                    max = Math.Round(times[times.Count - 1], 2)
                },
                rendering = stats.Averages(),
                memoryMb = new
                {
                    allocated = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576,
                    managedHeap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576
                },
                topMarkers = sampler.Top(Math.Clamp(top, 1, 50)),
                note = "Times include Editor overhead; profile a development build for final numbers."
            };
        }
    }

    /// <summary>描画と GC の統計をフレームごとに記録する</summary>
    internal sealed class RenderStats : IDisposable
    {
        private readonly (string Name, ProfilerRecorder Recorder)[] recorders =
        {
            ("drawCalls", ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1000)),
            ("batches", ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1000)),
            ("setPassCalls", ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1000)),
            ("triangles", ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1000)),
            ("gcAllocBytes", ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1000))
        };

        public object Averages()
        {
            return recorders.ToDictionary(r => r.Name, r => Average(r.Recorder));
        }

        private static long Average(ProfilerRecorder recorder)
        {
            if (!recorder.Valid || recorder.Count == 0)
            {
                return -1;
            }

            var samples = new System.Collections.Generic.List<ProfilerRecorderSample>(recorder.Count);
            recorder.CopyTo(samples);
            return (long)samples.Average(sample => sample.Value);
        }

        public void Dispose()
        {
            foreach (var (_, recorder) in recorders)
            {
                recorder.Dispose();
            }
        }
    }
}
