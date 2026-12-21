using System;
using System.Collections;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityMcp.Auth.Clients;

namespace UnityMcp.Tests
{
    public class StdioBridgeTests
    {
        [Test]
        public void MergeKeepsOtherServersAndSettings()
        {
            var existing = "{\"globalShortcut\":\"x\",\"mcpServers\":{\"other\":{\"command\":\"node\"}}}";

            var merged = JObject.Parse(StdioClients.Merge(existing, "unity-game", "dotnet", new[] { "bridge.dll", "C:/Game" }));

            Assert.AreEqual("x", (string)merged["globalShortcut"]);
            Assert.AreEqual("node", (string)merged["mcpServers"]["other"]["command"]);
            Assert.AreEqual("C:/Game", (string)merged["mcpServers"]["unity-game"]["args"][1]);
        }

        [Test]
        public void BridgeBuildsWithTheBundledRuntime()
        {
            var (command, args) = StdioBridge.Prepare();

            FileAssert.Exists(command);
            FileAssert.Exists(args[0]);
            FileAssert.Exists(System.IO.Path.ChangeExtension(args[0], ".runtimeconfig.json"));
        }

        // サーバーが動いている Editor でだけ、中継プログラムを起動して往復を確かめる。
        // サーバーはメインスレッドで要求を処理するため、待つ間はフレームを進める
        [UnityTest]
        public IEnumerator BridgeRelaysRequestsToTheServer()
        {
            if (!McpServer.IsRunning)
            {
                Assert.Ignore("The MCP server is not running (batch mode).");
            }

            var (command, args) = StdioBridge.Prepare();
            var start = new ProcessStartInfo(command, $"\"{args[0]}\" \"{args[1]}\"")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8,
                CreateNoWindow = true
            };

            using (var process = Process.Start(start))
            {
                process.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test\",\"version\":\"1\"}}}");
                var initialize = process.StandardOutput.ReadLineAsync();
                yield return WaitFor(initialize);
                process.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}");
                process.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"ping\"}");
                var ping = process.StandardOutput.ReadLineAsync();
                yield return WaitFor(ping);
                process.StandardInput.Close();
                process.WaitForExit(5000);

                StringAssert.Contains("serverInfo", initialize.Result);
                Assert.AreEqual(2, (int)JObject.Parse(ping.Result)["id"]);
            }
        }

        private static IEnumerator WaitFor(Task task)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (!task.IsCompleted && DateTime.UtcNow < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(task.IsCompleted, "The bridge did not answer.");
        }
    }
}
