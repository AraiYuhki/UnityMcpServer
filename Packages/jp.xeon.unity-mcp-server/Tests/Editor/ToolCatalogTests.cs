using NUnit.Framework;

namespace UnityMcp.Tests
{
    public class ToolCatalogTests
    {
        [Test]
        public void EveryBuiltInToolIsClassified()
        {
            McpToolRouter.Initialize();

            foreach (var tool in McpToolRouter.GetToolList())
            {
                if (tool.GetType().Assembly != typeof(McpToolRouter).Assembly)
                {
                    continue;
                }

                Assert.AreNotEqual(ToolCatalog.CustomCategory, ToolCatalog.GetCategory(tool.Name), tool.Name);
            }
        }

        [Test]
        public void ReadOnlyToolIsNotDestructive()
        {
            var annotations = ToolCatalog.GetAnnotations("get_asset_list");

            Assert.IsTrue(annotations.ReadOnlyHint);
            Assert.IsFalse(annotations.DestructiveHint);
        }

        [Test]
        public void UnknownToolHasNoAnnotations()
        {
            Assert.IsNull(ToolCatalog.GetAnnotations("my_custom_tool"));
        }

        [TestCase("delete_asset", false)]
        [TestCase("Asset", false)]
        [TestCase("scene", true)]
        public void DisablesByNameOrCategory(string entry, bool enabled)
        {
            Assert.AreEqual(enabled, ToolAvailability.IsEnabled("delete_asset", new[] { entry }));
        }
    }
}
