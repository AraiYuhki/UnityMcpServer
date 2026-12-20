using System;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace UnityMcp.Auth.Clients
{
    /// <summary>
    /// 既存の設定ファイルの内容を保ったまま、このサーバーの接続設定を追加・更新する。
    /// </summary>
    public static class McpClientConfigWriter
    {
        private const string ServerName = "unity-mcp";
        private const string BeginMarker = "# unity-mcp: begin (managed by Unity MCP Server)";
        private const string EndMarker = "# unity-mcp: end";

        /// <param name="existing">現在のファイル内容。ファイルが無ければ空文字。</param>
        /// <returns>書き込むべきファイル内容</returns>
        public static string Merge(McpClientProfile profile, string existing, int port, string token)
        {
            var url = $"http://localhost:{port}/mcp/";
            return profile.IsToml ? MergeToml(existing, url, token) : MergeJson(profile, existing, url, token);
        }

        private static string MergeJson(McpClientProfile profile, string existing, string url, string token)
        {
            // 解析できない内容は例外にして、上書きで失われないようにする
            var root = string.IsNullOrWhiteSpace(existing) ? new JObject() : JObject.Parse(existing);
            if (root["mcpServers"] is not JObject servers)
            {
                servers = new JObject();
                root["mcpServers"] = servers;
            }

            var server = new JObject
            {
                [profile.UrlKey] = url,
                ["headers"] = new JObject { ["Authorization"] = $"Bearer {token}" }
            };
            if (profile.Transport != null)
            {
                server["transport"] = profile.Transport;
            }

            servers[ServerName] = server;
            return root.ToString() + "\n";
        }

        private static string MergeToml(string existing, string url, string token)
        {
            var block = $"{BeginMarker}\n[mcp_servers.{ServerName}]\nurl = \"{url}\"\n" +
                        $"http_headers = {{ \"Authorization\" = \"Bearer {token}\" }}\n{EndMarker}\n";
            var managed = new Regex($"{Regex.Escape(BeginMarker)}.*?{Regex.Escape(EndMarker)}\r?\n?", RegexOptions.Singleline);
            var others = managed.Replace(existing, string.Empty);
            if (Regex.IsMatch(others, $@"^\s*\[mcp_servers\.""?{ServerName}""?[\].]", RegexOptions.Multiline))
            {
                throw new InvalidOperationException($"[mcp_servers.{ServerName}] is already defined by hand. Remove it first.");
            }

            if (others.Length > 0 && !others.EndsWith("\n", StringComparison.Ordinal))
            {
                others += "\n";
            }

            return others + block;
        }
    }
}
