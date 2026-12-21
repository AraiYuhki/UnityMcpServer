using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace UnityMcp.Tools.Script
{
    /// <summary>
    /// スクリプトの読み書きと、内容のハッシュ。
    /// </summary>
    public static class ScriptText
    {
        public static string Read(string assetPath)
        {
            return File.Exists(assetPath)
                ? File.ReadAllText(assetPath)
                : throw new InvalidOperationException($"File not found: '{assetPath}'");
        }

        /// <summary>先頭16文字の SHA-256。読んだ後に他から変更されていないかの確認に使う</summary>
        public static string Hash(string content)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(content));
                return BitConverter.ToString(bytes).Replace("-", string.Empty).Substring(0, 16).ToLowerInvariant();
            }
        }

        /// <summary>ファイルの改行コードに合わせる</summary>
        public static string MatchLineEndings(string text, string fileContent)
        {
            var normalized = text.Replace("\r\n", "\n");
            return fileContent.Contains("\r\n") ? normalized.Replace("\n", "\r\n") : normalized;
        }
    }
}
