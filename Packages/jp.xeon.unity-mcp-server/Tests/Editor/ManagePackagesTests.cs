using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityMcp.Tools.Package;

namespace UnityMcp.Tests
{
    public class ManagePackagesTests
    {
        [UnityTest]
        public IEnumerator ListsDirectDependencies()
        {
            var task = new ManagePackages().Execute("{\"action\":\"list\"}");
            while (!task.IsCompleted)
            {
                yield return null;
            }

            var result = JObject.FromObject(task.Result);
            StringAssert.Contains("com.unity.test-framework", result["packages"].ToString());
        }

        [Test]
        public void UnknownActionFails()
        {
            var error = Assert.Throws<AggregateException>(() => new ManagePackages().Execute("{\"action\":\"update\"}").Wait());

            StringAssert.Contains("action", error.InnerException?.Message);
        }

        [Test]
        public void AddNeedsAPackage()
        {
            var error = Assert.Throws<AggregateException>(() => new ManagePackages().Execute("{\"action\":\"add\"}").Wait());

            StringAssert.Contains("package", error.InnerException?.Message);
        }
    }
}
