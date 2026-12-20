using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityMcp.Auth.Clients;

namespace UnityMcp.Tests
{
    public class McpClientConfigWriterTests
    {
        [Test]
        public void JsonKeepsOtherServersAndSettings()
        {
            var existing = "{\"theme\":\"dark\",\"mcpServers\":{\"other\":{\"url\":\"x\"}}}";

            var json = JObject.Parse(McpClientConfigWriter.Merge(McpClientProfile.GeminiCli, existing, 7001, "abc"));

            Assert.AreEqual("dark", json.Value<string>("theme"));
            Assert.AreEqual("x", json["mcpServers"]["other"].Value<string>("url"));
            Assert.AreEqual("http://localhost:7001/mcp/", json["mcpServers"]["unity-mcp"].Value<string>("httpUrl"));
            Assert.AreEqual("Bearer abc", json["mcpServers"]["unity-mcp"]["headers"].Value<string>("Authorization"));
        }

        [Test]
        public void TomlReplacesOnlyTheManagedBlock()
        {
            var first = McpClientConfigWriter.Merge(McpClientProfile.Codex, "model = \"m\"", 7000, "abc");

            var second = McpClientConfigWriter.Merge(McpClientProfile.Codex, first, 7001, "abc");

            StringAssert.StartsWith("model = \"m\"\n", second);
            StringAssert.Contains("localhost:7001", second);
            StringAssert.DoesNotContain("localhost:7000", second);
        }

        [Test]
        public void TomlRefusesToDuplicateAHandWrittenServer()
        {
            var existing = "[mcp_servers.unity-mcp]\nurl = \"x\"\n";

            Assert.Throws<InvalidOperationException>(
                () => McpClientConfigWriter.Merge(McpClientProfile.Codex, existing, 7000, "abc"));
        }
    }
}
