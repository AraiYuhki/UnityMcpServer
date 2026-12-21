using System;
using NUnit.Framework;

namespace UnityMcp.Tests
{
    public class ToolLoadingTests
    {
        private static readonly string[] AllTools =
        {
            "check_status", "run_editmode_tests", "get_editmode_test_results", "simulate_touch", "create_prefab"
        };

        private static string NewSession()
        {
            return "test-" + Guid.NewGuid();
        }

        [Test]
        public void OnlyCommonToolsAreListedAtFirst()
        {
            var session = NewSession();

            Assert.IsTrue(ToolLoading.IsListed("check_status", session, false));
            Assert.IsFalse(ToolLoading.IsListed("run_editmode_tests", session, false));
            Assert.IsTrue(ToolLoading.IsListed("run_editmode_tests", session, true));
        }

        [Test]
        public void LoadsByGroupOrToolName()
        {
            var session = NewSession();

            var loaded = ToolLoading.Load(session, new[] { "TEST", "simulate_touch" }, AllTools);

            CollectionAssert.AreEquivalent(new[] { "run_editmode_tests", "get_editmode_test_results", "simulate_touch" }, loaded);
            Assert.IsTrue(ToolLoading.IsListed("simulate_touch", session, false));
            Assert.IsFalse(ToolLoading.IsListed("create_prefab", session, false));
        }

        [Test]
        public void LoadedToolsBelongToOneSession()
        {
            var first = NewSession();
            ToolLoading.Load(first, new[] { "prefab" }, AllTools);

            Assert.IsFalse(ToolLoading.IsListed("create_prefab", NewSession(), false));
        }

        [Test]
        public void WithoutASessionNothingIsRemembered()
        {
            var loaded = ToolLoading.Load(null, new[] { "prefab" }, AllTools);

            CollectionAssert.AreEqual(new[] { "create_prefab" }, loaded);
            Assert.IsFalse(ToolLoading.IsListed("create_prefab", null, false));
        }

        [Test]
        public void GroupsLeaveOutCommonTools()
        {
            var groups = ToolLoading.Groups(AllTools);

            Assert.IsFalse(groups.ContainsKey("status"));
            CollectionAssert.AreEqual(new[] { "get_editmode_test_results", "run_editmode_tests" }, groups["test"]);
        }

        [Test]
        public void CommonToolsAreRegistered()
        {
            McpToolRouter.Initialize();
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var tool in McpToolRouter.GetToolList())
            {
                names.Add(tool.Name);
            }

            foreach (var core in new[] { "load_tools", "call_tool", "verify_changes", "build_objects", "take_screenshot" })
            {
                Assert.IsTrue(ToolLoading.IsCore(core), core);
                Assert.IsTrue(names.Contains(core), core);
            }
        }
    }
}
