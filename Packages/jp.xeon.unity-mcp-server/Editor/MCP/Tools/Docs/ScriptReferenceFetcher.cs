using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace UnityMcp.Tools.Docs
{
    /// <summary>
    /// Unity のスクリプトリファレンスを、この Editor のバージョンの Markdown で取得する。
    /// docs.unity.com はページの URL に .md を付けると Markdown を返す。
    /// </summary>
    internal static class ScriptReferenceFetcher
    {
        private const string Root = "https://docs.unity.com/en-us/engine/";
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        /// <summary>Unity の型でなければ null</summary>
        public static string PageUrl(Type type, string member, string unityVersion)
        {
            var assembly = type.Assembly.GetName().Name;
            var isUnity = assembly.StartsWith("UnityEngine", StringComparison.Ordinal) ||
                          assembly.StartsWith("UnityEditor", StringComparison.Ordinal);
            if (!isUnity || type.Namespace == null)
            {
                return null;
            }

            var version = Regex.Match(unityVersion, @"^\d+\.\d+").Value;
            var path = type.Namespace.ToLowerInvariant().Replace('.', '/') + "/" + type.Name.ToLowerInvariant();
            if (member != null)
            {
                path += "/" + member.ToLowerInvariant();
            }

            return $"{Root}{version}/script-reference/{path}";
        }

        /// <summary>
        /// 本文を最大 maxChars 文字で返す。見つからなければ null。
        /// メインスレッドで結果を待たれても止まらないよう、続きをメインスレッドに戻さない
        /// </summary>
        public static async Task<string> Fetch(string pageUrl, int maxChars)
        {
            using (var response = await Http.GetAsync(pageUrl + ".md").ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var text = StripFrontMatter(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                return text.Length <= maxChars ? text : text.Substring(0, maxChars) + "\n…(truncated)";
            }
        }

        private static string StripFrontMatter(string markdown)
        {
            var text = markdown.TrimStart();
            if (!text.StartsWith("---", StringComparison.Ordinal))
            {
                return text;
            }

            var end = text.IndexOf("\n---", 3, StringComparison.Ordinal);
            return end < 0 ? text : text.Substring(end + 4).TrimStart();
        }
    }
}
