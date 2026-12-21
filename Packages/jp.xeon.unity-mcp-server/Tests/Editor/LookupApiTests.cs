using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityMcp.Tools.Docs;

namespace UnityMcp.Tests
{
    public class LookupApiTests
    {
        private static JObject Lookup(string query)
        {
            return JObject.FromObject(new LookupApi().Execute("{\"query\":\"" + query + "\"}").Result);
        }

        [Test]
        public void ListsOverloadsOfAMember()
        {
            var match = Lookup("Rigidbody.AddForce")["matches"][0];

            Assert.AreEqual("UnityEngine.Rigidbody", (string)match["type"]);
            StringAssert.Contains("void AddForce(Vector3 force, ForceMode mode)", match["members"].ToString());
            StringAssert.EndsWith("/script-reference/unityengine/rigidbody/addforce", (string)match["docs"]);
        }

        [Test]
        public void PrefersTheTypeThatHasTheMember()
        {
            var match = Lookup("Object.Destroy")["matches"][0];

            Assert.AreEqual("UnityEngine.Object", (string)match["type"]);
        }

        [Test]
        public void ShowsObsoleteMessages()
        {
            var members = Lookup("Object.FindObjectsOfType")["matches"][0]["members"].ToString();

            StringAssert.Contains("[Obsolete:", members);
        }

        [Test]
        public void UnknownNamesFail()
        {
            var error = Assert.Throws<AggregateException>(() => new LookupApi().Execute("{\"query\":\"NoSuchTypeAnywhere\"}").Wait());
            Assert.IsInstanceOf<InvalidOperationException>(error.InnerException);
        }

        // docs.unity.com に接続できない環境では判定しない
        [Test]
        public void FetchesTheScriptingApiPage()
        {
            JObject result;
            try
            {
                result = JObject.FromObject(new LookupApi().Execute("{\"query\":\"Rigidbody.AddForce\",\"docs\":true}").Result);
            }
            catch (AggregateException error) when (error.InnerException is System.Net.Http.HttpRequestException or TaskCanceledException)
            {
                Assert.Inconclusive("docs.unity.com is not reachable: " + error.InnerException.Message);
                return;
            }

            StringAssert.Contains("Adds a force", (string)result["docs"]);
        }
    }
}
