using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools.Build;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// 単純な図形のスプライト画像を作るツール。角丸の四角形は9スライスの境界も設定する。
    /// </summary>
    public class CreateSprite : IMcpTool
    {
        private const int MaxSize = 2048;

        public string Name => "create_sprite";

        public string Description =>
            "Create a simple sprite PNG (rectangle with optional rounded corners, ellipse, regular or custom polygon, star) " +
            "with fill, vertical gradient and border, imported as a Sprite. Rectangles get 9-slice borders for UI.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\",\"description\":\"'Assets/....png'\"}," +
            "\"shape\":{\"type\":\"string\",\"enum\":[\"rectangle\",\"ellipse\",\"polygon\",\"star\"],\"default\":\"rectangle\"}," +
            "\"width\":{\"type\":\"integer\",\"default\":64},\"height\":{\"type\":\"integer\",\"default\":64}," +
            "\"color\":{\"type\":\"string\",\"default\":\"#FFFFFF\"}," +
            "\"gradientColor\":{\"type\":\"string\",\"description\":\"Bottom color; color is the top\"}," +
            "\"cornerRadius\":{\"type\":\"number\",\"description\":\"rectangle, pixels\"}," +
            "\"borderWidth\":{\"type\":\"number\"},\"borderColor\":{\"type\":\"string\"}," +
            "\"sides\":{\"type\":\"integer\",\"description\":\"polygon sides (3 = triangle) or star points\",\"default\":5}," +
            "\"points\":{\"type\":\"array\",\"description\":\"Custom polygon, {x,y} from 0 to 1, bottom-left origin\"}," +
            "\"pixelsPerUnit\":{\"type\":\"number\",\"default\":100}," +
            "\"overwrite\":{\"type\":\"boolean\"}" +
            "},\"required\":[\"path\"]}";

        public Task<object> Execute(string args)
        {
            var p = JsonConvert.DeserializeObject<CreateSpriteArgs>(args ?? "{}") ?? new CreateSpriteArgs();
            Validate(p);

            var shape = SpriteShape.Create(p.Shape, p.Width, p.Height, p.CornerRadius, p.Sides,
                p.Points?.Select(point => new Vector2(point.Value<float>("x"), point.Value<float>("y"))).ToList());
            var fill = JsonVector.ReadColor(p.Color);
            var bottom = string.IsNullOrEmpty(p.GradientColor) ? fill : JsonVector.ReadColor(p.GradientColor);
            var border = string.IsNullOrEmpty(p.BorderColor) ? Color.black : JsonVector.ReadColor(p.BorderColor);
            var pixels = SpriteRasterizer.Render(shape, p.Width, p.Height, fill, bottom, p.BorderWidth, border);

            WritePng(p, pixels);
            var sliceBorder = p.Shape == "rectangle" ? Mathf.Ceil(p.CornerRadius + p.BorderWidth) + 1f : 0f;
            Import(p, sliceBorder);
            return Task.FromResult<object>(new
            {
                path = p.Path,
                width = p.Width,
                height = p.Height,
                nineSliceBorder = sliceBorder,
                message = "Use it as 'sprite' in build_objects. Set the Image type to Sliced to stretch rectangles."
            });
        }

        private static void Validate(CreateSpriteArgs p)
        {
            ProjectAssetPath.Require(p.Path ?? string.Empty, "path", allowPackages: false);
            if (!p.Path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("path must end with '.png'.");
            }

            if (p.Width < 1 || p.Height < 1 || p.Width > MaxSize || p.Height > MaxSize)
            {
                throw new InvalidOperationException($"width and height must be between 1 and {MaxSize}.");
            }

            if (File.Exists(p.Path) && !p.Overwrite)
            {
                throw new InvalidOperationException($"'{p.Path}' already exists. Pass overwrite=true to replace it.");
            }
        }

        private static void WritePng(CreateSpriteArgs p, Color[] pixels)
        {
            var texture = new Texture2D(p.Width, p.Height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels(pixels);
                texture.Apply();
                AssetFolders.Ensure(p.Path);
                File.WriteAllBytes(p.Path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void Import(CreateSpriteArgs p, float sliceBorder)
        {
            AssetDatabase.ImportAsset(p.Path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(p.Path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = p.PixelsPerUnit;
            importer.spriteBorder = Vector4.one * sliceBorder;
            importer.SaveAndReimport();
        }
    }

    internal class CreateSpriteArgs
    {
        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("shape")]
        public string Shape { get; set; } = "rectangle";

        [JsonProperty("width")]
        public int Width { get; set; } = 64;

        [JsonProperty("height")]
        public int Height { get; set; } = 64;

        [JsonProperty("color")]
        public string Color { get; set; } = "#FFFFFF";

        [JsonProperty("gradientColor")]
        public string GradientColor { get; set; }

        [JsonProperty("cornerRadius")]
        public float CornerRadius { get; set; }

        [JsonProperty("borderWidth")]
        public float BorderWidth { get; set; }

        [JsonProperty("borderColor")]
        public string BorderColor { get; set; }

        [JsonProperty("sides")]
        public int Sides { get; set; } = 5;

        [JsonProperty("points")]
        public JArray Points { get; set; }

        [JsonProperty("pixelsPerUnit")]
        public float PixelsPerUnit { get; set; } = 100f;

        [JsonProperty("overwrite")]
        public bool Overwrite { get; set; }
    }
}
