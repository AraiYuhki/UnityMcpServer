using Newtonsoft.Json;
using NUnit.Framework;
using UnityMcp.JsonRpc;
using UnityMcp.Modern;

namespace UnityMcp.Tests
{
    public class ModernProtocolTests
    {
        private const string Version = ModernProtocol.Version;

        [Test]
        public void RequestWithoutVersionMetaIsLegacy()
        {
            var request = Parse("{\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-06-18\"}}");

            Assert.IsFalse(ModernProtocol.IsModern(request));
        }

        [TestCase("check_status")]
        [TestCase("=?base64?Y2hlY2tfc3RhdHVz?=")]
        public void AcceptsMatchingHeaders(string nameHeader)
        {
            var request = CreateCall(Version);

            Assert.IsTrue(ModernProtocol.IsModern(request));
            Assert.IsNull(ModernProtocol.Validate(request, Version, "tools/call", nameHeader));
        }

        [TestCase(null, "tools/call", "check_status")]
        [TestCase(Version, "tools/list", "check_status")]
        [TestCase(Version, "tools/call", "delete_asset")]
        [TestCase(Version, "tools/call", null)]
        public void RejectsMismatchedHeaders(string version, string method, string name)
        {
            var error = ModernProtocol.Validate(CreateCall(Version), version, method, name);

            Assert.AreEqual(JsonRpcErrorCodes.HeaderMismatch, error.Code);
        }

        [Test]
        public void RejectsUnknownVersion()
        {
            var error = ModernProtocol.Validate(CreateCall("2099-01-01"), "2099-01-01", "tools/call", "check_status");

            Assert.AreEqual(JsonRpcErrorCodes.UnsupportedProtocolVersion, error.Code);
        }

        private static JsonRpcRequest CreateCall(string version)
        {
            return Parse("{\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"check_status\",\"_meta\":" +
                         "{\"io.modelcontextprotocol/protocolVersion\":\"" + version + "\"}}}");
        }

        private static JsonRpcRequest Parse(string json)
        {
            return JsonConvert.DeserializeObject<JsonRpcRequest>(json);
        }
    }
}
