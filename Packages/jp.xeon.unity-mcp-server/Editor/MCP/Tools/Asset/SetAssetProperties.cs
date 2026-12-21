using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityMcp.Tools.Common;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// アセットのシリアライズされた値をまとめて書き換えて保存する。1つでも失敗したら何も変えない。
    /// </summary>
    public class SetAssetProperties : IMcpTool
    {
        public string Name => "set_asset_properties";

        public string Description =>
            "Set serialized values of any asset (see get_asset_properties) and save it. " +
            "Values: numbers, strings, enum names, vectors, colors, asset paths for references. Nothing changes if one fails.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\"}," +
            "\"type\":{\"type\":\"string\",\"description\":\"Sub-asset type\"}," +
            "\"properties\":{\"type\":\"object\",\"description\":\"{propertyPath: value}, e.g. {\\\"m_Gravity\\\":{\\\"y\\\":-20}}\"}" +
            "},\"required\":[\"path\",\"properties\"]}";

        public Task<object> Execute(string args)
        {
            var json = JObject.Parse(args ?? "{}");
            var asset = AssetPropertyTarget.Load(json.Value<string>("path"), json.Value<string>("type"));
            var properties = json["properties"] as JObject
                             ?? throw new InvalidOperationException("properties must be an object.");

            var serialized = new SerializedObject(asset);
            var changed = new List<string>();
            foreach (var property in properties.Properties())
            {
                var target = SerializedPropertyFinder.Find(serialized, property.Name)
                             ?? throw new InvalidOperationException(
                                 $"Property '{property.Name}' not found. Use get_asset_properties for property paths.");
                SerializedPropertyWriter.Apply(target, property.Value);
                changed.Add(target.propertyPath);
            }

            Undo.RecordObject(asset, "MCP: set asset properties");
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return Task.FromResult<object>(new { name = asset.name, changed });
        }
    }
}
