using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools.Asset;

namespace UnityMcp.Tests
{
    public class AssetCreationToolTests
    {
        private const string Folder = "Assets/McpAssetCreationTests";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void CreatesASlicedSprite()
        {
            var path = Folder + "/Nested/Panel.png";

            new CreateSprite().Execute("{\"path\":\"" + path + "\",\"width\":40,\"height\":20,\"cornerRadius\":6}").Wait();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.IsNotNull(sprite);
            Assert.AreEqual(40f, sprite.rect.width);
            Assert.AreEqual(7f, sprite.border.x);
        }

        [Test]
        public void RefusesToOverwriteASprite()
        {
            var args = "{\"path\":\"" + Folder + "/Dot.png\",\"shape\":\"ellipse\"}";
            new CreateSprite().Execute(args).Wait();

            var error = Assert.Throws<InvalidOperationException>(() => new CreateSprite().Execute(args));

            StringAssert.Contains("overwrite", error.Message);
        }

        [Test]
        public void CreatesAMaterialWithThePipelineShader()
        {
            var path = Folder + "/Red.mat";

            new CreateMaterial().Execute("{\"path\":\"" + path + "\",\"color\":\"#FF0000\"}").Wait();

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.AreEqual(CreateMaterial.DefaultShader(), material.shader);
            Assert.AreEqual(Color.red, material.color);
        }

        [Test]
        public void OverwritingAMaterialKeepsItsGuid()
        {
            var path = Folder + "/Reused.mat";
            new CreateMaterial().Execute("{\"path\":\"" + path + "\",\"color\":\"#FF0000\"}").Wait();
            var guid = AssetDatabase.AssetPathToGUID(path);

            new CreateMaterial().Execute("{\"path\":\"" + path + "\",\"color\":\"#0000FF\",\"overwrite\":true}").Wait();

            // 置き換えずに上書きするので、このマテリアルへの参照は切れない
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.blue, AssetDatabase.LoadAssetAtPath<Material>(path).color);
        }
    }
}
