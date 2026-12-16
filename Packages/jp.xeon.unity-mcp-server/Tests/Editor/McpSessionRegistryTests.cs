using NUnit.Framework;

namespace UnityMcp.Tests
{
    /// <summary>
    /// 複数クライアント同時接続のためのセッション管理のテスト
    /// </summary>
    public class McpSessionRegistryTests
    {
        [Test]
        public void Create_TwoClients_GetIndependentSessions()
        {
            var registry = new McpSessionRegistry();

            var first = registry.Create();
            var second = registry.Create();

            Assert.AreNotEqual(first.Session.SessionId, second.Session.SessionId);
            Assert.AreEqual(2, registry.Count);
        }

        [Test]
        public void Remove_OneSession_KeepsOthersValid()
        {
            var registry = new McpSessionRegistry();
            var first = registry.Create();
            var second = registry.Create();

            registry.Remove(first.Session.SessionId);

            Assert.IsFalse(registry.TryGet(first.Session.SessionId, out _));
            Assert.IsTrue(registry.TryGet(second.Session.SessionId, out _));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("unknown")]
        public void TryGet_UnknownOrMissingId_ReturnsFalse(string id)
        {
            var registry = new McpSessionRegistry();

            Assert.IsFalse(registry.TryGet(id, out var router));
            Assert.IsNull(router);
        }

        [Test]
        public void Create_OverCapacity_EvictsLeastRecentlyUsed()
        {
            var registry = new McpSessionRegistry(2);
            var first = registry.Create();
            var second = registry.Create();
            registry.TryGet(first.Session.SessionId, out _);

            var third = registry.Create();

            Assert.AreEqual(2, registry.Count);
            Assert.IsTrue(registry.TryGet(first.Session.SessionId, out _));
            Assert.IsFalse(registry.TryGet(second.Session.SessionId, out _));
            Assert.IsTrue(registry.TryGet(third.Session.SessionId, out _));
        }

        [Test]
        public void Restore_KeepsIdAndMarksSessionReady()
        {
            var registry = new McpSessionRegistry();

            var router = registry.Restore("persisted-id");

            Assert.AreEqual("persisted-id", router.Session.SessionId);
            Assert.IsTrue(router.Session.IsReady);
            CollectionAssert.AreEquivalent(new[] { "persisted-id" }, registry.SnapshotIds());
        }

        [Test]
        public void Clear_RemovesAllSessions()
        {
            var registry = new McpSessionRegistry();
            registry.Create();
            registry.Create();

            registry.Clear();

            Assert.AreEqual(0, registry.Count);
        }
    }
}
