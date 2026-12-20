using System.Collections.Generic;

namespace UnityMcp.Auth.Clients
{
    /// <summary>
    /// プロジェクト単位の設定ファイルを持つMCPクライアントの、書き込み先と形式。
    /// </summary>
    public sealed class McpClientProfile
    {
        public string Id { get; }

        /// <summary>プロジェクトルートからの相対パス</summary>
        public string RelativePath { get; }

        /// <summary>接続先URLのキー。TOMLの場合はnull。</summary>
        public string UrlKey { get; }

        /// <summary>接続方式の指定が必要なクライアント向けの "transport" の値。不要ならnull。</summary>
        public string Transport { get; }

        public bool IsToml => UrlKey == null;

        private McpClientProfile(string id, string relativePath, string urlKey, string transport = null)
        {
            Id = id;
            RelativePath = relativePath;
            UrlKey = urlKey;
            Transport = transport;
        }

        public static McpClientProfile Cursor { get; } = new("cursor", ".cursor/mcp.json", "url");

        public static McpClientProfile Codex { get; } = new("codex", ".codex/config.toml", null);

        public static McpClientProfile GeminiCli { get; } = new("gemini", ".gemini/settings.json", "httpUrl");

        public static McpClientProfile Antigravity { get; } = new("antigravity", ".agents/mcp_config.json", "serverUrl");

        public static McpClientProfile Devin { get; } = new("devin", ".devin/mcp_config.local.json", "url", "http");

        public static IReadOnlyList<McpClientProfile> All { get; } = new[] { Cursor, Codex, GeminiCli, Antigravity, Devin };
    }
}
