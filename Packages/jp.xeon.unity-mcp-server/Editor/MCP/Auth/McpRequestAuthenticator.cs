using System;
using System.Security.Cryptography;
using System.Text;

namespace UnityMcp.Auth
{
    /// <summary>
    /// リクエストヘッダーだけで認可結果を判定する純粋ロジック。
    /// ブラウザ経由（Origin）、DNS rebinding（Host）、トークン不一致の順に拒否する。
    /// </summary>
    public static class McpRequestAuthenticator
    {
        private const string BearerPrefix = "Bearer ";

        public enum Result
        {
            Allowed,
            BrowserOrigin,
            InvalidHost,
            Unauthorized
        }

        public static Result Evaluate(string origin, string host, string authorization, string expectedToken)
        {
            if (!string.IsNullOrEmpty(origin))
            {
                return Result.BrowserOrigin;
            }

            if (!IsLoopbackHost(host))
            {
                return Result.InvalidHost;
            }

            return HasValidToken(authorization, expectedToken) ? Result.Allowed : Result.Unauthorized;
        }

        /// <summary>
        /// Host ヘッダーのホスト部がループバックか判定する。ポートは問わない。
        /// 攻撃者ドメインが 127.0.0.1 へ名前解決される DNS rebinding を弾くために使う。
        /// </summary>
        public static bool IsLoopbackHost(string host)
        {
            if (string.IsNullOrEmpty(host))
            {
                return false;
            }

            var name = ExtractHostName(host);
            return name.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                   || name == "127.0.0.1"
                   || name == "[::1]";
        }

        private static string ExtractHostName(string host)
        {
            if (host.StartsWith("[", StringComparison.Ordinal))
            {
                var end = host.IndexOf(']');
                return end < 0 ? host : host.Substring(0, end + 1);
            }

            var colon = host.IndexOf(':');
            return colon < 0 ? host : host.Substring(0, colon);
        }

        /// <summary>
        /// トークンの比較。固定長ハッシュ同士を比較し、長さや一致位置が処理時間に出ないようにする。
        /// </summary>
        public static bool HasValidToken(string authorization, string expectedToken)
        {
            if (string.IsNullOrEmpty(expectedToken)
                || string.IsNullOrEmpty(authorization)
                || !authorization.StartsWith(BearerPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var supplied = authorization.Substring(BearerPrefix.Length);
            if (supplied.Length == 0)
            {
                return false;
            }

            return FixedTimeEquals(Hash(supplied), Hash(expectedToken));
        }

        private static byte[] Hash(string value)
        {
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            var difference = 0;
            for (var i = 0; i < a.Length; i++)
            {
                difference |= a[i] ^ b[i];
            }

            return difference == 0;
        }
    }
}
