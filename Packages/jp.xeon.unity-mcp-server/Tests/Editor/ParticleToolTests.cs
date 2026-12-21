using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityMcp.Models;
using UnityMcp.Tools.Build;
using UnityMcp.Tools.Particles;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tests
{
    public class ParticleToolTests
    {
        private const string Folder = "Assets/McpParticleTests";
        private const string PrefabPath = Folder + "/Spark.prefab";

        [SetUp]
        public void SetUp()
        {
            Build("{\"name\":\"Spark\",\"kind\":\"ParticleSystem\"}");
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        private static void Build(string spec)
        {
            new BuildObjects().Execute("{\"target\":\"" + PrefabPath + "\",\"objects\":[" + spec + "]}").Wait();
        }

        private static CallToolResult Edit(string settings)
        {
            return (CallToolResult)new EditParticles().Execute("{\"target\":\"" + PrefabPath + "\"," + settings + "}").Result;
        }

        private static ParticleSystem Load()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<ParticleSystem>();
        }

        [Test]
        public void SetsABurstThatShrinksAndFades()
        {
            Edit("\"main\":{\"duration\":1,\"loop\":false,\"lifetime\":[0.5,1],\"speed\":4,\"rotation\":90}," +
                 "\"emission\":{\"rate\":0,\"bursts\":[{\"time\":0,\"count\":40}]}," +
                 "\"sizeOverLifetime\":[{\"time\":0,\"value\":3},{\"time\":1,\"value\":0}]," +
                 "\"colorOverLifetime\":[{\"time\":0,\"color\":\"#FF0000FF\"},{\"time\":1,\"color\":\"#FF000000\"}]");

            var particles = Load();
            Assert.AreEqual(0.5f, particles.main.startLifetime.constantMin);
            Assert.AreEqual(90f * Mathf.Deg2Rad, particles.main.startRotation.constant, 0.001f);
            Assert.AreEqual(40f, particles.emission.GetBurst(0).count.constant);
            Assert.AreEqual(3f, particles.sizeOverLifetime.size.Evaluate(0f), 0.001f);
            Assert.AreEqual(1.5f, particles.sizeOverLifetime.size.Evaluate(0.5f), 0.01f);
            Assert.AreEqual(0f, particles.colorOverLifetime.color.Evaluate(1f).a, 0.001f);
        }

        [Test]
        public void FalseTurnsAModuleOffAndTrueKeepsItsSettings()
        {
            Edit("\"noise\":{\"frequency\":2}");
            Edit("\"noise\":false");
            Assert.IsFalse(Load().noise.enabled);

            Edit("\"noise\":true");
            Assert.IsTrue(Load().noise.enabled);
            Assert.AreEqual(2f, Load().noise.frequency);
        }

        [Test]
        public void VelocityKeepsOmittedAxesAndMatchesTheirMode()
        {
            Edit("\"velocityOverLifetime\":{\"x\":3}");
            Edit("\"velocityOverLifetime\":{\"y\":1}");
            Assert.AreEqual(3f, Load().velocityOverLifetime.x.constant);

            Edit("\"velocityOverLifetime\":{\"y\":[1,2]}");
            Assert.AreEqual(ParticleSystemCurveMode.TwoConstants, Load().velocityOverLifetime.x.mode);
            Assert.AreEqual(2f, Load().velocityOverLifetime.y.constantMax);
        }

        [Test]
        public void AFailureChangesNothing()
        {
            var error = Assert.Throws<InvalidOperationException>(() => Edit("\"main\":{\"duration\":9},\"noise\":{\"power\":1}"));

            StringAssert.Contains("strength", error.Message);
            Assert.AreEqual(5f, Load().main.duration);
        }

        [Test]
        public void EditsAnObjectInTheSceneAsOneUndo()
        {
            var go = new GameObject("McpSceneSpark", typeof(ParticleSystem));
            try
            {
                new EditParticles().Execute("{\"path\":\"McpSceneSpark\",\"main\":{\"maxParticles\":7}}").Wait();
                Assert.AreEqual(7, go.GetComponent<ParticleSystem>().main.maxParticles);

                Undo.PerformUndo();
                Assert.AreEqual(1000, go.GetComponent<ParticleSystem>().main.maxParticles);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PreviewShowsParticlesAndLeavesTheSceneAlone()
        {
            var wasDirty = SceneManager.GetActiveScene().isDirty;
            var result = Edit("\"main\":{\"color\":\"#FF0000\",\"size\":1},\"previewTimes\":[0,1],\"previewSize\":64");

            var summary = JObject.Parse(((TextContent)result.Content[0]).Text);
            Assert.AreEqual(0, (int)summary["preview"][0]["particles"]);
            Assert.Greater((int)summary["preview"][1]["particles"], 0);
            Assert.AreEqual(wasDirty, SceneManager.GetActiveScene().isDirty);

            var image = new Texture2D(2, 2);
            image.LoadImage(Convert.FromBase64String(((ImageContent)result.Content[1]).Data));
            Assert.AreEqual(128, image.width);
            Assert.IsFalse(HasRed(image, 0), "The first time has no particles.");
            Assert.IsTrue(HasRed(image, 64), "The particles were not drawn.");
            UnityEngine.Object.DestroyImmediate(image);
        }

        private static bool HasRed(Texture2D image, int x)
        {
            return image.GetPixels(x, 0, 64, 64).Any(color => color.r > 0.4f && color.r > color.g * 2f);
        }

        [Test]
        public void SerializedCurvesGradientsAndArraysCanBeSet()
        {
            Build("{\"path\":\"\",\"components\":[{\"type\":\"ParticleSystem\",\"properties\":{" +
                  "\"SizeModule.enabled\":true,\"SizeModule.curve.minMaxState\":1," +
                  "\"SizeModule.curve.maxCurve\":[{\"time\":0,\"value\":1},{\"time\":1,\"value\":0.25}]," +
                  "\"ColorModule.gradient.maxGradient\":[{\"time\":0,\"color\":\"#00FF00FF\"},{\"time\":1,\"color\":\"#00FF0000\"}]," +
                  "\"EmissionModule.m_Bursts\":[{\"time\":0.5,\"cycleCount\":2}],\"EmissionModule.m_BurstCount\":1}}]}");

            var particles = Load();
            Assert.AreEqual(0.25f, particles.sizeOverLifetime.size.Evaluate(1f), 0.001f);
            Assert.AreEqual(0.5f, particles.emission.GetBurst(0).time);
            Assert.AreEqual(2, particles.emission.GetBurst(0).cycleCount);

            var serialized = new SerializedObject(particles);
            Assert.AreEqual("Curve 0:1, 1:0.25", SerializedPropertyExtractor.GetPropertyValue(serialized.FindProperty("SizeModule.curve.maxCurve")));
            Assert.AreEqual("Gradient 0:#00FF00FF, 1:#00FF0000",
                SerializedPropertyExtractor.GetPropertyValue(serialized.FindProperty("ColorModule.gradient.maxGradient")));
        }
    }
}
