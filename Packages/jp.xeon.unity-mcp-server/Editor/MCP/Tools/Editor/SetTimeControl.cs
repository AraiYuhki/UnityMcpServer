using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Tools.Editor
{
    /// <summary>
    /// Play Mode の一時停止と時間の倍率を変えるツール。倍率は Play Mode を抜けるときに戻す。
    /// </summary>
    public class SetTimeControl : IMcpTool
    {
        private const string OriginalScaleKey = "UnityMcp.TimeControl.OriginalScale";

        public string Name => "set_time_control";

        public string Description =>
            "Play Mode: pause or resume, and set Time.timeScale (restored on exit). While paused, step_frames advances frame by frame.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"paused\":{\"type\":\"boolean\"}," +
            "\"timeScale\":{\"type\":\"number\",\"description\":\"0-100\"}" +
            "},\"required\":[]}";

        [InitializeOnLoadMethod]
        private static void RestoreOnExit()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public Task<object> Execute(string args)
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("set_time_control requires Play Mode. Enter Play Mode first.");
            }

            var parameters = JsonConvert.DeserializeObject<SetTimeControlArgs>(args ?? "{}") ?? new SetTimeControlArgs();
            if (parameters.TimeScale.HasValue)
            {
                SetTimeScale(parameters.TimeScale.Value);
            }

            EditorApplication.isPaused = parameters.Paused ?? EditorApplication.isPaused;
            return Task.FromResult<object>(new SetTimeControlResult(EditorApplication.isPaused, Time.timeScale));
        }

        private static void SetTimeScale(float scale)
        {
            if (scale < 0f || scale > 100f)
            {
                throw new InvalidOperationException("timeScale must be between 0 and 100.");
            }

            if (SessionState.GetFloat(OriginalScaleKey, -1f) < 0f)
            {
                SessionState.SetFloat(OriginalScaleKey, Time.timeScale);
            }

            Time.timeScale = scale;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            var original = SessionState.GetFloat(OriginalScaleKey, -1f);
            if (change != PlayModeStateChange.ExitingPlayMode || original < 0f)
            {
                return;
            }

            Time.timeScale = original;
            SessionState.EraseFloat(OriginalScaleKey);
        }
    }

    internal class SetTimeControlArgs
    {
        [JsonProperty("paused")]
        public bool? Paused { get; set; }

        [JsonProperty("timeScale")]
        public float? TimeScale { get; set; }
    }

    internal class SetTimeControlResult
    {
        public SetTimeControlResult(bool paused, float timeScale)
        {
            Paused = paused;
            TimeScale = timeScale;
        }

        [JsonProperty("paused")]
        public bool Paused { get; private set; }

        [JsonProperty("timeScale")]
        public float TimeScale { get; private set; }
    }
}
