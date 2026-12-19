using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tests
{
    public class LayerMaskWriteTests
    {
        private LayerMaskFixture fixture;

        [SetUp]
        public void SetUp()
        {
            fixture = ScriptableObject.CreateInstance<LayerMaskFixture>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(fixture);
        }

        [TestCase("\"UI\"", 1 << 5)]
        [TestCase("[\"Default\",\"UI\"]", (1 << 0) | (1 << 5))]
        [TestCase("\"Everything\"", -1)]
        [TestCase("\"Nothing\"", 0)]
        [TestCase("33", 33)]
        public void WritesBitMask(string json, int expected)
        {
            Write(json);

            Assert.AreEqual(expected, fixture.Mask);
        }

        [TestCase("\"Nothing\"")]
        [TestCase("\"Everything\"")]
        [TestCase("[\"Default\",\"UI\"]")]
        [TestCase("1073741824")]
        public void ReadsBackInWritableForm(string json)
        {
            Write(json);

            var serialized = new SerializedObject(fixture);
            var value = SerializedPropertyExtractor.GetPropertyValue(serialized.FindProperty("mask"));

            Assert.AreEqual(JToken.Parse(json).ToString(), JToken.FromObject(value).ToString());
        }

        [Test]
        public void RejectsUnknownLayerName()
        {
            Assert.Throws<InvalidOperationException>(() => Write("\"NoSuchLayer\""));
        }

        private void Write(string json)
        {
            var serialized = new SerializedObject(fixture);
            SerializedPropertyWriter.Apply(serialized.FindProperty("mask"), JToken.Parse(json));
            serialized.ApplyModifiedProperties();
        }
    }
}
