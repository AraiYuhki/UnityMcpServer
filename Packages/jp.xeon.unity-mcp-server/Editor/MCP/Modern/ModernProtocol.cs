using System;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityMcp.JsonRpc;

namespace UnityMcp.Modern
{
    /// <summary>
    /// MCP 2026-07-28（initialize とセッションを持たない方式）の判別と入力検査。
    /// これより前の方式は McpMethodRouter が従来どおり処理する。
    /// </summary>
    public static class ModernProtocol
    {
        public const string Version = "2026-07-28";
        public const string DiscoverMethod = "server/discover";

        private const string VersionMetaKey = "io.modelcontextprotocol/protocolVersion";
        private const string Base64Prefix = "=?base64?";
        private const string Base64Suffix = "?=";

        /// <summary>
        /// この方式のリクエストか。版数を params._meta で自己申告するのがこの方式の特徴。
        /// </summary>
        public static bool IsModern(JsonRpcRequest request)
        {
            return request.Method == DiscoverMethod || ReadVersion(request) != null;
        }

        /// <summary>
        /// 版数とヘッダーを検査する。問題があればエラーを、無ければnullを返す。
        /// </summary>
        /// <param name="request">JSON-RPCリクエスト</param>
        /// <param name="versionHeader">MCP-Protocol-Version ヘッダー</param>
        /// <param name="methodHeader">Mcp-Method ヘッダー</param>
        /// <param name="nameHeader">Mcp-Name ヘッダー</param>
        public static JsonRpcError Validate(
            JsonRpcRequest request, string versionHeader, string methodHeader, string nameHeader)
        {
            var version = ReadVersion(request);
            if (version != Version)
            {
                return new JsonRpcError
                {
                    Code = JsonRpcErrorCodes.UnsupportedProtocolVersion,
                    Message = $"Unsupported protocol version: '{version}'",
                    Data = new { supported = new[] { Version }, requested = version }
                };
            }

            if (versionHeader != version)
            {
                return Mismatch("MCP-Protocol-Version");
            }

            if (methodHeader != request.Method)
            {
                return Mismatch("Mcp-Method");
            }

            if (request.Method == "tools/call" && Decode(nameHeader) != request.Params?.Value<string>("name"))
            {
                return Mismatch("Mcp-Name");
            }

            return null;
        }

        private static string ReadVersion(JsonRpcRequest request)
        {
            var meta = request.Params?["_meta"] as JObject;
            return meta?.Value<string>(VersionMetaKey);
        }

        private static JsonRpcError Mismatch(string header)
        {
            return new JsonRpcError
            {
                Code = JsonRpcErrorCodes.HeaderMismatch,
                Message = $"Header mismatch: '{header}' is missing or does not match the request body."
            };
        }

        /// <summary>
        /// ヘッダーに載せられない文字を含む値は '=?base64?...?=' 形式で送られる
        /// </summary>
        private static string Decode(string value)
        {
            if (value == null || !value.StartsWith(Base64Prefix, StringComparison.Ordinal)
                              || !value.EndsWith(Base64Suffix, StringComparison.Ordinal))
            {
                return value;
            }

            var length = value.Length - Base64Prefix.Length - Base64Suffix.Length;
            try
            {
                var bytes = Convert.FromBase64String(value.Substring(Base64Prefix.Length, length));
                return Encoding.UTF8.GetString(bytes);
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
