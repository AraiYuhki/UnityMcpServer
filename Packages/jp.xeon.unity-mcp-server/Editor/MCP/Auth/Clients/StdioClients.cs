using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Auth.Clients
{
    /// <summary>
    /// stdio でつなぐクライアント（Claude Desktop など）の設定。中継プログラムの起動コマンドを書き込む。
    /// </summary>
    public static class StdioClients
    {
        private const string RecordPath = "UserSettings/UnityMcpStdioClients.txt";
        private const string ClaudeDesktopId = "claude-desktop";

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>複数のプロジェクトを登録できるよう、プロジェクト名を含める</summary>
        public static string ServerName => "unity-" + Regex.Replace(Application.productName.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

        [MenuItem("Tools/Setup MCP Client/Claude Desktop")]
        public static void SetupClaudeDesktop()
        {
            if (TryWriteClaudeDesktop())
            {
                File.WriteAllText(Path.Combine(ProjectRoot, RecordPath), ClaudeDesktopId);
                Debug.Log($"[MCP] Added '{ServerName}' to {ClaudeDesktopConfigPath()}. Restart Claude Desktop.");
            }
        }

        [MenuItem("Tools/Copy MCP Client Config (stdio)")]
        public static void CopyStdioConfig()
        {
            EditorGUIUtility.systemCopyBuffer = StdioBridge.ConfigJson(ServerName);
            Debug.Log("[MCP] Copied a stdio config. It starts a bridge with the .NET runtime bundled with this Unity Editor.");
        }

        /// <summary>Editor の場所が変わっても動くよう、設定済みなら起動時に書き直す</summary>
        public static void SyncConfigured()
        {
            var record = Path.Combine(ProjectRoot, RecordPath);
            if (File.Exists(record) && File.ReadAllText(record).Contains(ClaudeDesktopId))
            {
                TryWriteClaudeDesktop();
                return;
            }

            if (StdioBridge.IsBuilt)
            {
                TryRebuild();
            }
        }

        // 設定をコピーして使っているクライアントのために、パッケージを更新したら中継プログラムも作り直す
        private static void TryRebuild()
        {
            try
            {
                StdioBridge.Prepare();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Could not rebuild the stdio bridge: {e.Message}");
            }
        }

        /// <summary>既存の設定を残したまま、このプロジェクトの項目だけを書き換える</summary>
        public static string Merge(string existing, string serverName, string command, string[] args)
        {
            var root = string.IsNullOrWhiteSpace(existing) ? new JObject() : JObject.Parse(existing);
            if (root["mcpServers"] is not JObject servers)
            {
                servers = new JObject();
                root["mcpServers"] = servers;
            }

            servers[serverName] = new JObject
            {
                ["command"] = command,
                ["args"] = new JArray(args.Cast<object>().ToArray())
            };
            return root.ToString();
        }

        private static bool TryWriteClaudeDesktop()
        {
            try
            {
                var path = ClaudeDesktopConfigPath();
                var (command, args) = StdioBridge.Prepare();
                var existing = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
                var updated = Merge(existing, ServerName, command, args);
                if (updated != existing)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path, updated);
                }

                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Could not configure Claude Desktop: {e.Message}");
                return false;
            }
        }

        private static string ClaudeDesktopConfigPath()
        {
            if (Application.platform == RuntimePlatform.OSXEditor)
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
                return Path.Combine(home, "Library", "Application Support", "Claude", "claude_desktop_config.json");
            }

            const string FileName = "claude_desktop_config.json";
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // Microsoft Store 版の新しい版は、データを %LOCALAPPDATA%\Claude-Data\<パッケージ名> に置く
            var data = Path.Combine(local, "Claude-Data");
            var moved = Directory.Exists(data) ? Directory.GetDirectories(data, "claude_*").FirstOrDefault() : null;
            if (moved != null)
            {
                return Path.Combine(moved, FileName);
            }

            // それより前の Store 版は AppData を仮想化しているため、パッケージのフォルダに書く
            var packages = Path.Combine(local, "Packages");
            var store = Directory.Exists(packages) ? Directory.GetDirectories(packages, "Claude_*").FirstOrDefault() : null;
            var roaming = store != null
                ? Path.Combine(store, "LocalCache", "Roaming")
                : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(roaming, "Claude", FileName);
        }
    }
}
