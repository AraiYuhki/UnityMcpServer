using NUnit.Framework;

namespace UnityMcp.Tests
{
    public class McpListenerFactoryTests
    {
        [Test]
        public void FallsBackToAnotherPortWhenPreferredIsInUse()
        {
            Assert.IsTrue(McpPortSelector.TryPickAvailablePort(out var preferred));
            var first = McpListenerFactory.Start(preferred, out var firstPort);
            try
            {
                var second = McpListenerFactory.Start(preferred, out var secondPort);
                second.Close();

                Assert.AreEqual(preferred, firstPort);
                Assert.AreNotEqual(preferred, secondPort);
            }
            finally
            {
                first.Close();
            }
        }
    }
}
