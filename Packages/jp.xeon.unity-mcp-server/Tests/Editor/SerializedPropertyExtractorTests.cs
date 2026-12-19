using NUnit.Framework;
using UnityEngine;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tests
{
    public class SerializedPropertyExtractorTests
    {
        private GameObject target;

        [SetUp]
        public void SetUp()
        {
            target = new GameObject("ExtractorTarget");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(target);
        }

        [Test]
        public void StringValueIsNotReportedAsArray()
        {
            var text = target.AddComponent<TextMesh>();
            text.text = "hello";

            var fields = SerializedPropertyExtractor.ExtractFields(text);

            Assert.AreEqual("hello", fields["m_Text"]);
        }
    }
}
