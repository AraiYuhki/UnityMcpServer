using NUnit.Framework;
using UnityEngine;
using UnityMcp.Tools;

namespace UnityMcp.Tests
{
    public class GameObjectLocatorTests
    {
        private GameObject root;
        private GameObject first;
        private GameObject second;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("LocatorRoot");
            first = CreateChild("Same");
            second = CreateChild("Same");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void FindsByHierarchyPath()
        {
            Assert.AreSame(first, GameObjectLocator.Find("LocatorRoot/Same"));
        }

        [Test]
        public void IdDistinguishesObjectsWithSameName()
        {
            Assert.AreSame(second, GameObjectLocator.Find(GameObjectLocator.ToReference(second)));
        }

        [Test]
        public void ReturnsNullForDestroyedId()
        {
            var reference = GameObjectLocator.ToReference(second);
            Object.DestroyImmediate(second);

            Assert.IsTrue(GameObjectLocator.Find(reference) == null);
        }

        [Test]
        public void ReturnsNullForUnknownPath()
        {
            Assert.IsNull(GameObjectLocator.Find("LocatorRoot/Missing"));
        }

        private GameObject CreateChild(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform);
            return child;
        }
    }
}
