using NUnit.Framework;
using UnityEngine;
using UnityMcp.Tools;

namespace UnityMcp.Tests
{
    public class UnityTypeFinderTests
    {
        [TestCase("BoxCollider")]
        [TestCase("UnityEngine.BoxCollider")]
        public void FindsComponentByShortOrFullName(string typeName)
        {
            Assert.AreEqual(typeof(BoxCollider), UnityTypeFinder.FindDerived<Component>(typeName));
        }

        [Test]
        public void FindsScriptableObjectType()
        {
            var type = UnityTypeFinder.FindDerived<ScriptableObject>(nameof(McpServerSetting));

            Assert.AreEqual(typeof(McpServerSetting), type);
        }

        [Test]
        public void IgnoresTypeOutsideBaseType()
        {
            Assert.IsNull(UnityTypeFinder.FindDerived<Component>(nameof(McpServerSetting)));
        }
    }
}
