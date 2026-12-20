using UnityEngine;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// 図形を、縁を滑らかにしてピクセルへ塗る。
    /// </summary>
    public static class SpriteRasterizer
    {
        /// <param name="bottomColor">縦のグラデーションの下端。上端は fill</param>
        public static Color[] Render(
            SpriteShape shape, int width, int height, Color fill, Color bottomColor, float borderWidth, Color borderColor)
        {
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                var rowFill = Color.Lerp(bottomColor, fill, height == 1 ? 1f : (float)y / (height - 1));
                for (var x = 0; x < width; x++)
                {
                    var distance = shape.Distance(x + 0.5f, y + 0.5f);
                    pixels[y * width + x] = Shade(distance, rowFill, borderWidth, borderColor);
                }
            }

            return pixels;
        }

        private static Color Shade(float distance, Color fill, float borderWidth, Color borderColor)
        {
            var color = fill;
            if (borderWidth > 0f)
            {
                color = Color.Lerp(borderColor, fill, Coverage(distance + borderWidth));
            }

            color.a *= Coverage(distance);
            return color;
        }

        private static float Coverage(float distance)
        {
            return Mathf.Clamp01(0.5f - distance);
        }
    }
}
