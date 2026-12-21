using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// アセット（ScriptableObject、マテリアル、ProjectSettings など）のシリアライズされた値を読む。
    /// </summary>
    public class GetAssetProperties : IMcpTool
    {
        public string Name => "get_asset_properties";

        public string Description =>
            "Read the serialized values of any asset: ScriptableObjects, settings assets, sub-assets (pick by type), " +
            "or 'ProjectSettings/*.asset' such as DynamicsManager, TagManager or QualitySettings.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\"}," +
            "\"type\":{\"type\":\"string\",\"description\":\"Sub-asset type, e.g. 'AnimatorStateMachine'\"}," +
            "\"filter\":{\"type\":\"string\",\"description\":\"Only property paths containing this\"}" +
            "},\"required\":[\"path\"]}";

        public Task<object> Execute(string args)
        {
            var json = JObject.Parse(args ?? "{}");
            var asset = AssetPropertyTarget.Load(json.Value<string>("path"), json.Value<string>("type"));
            var filter = json.Value<string>("filter");
            var fields = SerializedPropertyExtractor.ExtractFields(asset)
                .Where(field => string.IsNullOrEmpty(filter) || field.Key.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToDictionary(field => field.Key, field => field.Value);
            return Task.FromResult<object>(new { name = asset.name, type = asset.GetType().Name, fields });
        }
    }
}
