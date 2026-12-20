using System;
using NUnit.Framework;
using UnityEditor;
using UnityMcp.Tools.Editor;

namespace UnityMcp.Tests
{
    public class ExecuteMenuItemTests
    {
        private const string TestMenuPath = "Tools/Unity MCP Tests/Count";

        private static int runs;

        // ツールの実行可否は呼び出し側が判定するため、ここでは利用者の許可設定を変えずに確かめられる
        [Test]
        public void RunsTheMenuItem()
        {
            var before = runs;

            new ExecuteMenuItem().Execute("{\"menuPath\":\"" + TestMenuPath + "\"}");

            Assert.AreEqual(before + 1, runs);
        }

        [Test]
        public void UnknownMenuItemFails()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            Assert.Throws<InvalidOperationException>(
                () => new ExecuteMenuItem().Execute("{\"menuPath\":\"Tools/No Such Item\"}"));
        }

        [MenuItem(TestMenuPath)]
        private static void Count()
        {
            runs++;
        }

        [TestCase("File/Exit", true)]
        [TestCase(" tools/allow MCP C# Execution", true)]
        [TestCase("Assets/Refresh", false)]
        public void BlocksItemsThatStopOrUnlockTheServer(string menuPath, bool blocked)
        {
            Assert.AreEqual(blocked, ExecuteMenuItem.IsBlocked(menuPath));
        }

        [Test]
        public void IsDisabledUnlessTheUserAllowsIt()
        {
            Assume.That(!MenuExecutionPermission.IsAllowed);

            Assert.IsFalse(ToolAvailability.IsEnabled(MenuExecutionPermission.ToolName));
        }
    }
}
