using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityMcp.Tools.Console;

namespace UnityMcp.Tests
{
    public class LogEntryTests
    {
        [Test]
        public void WithoutStackTraceOmitsOnlyStackTrace()
        {
            var entry = LogEntry.Create(5, "boom", "at Foo.Bar()", LogType.Error);

            var json = JObject.FromObject(entry.WithoutStackTrace());

            Assert.IsFalse(json.ContainsKey("stackTrace"));
            Assert.AreEqual(5, json.Value<long>("id"));
            Assert.AreEqual("Error", json.Value<string>("type"));
            Assert.AreEqual("boom", json.Value<string>("message"));
        }
    }
}
