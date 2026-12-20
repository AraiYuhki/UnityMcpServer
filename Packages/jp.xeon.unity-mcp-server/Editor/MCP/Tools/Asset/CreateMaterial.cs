using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityMcp.Tools.Build;
using UnityMcp.Tools.Material;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// マテリアルアセットを作るツール。シェーダーを省くと、使っているレンダーパイプラインの標準のものにする。
    /// </summary>
    public class CreateMaterial : IMcpTool
    {
        public string Name => "create_material";

        public string Description =>
            "Create a material asset. The shader defaults to the render pipeline's lit shader (URP, HDRP or built-in).";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\",\"description\":\"'Assets/....mat'\"}," +
            "\"shader\":{\"type\":\"string\",\"description\":\"e.g. 'Universal Render Pipeline/Unlit'\"}," +
            "\"color\":{\"type\":\"string\",\"description\":\"Main color '#RRGGBBAA'\"}," +
            "\"texture\":{\"type\":\"string\",\"description\":\"Main texture asset path\"}," +
            "\"properties\":{\"type\":\"object\",\"description\":\"Other shader properties, e.g. {\\\"_Smoothness\\\":0.2}\"}," +
            "\"overwrite\":{\"type\":\"boolean\"}" +
            "},\"required\":[\"path\"]}";

        public Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<CreateMaterialArgs>(args ?? "{}") ?? new CreateMaterialArgs();
            RequirePath(parameters);

            var material = new UnityEngine.Material(FindShader(parameters.Shader));
            if (!string.IsNullOrEmpty(parameters.Color))
            {
                material.color = JsonVector.ReadColor(parameters.Color);
            }

            if (!string.IsNullOrEmpty(parameters.Texture))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(parameters.Texture);
                material.mainTexture = texture != null
                    ? texture
                    : throw new InvalidOperationException($"Texture not found: '{parameters.Texture}'");
            }

            ApplyProperties(material, parameters.Properties);
            Save(material, parameters);
            return Task.FromResult<object>(new { path = parameters.Path, shader = material.shader.name });
        }

        /// <summary>今のレンダーパイプラインの標準のシェーダー</summary>
        public static Shader DefaultShader()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            var typeName = pipeline == null ? string.Empty : pipeline.GetType().Name;
            if (typeName.Contains("Universal"))
            {
                return Shader.Find("Universal Render Pipeline/Lit");
            }

            return Shader.Find(typeName.Contains("HD") ? "HDRP/Lit" : "Standard");
        }

        private static Shader FindShader(string name)
        {
            var shader = string.IsNullOrEmpty(name) ? DefaultShader() : Shader.Find(name);
            return shader != null ? shader : throw new InvalidOperationException($"Shader not found: '{name}'");
        }

        private static void ApplyProperties(UnityEngine.Material material, JObject properties)
        {
            foreach (var property in properties?.Properties() ?? Array.Empty<JProperty>())
            {
                if (!material.HasProperty(property.Name))
                {
                    throw new InvalidOperationException($"Shader '{material.shader.name}' has no property '{property.Name}'.");
                }

                var type = SetMaterialProperty.FindPropertyType(material.shader, property.Name);
                SetMaterialProperty.ApplyValue(material, property.Name, type, property.Value);
            }
        }

        private static void RequirePath(CreateMaterialArgs parameters)
        {
            ProjectAssetPath.Require(parameters.Path ?? string.Empty, "path", allowPackages: false);
            if (!parameters.Path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("path must end with '.mat'.");
            }
        }

        private static void Save(UnityEngine.Material material, CreateMaterialArgs parameters)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(parameters.Path);
            if (existing == null)
            {
                AssetFolders.Ensure(parameters.Path);
                AssetDatabase.CreateAsset(material, parameters.Path);
                return;
            }

            if (!parameters.Overwrite)
            {
                throw new InvalidOperationException($"'{parameters.Path}' already exists. Pass overwrite=true to replace it.");
            }

            // 参照を保ったまま中身を置き換える
            existing.shader = material.shader;
            existing.CopyPropertiesFromMaterial(material);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
        }
    }

    internal class CreateMaterialArgs
    {
        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("shader")]
        public string Shader { get; set; }

        [JsonProperty("color")]
        public string Color { get; set; }

        [JsonProperty("texture")]
        public string Texture { get; set; }

        [JsonProperty("properties")]
        public JObject Properties { get; set; }

        [JsonProperty("overwrite")]
        public bool Overwrite { get; set; }
    }
}
