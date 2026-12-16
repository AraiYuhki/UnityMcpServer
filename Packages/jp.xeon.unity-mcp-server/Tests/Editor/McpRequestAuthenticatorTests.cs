using NUnit.Framework;
using UnityMcp.Auth;

namespace UnityMcp.Tests
{
    /// <summary>
    /// リクエスト認可（Origin / Host / Bearer トークン）とトークン生成のテスト
    /// </summary>
    public class McpRequestAuthenticatorTests
    {
        private const string Token = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOP-_";

        [Test]
        public void Evaluate_ValidRequest_IsAllowed()
        {
            var result = McpRequestAuthenticator.Evaluate(null, "localhost:7000", "Bearer " + Token, Token);

            Assert.AreEqual(McpRequestAuthenticator.Result.Allowed, result);
        }

        [Test]
        public void Evaluate_MissingAuthorization_IsUnauthorized()
        {
            var result = McpRequestAuthenticator.Evaluate(null, "localhost:7000", null, Token);

            Assert.AreEqual(McpRequestAuthenticator.Result.Unauthorized, result);
        }

        [TestCase("Bearer wrong")]
        [TestCase("Bearer ")]
        [TestCase("Basic abc")]
        [TestCase("bearer " + Token)]
        public void Evaluate_InvalidAuthorization_IsUnauthorized(string authorization)
        {
            var result = McpRequestAuthenticator.Evaluate(null, "127.0.0.1:7000", authorization, Token);

            Assert.AreEqual(McpRequestAuthenticator.Result.Unauthorized, result);
        }

        [Test]
        public void Evaluate_OriginHeader_IsRejectedEvenWithValidToken()
        {
            var result = McpRequestAuthenticator.Evaluate("https://evil.example", "localhost:7000", "Bearer " + Token, Token);

            Assert.AreEqual(McpRequestAuthenticator.Result.BrowserOrigin, result);
        }

        [TestCase("evil.example:7000")]
        [TestCase("localhost.evil.example")]
        [TestCase("")]
        [TestCase(null)]
        public void Evaluate_NonLoopbackHost_IsRejected(string host)
        {
            var result = McpRequestAuthenticator.Evaluate(null, host, "Bearer " + Token, Token);

            Assert.AreEqual(McpRequestAuthenticator.Result.InvalidHost, result);
        }

        [TestCase("localhost")]
        [TestCase("LOCALHOST:7000")]
        [TestCase("127.0.0.1:7000")]
        [TestCase("[::1]:7000")]
        public void IsLoopbackHost_Loopback_ReturnsTrue(string host)
        {
            Assert.IsTrue(McpRequestAuthenticator.IsLoopbackHost(host));
        }

        [Test]
        public void HasValidToken_EmptyExpectedToken_IsAlwaysFalse()
        {
            Assert.IsFalse(McpRequestAuthenticator.HasValidToken("Bearer x", ""));
        }

        [Test]
        public void Generate_ReturnsValidAndUniqueTokens()
        {
            var first = McpAuthToken.Generate();
            var second = McpAuthToken.Generate();

            Assert.IsTrue(McpAuthToken.IsValid(first));
            Assert.AreNotEqual(first, second);
        }

        [TestCase(null)]
        [TestCase("short")]
        [TestCase("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOP+/=")]
        public void IsValid_BadToken_ReturnsFalse(string token)
        {
            Assert.IsFalse(McpAuthToken.IsValid(token));
        }
    }
}
