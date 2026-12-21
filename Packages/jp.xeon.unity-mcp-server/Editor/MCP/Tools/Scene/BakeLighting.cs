using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityMcp.Tools.Scene
{
    /// <summary>
    /// 開いているシーンのライトマップ・ライトプローブ・反射プローブをベイクする。完了まで待つ。
    /// </summary>
    public class BakeLighting : IMcpTool
    {
        private const int DefaultTimeoutSeconds = 600;

        public string Name => "bake_lighting";

        public string Description =>
            "Bake lightmaps, light probes and reflection probes of the open scenes and wait until done, or clear them. " +
            "Lighting settings can be changed with set_asset_properties on the scene's LightingSettings asset.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"clear\":{\"type\":\"boolean\",\"description\":\"Remove baked data instead\"}," +
            "\"timeoutSeconds\":{\"type\":\"integer\",\"default\":600}" +
            "}}";

        public async Task<object> Execute(string args)
        {
            var json = JObject.Parse(args ?? "{}");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play Mode before baking.");
            }

            if (json.Value<bool?>("clear") == true)
            {
                Lightmapping.Clear();
                Lightmapping.ClearDiskCache();
                return new { cleared = true };
            }

            var timer = Stopwatch.StartNew();
            if (!Lightmapping.BakeAsync())
            {
                throw new InvalidOperationException("Unity could not start the bake (is another bake running?).");
            }

            var timeout = TimeSpan.FromSeconds(json.Value<int?>("timeoutSeconds") ?? DefaultTimeoutSeconds);
            while (Lightmapping.isRunning && timer.Elapsed < timeout)
            {
                await Task.Delay(250);
            }

            if (Lightmapping.isRunning)
            {
                return new { completed = false, seconds = (int)timer.Elapsed.TotalSeconds, message = "Still baking. Check again later." };
            }

            return new
            {
                completed = true,
                seconds = Math.Round(timer.Elapsed.TotalSeconds, 1),
                lightmaps = UnityEngine.LightmapSettings.lightmaps.Length,
                message = "Baked. Save the scene to keep the lighting data reference."
            };
        }
    }
}
