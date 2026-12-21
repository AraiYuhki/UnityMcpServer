using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityMcp.Handlers;
using UnityMcp.JsonRpc;

namespace UnityMcp.Tests
{
    public class ResourcesAndPromptsTests
    {
        private static JsonRpcRequest Request(string method, object parameters = null)
        {
            return new JsonRpcRequest
            {
                Id = 1,
                Method = method,
                Params = parameters == null ? null : JObject.FromObject(parameters)
            };
        }

        private static JObject Result(JsonRpcResponse response)
        {
            Assert.IsNull(response.Error, response.Error?.Message);
            return JObject.FromObject(response.Result);
        }

        [Test]
        public void ReadsProjectInformation()
        {
            var response = new ResourcesHandler().Read(Request("resources/read", new { uri = "unity://project" })).Result;

            var text = (string)Result(response)["contents"][0]["text"];
            StringAssert.Contains("unityVersion", text);
            StringAssert.Contains("com.unity.test-framework", text);
        }

        [Test]
        public void ListsEveryResource()
        {
            var resources = Result(new ResourcesHandler().List(Request("resources/list")))["resources"];

            Assert.AreEqual(4, ((JArray)resources).Count);
        }

        [Test]
        public void UnknownResourceIsAnError()
        {
            var response = new ResourcesHandler().Read(Request("resources/read", new { uri = "unity://nope" })).Result;

            Assert.AreEqual(JsonRpcErrorCodes.InvalidParams, response.Error.Code);
        }

        [Test]
        public void PromptsFillInTheArgument()
        {
            var response = new PromptsHandler().Get(Request("prompts/get", new { name = "build_scene", arguments = new { what = "a park" } }));

            StringAssert.Contains("a park", (string)Result(response)["messages"][0]["content"]["text"]);
        }

        [Test]
        public void PromptsWithoutArgumentsWork()
        {
            var response = new PromptsHandler().Get(Request("prompts/get", new { name = "playtest" }));

            StringAssert.Contains("(not specified)", (string)Result(response)["messages"][0]["content"]["text"]);
        }
    }
}
