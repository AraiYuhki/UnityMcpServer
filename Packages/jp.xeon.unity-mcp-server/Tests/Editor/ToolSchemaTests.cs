using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace UnityMcp.Tests
{
    public class ToolSchemaTests
    {
        [Test]
        public void EveryToolHasADescriptionAndValidSchema()
        {
            foreach (var tool in McpToolRouter.GetToolList())
            {
                // CommonMcpTool などはスキーマを持たない
                if (string.IsNullOrEmpty(tool.InputSchema))
                {
                    continue;
                }

                Assert.IsNotEmpty(tool.Description, tool.Name);
                Assert.DoesNotThrow(() => JObject.Parse(tool.InputSchema), tool.Name);
            }
        }
    }
}
