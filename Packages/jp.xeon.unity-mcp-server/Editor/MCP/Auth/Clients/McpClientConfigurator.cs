using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Auth.Clients
{
    /// <summary>
    /// メニューで選んだクライアントの設定ファイルを書き、ポートやトークンが変われば起動時に更新する。
    /// </summary>
    public static class McpClientConfigurator
    {
        private const string Menu = "Tools/Setup MCP Client/";
        private const string RecordPath = "UserSettings/UnityMcpClients.txt";

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        [MenuItem(Menu + "Cursor")]
        public static void SetupCursor()
        {
            Setup(McpClientProfile.Cursor);
        }

        [MenuItem(Menu + "Codex")]
        public static void SetupCodex()
        {
            Setup(McpClientProfile.Codex);
        }

        [MenuItem(Menu + "Gemini CLI")]
        public static void SetupGeminiCli()
        {
            Setup(McpClientProfile.GeminiCli);
        }

        [MenuItem(Menu + "Antigravity CLI")]
        public static void SetupAntigravity()
        {
            Setup(McpClientProfile.Antigravity);
        }

        [MenuItem(Menu + "Devin")]
        public static void SetupDevin()
        {
            Setup(McpClientProfile.Devin);
        }

        /// <summary>
        /// 以前に設定したクライアントの内容を最新にする。ファイルを消したクライアントは対象から外す。
        /// </summary>
        public static void SyncConfigured()
        {
            var ids = LoadIds();
            foreach (var profile in McpClientProfile.All.Where(profile => ids.Contains(profile.Id)))
            {
                if (!File.Exists(FullPath(profile)))
                {
                    ids.Remove(profile.Id);
                    SaveIds(ids);
                    continue;
                }

                TryWrite(profile);
            }
        }

        private static void Setup(McpClientProfile profile)
        {
            if (!McpServer.IsRunning)
            {
                Debug.LogWarning("[MCP] Server is not running; client was not configured.");
                return;
            }

            if (!TryWrite(profile))
            {
                return;
            }

            var ids = LoadIds();
            ids.Add(profile.Id);
            SaveIds(ids);
            Debug.Log($"[MCP] Wrote '{profile.RelativePath}'. Open the client in {ProjectRoot} and reconnect.");
        }

        private static bool TryWrite(McpClientProfile profile)
        {
            try
            {
                Write(profile);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Could not write '{profile.RelativePath}': {e.Message}");
                return false;
            }
        }

        private static void Write(McpClientProfile profile)
        {
            var path = FullPath(profile);
            var existing = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            var updated = McpClientConfigWriter.Merge(profile, existing, McpServer.Port, McpServer.AuthToken);
            if (updated == existing)
            {
                return;
            }

            GitExclusion.Ensure(ProjectRoot, profile.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, updated);
        }

        private static string FullPath(McpClientProfile profile)
        {
            return Path.Combine(ProjectRoot, profile.RelativePath);
        }

        private static HashSet<string> LoadIds()
        {
            var path = Path.Combine(ProjectRoot, RecordPath);
            return File.Exists(path) ? new HashSet<string>(File.ReadAllLines(path)) : new HashSet<string>();
        }

        private static void SaveIds(HashSet<string> ids)
        {
            var path = Path.Combine(ProjectRoot, RecordPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, ids);
        }
    }
}
