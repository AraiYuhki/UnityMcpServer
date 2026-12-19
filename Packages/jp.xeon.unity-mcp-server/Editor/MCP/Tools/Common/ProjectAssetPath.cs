using System;
using System.Collections.Generic;

namespace UnityMcp.Tools
{
    /// <summary>
    /// ツールが受け取ったアセットパスが、プロジェクトの Assets/ または Packages/ の中に収まることを検証する。
    /// 先頭一致だけでは 'Assets/../../x.cs' のようなパスで外へ抜けられるため、'..' を解決してから判定する。
    /// Unityの Path.GetFullPath はパッケージの仮想パスを実体の場所へ置き換えるため、文字列だけで判定する。
    /// </summary>
    public static class ProjectAssetPath
    {
        private static readonly string[] AssetsOnly = { "Assets" };
        private static readonly string[] AssetsAndPackages = { "Assets", "Packages" };
        private static readonly char[] Separators = { '/', '\\' };

        /// <summary>
        /// パスが許可されたフォルダの中を指していなければ例外を投げる。
        /// </summary>
        public static void Require(string path, string argumentName, bool allowPackages = true)
        {
            var roots = allowPackages ? AssetsAndPackages : AssetsOnly;
            var normalized = Normalize(path);
            foreach (var root in roots)
            {
                if (normalized.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            throw new InvalidOperationException(
                $"{argumentName} must be a path inside '{string.Join("/' or '", roots)}/': '{path}'");
        }

        /// <summary>
        /// '.' と '..' を解決したパスを返す。プロジェクトの外へ出る指定などは空文字になる。
        /// </summary>
        private static string Normalize(string path)
        {
            var segments = new List<string>();
            foreach (var segment in path.Split(Separators))
            {
                if (!TryAppend(segments, segment))
                {
                    return string.Empty;
                }
            }

            return string.Join("/", segments);
        }

        private static bool TryAppend(List<string> segments, string segment)
        {
            if (segment == "..")
            {
                return TryRemoveLast(segments);
            }

            if (segment == "." || segment.Length == 0)
            {
                return true;
            }

            // Windowsは末尾の空白やドットを無視するため、'.. ' のような指定が '..' として扱われうる
            if (segment.EndsWith(" ", StringComparison.Ordinal) || segment.EndsWith(".", StringComparison.Ordinal))
            {
                return false;
            }

            segments.Add(segment);
            return true;
        }

        private static bool TryRemoveLast(List<string> segments)
        {
            if (segments.Count == 0)
            {
                return false;
            }

            segments.RemoveAt(segments.Count - 1);
            return true;
        }
    }
}
