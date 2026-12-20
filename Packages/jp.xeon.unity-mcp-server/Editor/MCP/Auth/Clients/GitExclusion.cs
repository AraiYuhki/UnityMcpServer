using System;
using System.Diagnostics;
using System.IO;

namespace UnityMcp.Auth.Clients
{
    /// <summary>
    /// トークンを含むファイルがコミットされないようにする。
    /// </summary>
    public static class GitExclusion
    {
        private const int TimeoutMilliseconds = 10000;

        /// <summary>
        /// 追跡中のファイルなら例外を投げる。未追跡で除外されていなければ .git/info/exclude に追加する。
        /// git の管理下でなければ何もしない。
        /// </summary>
        public static void Ensure(string projectRoot, string relativePath)
        {
            if (!IsInsideRepository(projectRoot))
            {
                return;
            }

            if (Git(projectRoot, $"ls-files --error-unmatch -- \"{relativePath}\"", out _) == 0)
            {
                throw new InvalidOperationException(
                    $"'{relativePath}' is tracked by git, so the token would be committed. Untrack it first.");
            }

            if (Git(projectRoot, $"check-ignore -q -- \"{relativePath}\"", out _) == 0)
            {
                return;
            }

            AppendExclude(projectRoot, relativePath);
        }

        private static bool IsInsideRepository(string directory)
        {
            for (var current = new DirectoryInfo(directory); current != null; current = current.Parent)
            {
                var marker = Path.Combine(current.FullName, ".git");
                if (Directory.Exists(marker) || File.Exists(marker))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AppendExclude(string projectRoot, string relativePath)
        {
            // exclude のパターンはリポジトリのルート基準なので、プロジェクトまでの位置を足す
            if (Git(projectRoot, "rev-parse --show-prefix", out var prefix) != 0 ||
                Git(projectRoot, "rev-parse --git-path info/exclude", out var excludePath) != 0)
            {
                throw new InvalidOperationException($"Could not exclude '{relativePath}' from git.");
            }

            var file = Path.GetFullPath(Path.Combine(projectRoot, excludePath));
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.AppendAllText(file, $"\n/{prefix}{relativePath}\n");
            UnityEngine.Debug.Log($"[MCP] Added '{relativePath}' to .git/info/exclude because it contains the auth token.");
        }

        private static int Git(string workingDirectory, string arguments, out string output)
        {
            var info = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(info);
            process.ErrorDataReceived += (_, __) => { };
            process.BeginErrorReadLine();
            output = process.StandardOutput.ReadToEnd().Trim();
            if (!process.WaitForExit(TimeoutMilliseconds))
            {
                process.Kill();
                throw new TimeoutException("git did not finish in time");
            }

            return process.ExitCode;
        }
    }
}
