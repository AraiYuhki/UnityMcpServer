using NUnit.Framework;
using UnityEngine;
using UnityMcp.Tools.Asset;

namespace UnityMcp.Tests
{
    public class SpriteRasterizerTests
    {
        private static Color[] Render(string kind, int width, int height, float cornerRadius = 0f, int sides = 5)
        {
            var shape = SpriteShape.Create(kind, width, height, cornerRadius, sides, null);
            return SpriteRasterizer.Render(shape, width, height, Color.white, Color.white, 0f, Color.black);
        }

        [Test]
        public void EllipseIsOpaqueInsideAndClearAtTheCorners()
        {
            var pixels = Render("ellipse", 32, 32);

            Assert.AreEqual(1f, pixels[16 * 32 + 16].a, 0.001f);
            Assert.AreEqual(0f, pixels[0].a, 0.001f);
        }

        [Test]
        public void RoundedCornersAreClearButEdgesAreFilled()
        {
            var pixels = Render("rectangle", 32, 32, 8f);

            Assert.AreEqual(0f, pixels[0].a, 0.001f);
            Assert.AreEqual(1f, pixels[16 * 32].a, 0.001f);
        }

        [Test]
        public void EdgesAreAntialiased()
        {
            var pixels = Render("ellipse", 64, 64);

            var partial = 0;
            foreach (var pixel in pixels)
            {
                if (pixel.a > 0.05f && pixel.a < 0.95f)
                {
                    partial++;
                }
            }

            Assert.Greater(partial, 0);
        }

        [Test]
        public void StarHasAHoleBetweenItsPoints()
        {
            var pixels = Render("star", 64, 64);

            Assert.AreEqual(1f, pixels[32 * 64 + 32].a, 0.001f);
            // 真上の頂点と右上の頂点の間（中心から上へ 0.35 の高さで、右へずらした位置）は欠けている
            Assert.AreEqual(0f, pixels[50 * 64 + 44].a, 0.001f);
        }

        [Test]
        public void BorderUsesTheBorderColor()
        {
            var shape = SpriteShape.Create("rectangle", 16, 16, 0f, 0, null);
            var pixels = SpriteRasterizer.Render(shape, 16, 16, Color.white, Color.white, 2f, Color.red);

            Assert.AreEqual(Color.red, pixels[8 * 16]);
            Assert.AreEqual(Color.white, pixels[8 * 16 + 8]);
        }

        [Test]
        public void GradientGoesFromBottomToTop()
        {
            var shape = SpriteShape.Create("rectangle", 4, 4, 0f, 0, null);
            var pixels = SpriteRasterizer.Render(shape, 4, 4, Color.white, Color.black, 0f, Color.black);

            Assert.AreEqual(0f, pixels[1].r, 0.001f);
            Assert.AreEqual(1f, pixels[3 * 4 + 1].r, 0.001f);
        }

        [Test]
        public void UnknownShapeFails()
        {
            Assert.Throws<System.InvalidOperationException>(() => SpriteShape.Create("blob", 8, 8, 0f, 0, null));
        }
    }
}
