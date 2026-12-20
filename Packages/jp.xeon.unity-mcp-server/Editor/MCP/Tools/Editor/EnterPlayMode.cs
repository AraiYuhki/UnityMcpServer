using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityMcp.Tools.Compile;
using UnityMcp.Tools.Console;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tools.Editor
{
    /// <summary>
    /// Unity EditorのPlayModeを開始するツール
    /// </summary>
    public class EnterPlayMode : IMcpTool
    {
        public string Name => "enter_play_mode";

        public string Description =>
            "Enter Play Mode. Refuses with unsaved scenes or failing/unsettled compilation. Reports new console errors.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"autoSave\":{\"type\":\"boolean\",\"description\":\"Save changes first\",\"default\":false}," +
            "\"discard\":{\"type\":\"boolean\",\"description\":\"Discard changes first\",\"default\":false}," +
            "\"force\":{\"type\":\"boolean\",\"description\":\"Skip the compile check\",\"default\":false}" +
            "},\"required\":[]}";

        public Task<object> Execute(string args)
        {
            var parameters = ParseArgs(args);

            if (EditorApplication.isPlaying)
            {
                return Task.FromResult<object>(BuildAlreadyPlayingResult());
            }

            CompileGate.Ensure("enter_play_mode", parameters.Force);
            var dirtyResolution = SceneDirtyGuard.Resolve("enter_play_mode", parameters.AutoSave, parameters.Discard);
            var digest = ConsoleErrorDigest.Capture(ConsoleLogCache.Checkpoint());

            EditorApplication.isPlaying = true;

            return Task.FromResult<object>(new PlayModeResult
            {
                State = "playing",
                IsPlaying = true,
                IsPaused = false,
                Message = "Entered Play Mode. Entering Play Mode triggers a domain reload; " +
                          "poll 'get_play_mode_state' if you need to confirm it settled.",
                DirtySceneResolution = dirtyResolution,
                NewConsoleErrors = digest
            });
        }

        private static PlayModeResult BuildAlreadyPlayingResult()
        {
            return new PlayModeResult
            {
                State = "playing",
                IsPlaying = true,
                IsPaused = EditorApplication.isPaused,
                Message = "Already in Play Mode.",
                NewConsoleErrors = ConsoleErrorDigest.Capture(ConsoleLogCache.Checkpoint())
            };
        }

        private static EnterPlayModeArgs ParseArgs(string args)
        {
            if (string.IsNullOrEmpty(args))
            {
                return new EnterPlayModeArgs();
            }

            return JsonConvert.DeserializeObject<EnterPlayModeArgs>(args) ?? new EnterPlayModeArgs();
        }
    }

    internal class EnterPlayModeArgs
    {
        [JsonProperty("autoSave")]
        public bool AutoSave { get; set; }

        [JsonProperty("discard")]
        public bool Discard { get; set; }

        [JsonProperty("force")]
        public bool Force { get; set; }
    }
}
