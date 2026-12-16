using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace UnityMcp.Auth
{
    /// <summary>
    /// プロジェクト単位の認証トークンを生成・永続化する。
    /// 保存先は git 管理外の UserSettings。再起動してもクライアント設定が無効にならないよう固定値とする。
    /// Application.dataPath を使うためメインスレッドからのみ呼ぶこと。
    /// </summary>
    public static class McpAuthToken
    {
        private const string FileName = "UnityMcpAuthToken";
        private const int TokenByteLength = 32;
        private const int MinimumTokenLength = 43;

        /// <summary>
        /// 保存済みトークンを返す。無い・不正な場合は新規生成して保存する。
        /// </summary>
        public static string LoadOrCreate()
        {
            var path = GetFilePath();
            var existing = TryRead(path);
            if (IsValid(existing))
            {
                return existing;
            }

            var token = Generate();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, token);
            return token;
        }

        /// <summary>
        /// 暗号論的乱数から URL セーフな Base64 トークンを生成する。
        /// </summary>
        public static string Generate()
        {
            var bytes = new byte[TokenByteLength];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        /// <summary>
        /// 長さと文字種を検査する。ヘッダーやコマンドラインへそのまま載せても安全な文字だけを許可する。
        /// </summary>
        public static bool IsValid(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length < MinimumTokenLength)
            {
                return false;
            }

            foreach (var c in token)
            {
                if (!IsTokenChar(c))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsTokenChar(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
        }

        private static string TryRead(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        private static string GetFilePath()
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, "UserSettings", FileName);
        }
    }
}
