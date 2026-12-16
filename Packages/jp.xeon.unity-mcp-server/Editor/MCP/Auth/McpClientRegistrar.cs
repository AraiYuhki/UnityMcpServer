using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace UnityMcp.Auth
{
    /// <summary>
    /// MCPクライアント（Claude Code）へ、認証ヘッダー付きの接続設定を自動登録する。
    /// トークンは git 管理下の .mcp.json ではなく、Claude Code の local スコープ（~/.claude.json）にだけ保存される。
    /// </summary>
    public static class McpClientRegistrar
    {
        private const string ServerName = "unity-mcp";
        private const string PrefsKeyPrefix = "UnityMcp.RegisteredFingerprint.";
        private const int ProcessTimeoutMilliseconds = 20000;
        private const int QuitTimeoutMilliseconds = 5000;

        [MenuItem("Tools/Register MCP Client (Claude Code)")]
        public static void RegisterNow()
        {
            Register(true);
        }

        [MenuItem("Tools/Unregister MCP Client (Claude Code)")]
        public static void UnregisterNow()
        {
            Unregister(ProcessTimeoutMilliseconds);
        }

        /// <summary>
        /// Editor 終了時に呼ばれ、このパッケージが登録した接続設定を解除する。
        /// 終了を長く止めないよう待機は短くする。強制終了・クラッシュでは呼ばれないが、
        /// ポートとトークンは固定なので設定が残っても次回起動でそのまま使える。
        /// </summary>
        public static void UnregisterOnQuit()
        {
            Unregister(QuitTimeoutMilliseconds);
        }

        [MenuItem("Tools/Copy MCP Client Config")]
        public static void CopyClientConfig()
        {
            if (!McpServer.IsRunning)
            {
                Debug.LogWarning("[MCP] Server is not running; nothing to copy.");
                return;
            }

            UnityEngine.GUIUtility.systemCopyBuffer = BuildClientConfigJson(McpServer.Port, McpServer.AuthToken);
            Debug.Log("[MCP] Client config (contains the auth token) copied to the clipboard. Do not commit it.");
        }

        /// <summary>
        /// ポートかトークンが前回登録時から変わっていれば再登録する。
        /// サーバー起動直後に McpServer から呼ばれる（InitializeOnLoad の実行順に依存しないため）。
        /// </summary>
        public static void RegisterIfChanged()
        {
            Register(false);
        }

        public static string BuildClientConfigJson(int port, string token)
        {
            var server = new JObject
            {
                ["type"] = "http",
                ["url"] = $"http://localhost:{port}/mcp/",
                ["headers"] = new JObject { ["Authorization"] = $"Bearer {token}" }
            };
            return new JObject { ["mcpServers"] = new JObject { [ServerName] = server } }.ToString();
        }

        private static void Unregister(int timeoutMilliseconds)
        {
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            var prefsKey = PrefsKeyPrefix + Hash(projectRoot);

            // 自分が登録した記録が無ければ、ユーザーが手動で入れた同名の設定を消さないよう何もしない
            if (!EditorPrefs.HasKey(prefsKey))
            {
                return;
            }

            try
            {
                Run(projectRoot, $"mcp remove {ServerName} --scope local", timeoutMilliseconds);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Could not unregister '{ServerName}': {e.Message}");
            }

            // 記録を消さないと、次回起動で「変更なし」と判断されて再登録されない
            EditorPrefs.DeleteKey(prefsKey);
        }

        private static void Register(bool force)
        {
            Debug.Log($"[MCP] Client registration check (force={force}, running={McpServer.IsRunning}).");
            if (!McpServer.IsRunning)
            {
                return;
            }

            var port = McpServer.Port;
            var token = McpServer.AuthToken;
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            var prefsKey = PrefsKeyPrefix + Hash(projectRoot);
            var fingerprint = $"{port}:{Hash(token)}";

            if (!force && EditorPrefs.GetString(prefsKey, "") == fingerprint)
            {
                return;
            }

            // 失敗時に毎回リトライしないよう、結果に関わらず先に記録する。手動再登録はメニューから行う
            EditorPrefs.SetString(prefsKey, fingerprint);
            Task.Run(() => RunRegistration(projectRoot, port, token));
        }

        private static void RunRegistration(string projectRoot, int port, string token)
        {
            try
            {
                Run(projectRoot, $"mcp remove {ServerName} --scope local", ProcessTimeoutMilliseconds);
                var url = $"http://localhost:{port}/mcp/";
                var add = $"mcp add --transport http --scope local {ServerName} {url} --header \"Authorization: Bearer {token}\"";
                var exitCode = Run(projectRoot, add, ProcessTimeoutMilliseconds);
                LogResult(exitCode, port);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Auto registration skipped: {e.Message}. Use Tools/Copy MCP Client Config to set up manually.");
            }
        }

        private static void LogResult(int exitCode, int port)
        {
            if (exitCode == 0)
            {
                Debug.Log($"[MCP] Registered '{ServerName}' to Claude Code (local scope, port {port}). Reconnect with /mcp.");
                return;
            }

            Debug.LogWarning($"[MCP] 'claude mcp add' exited with code {exitCode}. Use Tools/Copy MCP Client Config to set up manually.");
        }

        /// <summary>
        /// claude CLI を作業ディレクトリ付きで実行する。local スコープはディレクトリ単位で保存されるため、
        /// 必ずプロジェクトルートで実行する。
        /// </summary>
        private static int Run(string workingDirectory, string arguments, int timeoutMilliseconds)
        {
            try
            {
                return Execute(workingDirectory, "claude", arguments, timeoutMilliseconds);
            }
            catch (Win32Exception) when (UnityEngine.Application.platform == UnityEngine.RuntimePlatform.WindowsEditor)
            {
                // claude が .cmd シムの場合は直接起動できないため cmd 経由で再試行する
                return Execute(workingDirectory, "cmd.exe", $"/d /s /c \"claude {arguments}\"", timeoutMilliseconds);
            }
        }

        private static int Execute(string workingDirectory, string fileName, string arguments, int timeoutMilliseconds)
        {
            var info = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (var process = Process.Start(info))
            {
                // 出力を読み捨てないとバッファが詰まって待ち続けることがある
                process.OutputDataReceived += (_, __) => { };
                process.ErrorDataReceived += (_, __) => { };
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                if (!process.WaitForExit(timeoutMilliseconds))
                {
                    process.Kill();
                    throw new TimeoutException("claude CLI did not finish in time");
                }

                return process.ExitCode;
            }
        }

        private static string Hash(string value)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                return BitConverter.ToString(bytes, 0, 8).Replace("-", "");
            }
        }
    }
}
