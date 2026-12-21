using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityMcp.Tools.Asset;

namespace UnityMcp.Tools.Script
{
    /// <summary>
    /// スクリプトの一部を置き換える。既定ではコンパイルを確かめてから保存し、エラーがあれば保存しない。
    /// </summary>
    public class EditScript : IMcpTool
    {
        public string Name => "edit_script";

        public string Description =>
            "Replace exact text in a script. Each oldText must match once (or set replaceAll). By default the result is " +
            "compiled first and not saved if it has errors. Pass expectedHash from read_script to refuse edits on a changed file.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\"}," +
            "\"edits\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{" +
            "\"oldText\":{\"type\":\"string\"},\"newText\":{\"type\":\"string\"},\"replaceAll\":{\"type\":\"boolean\"}}," +
            "\"required\":[\"oldText\",\"newText\"]}}," +
            "\"expectedHash\":{\"type\":\"string\"}," +
            "\"validate\":{\"type\":\"boolean\",\"default\":true}" +
            "},\"required\":[\"path\",\"edits\"]}";

        public Task<object> Execute(string args)
        {
            var p = JsonConvert.DeserializeObject<EditScriptArgs>(args ?? "{}") ?? new EditScriptArgs();
            ProjectAssetPath.Require(p.Path ?? string.Empty, "path", allowPackages: false);
            var original = ScriptText.Read(p.Path);
            if (!string.IsNullOrEmpty(p.ExpectedHash) && p.ExpectedHash != ScriptText.Hash(original))
            {
                throw new InvalidOperationException("The file changed since it was read. Read it again.");
            }

            var edited = Apply(original, p.Edits ?? new List<ScriptEdit>());
            if (p.Validate)
            {
                var check = ScriptCheck.Check(p.Path, edited);
                if (!check.Passed)
                {
                    return Task.FromResult<object>(new { saved = false, validation = ValidateScript.Report(check) });
                }
            }

            File.WriteAllText(p.Path, edited, new UTF8Encoding(original.StartsWith("\uFEFF")));
            AssetDatabase.ImportAsset(p.Path);
            return Task.FromResult<object>(new
            {
                saved = true,
                hash = ScriptText.Hash(edited),
                message = "Saved. Unity recompiles; call verify_changes or compile_and_wait."
            });
        }

        /// <summary>置き換えを順に当てる。該当しない・複数該当する場合は失敗する。</summary>
        public static string Apply(string content, IReadOnlyList<ScriptEdit> edits)
        {
            if (edits.Count == 0)
            {
                throw new InvalidOperationException("edits is empty.");
            }

            foreach (var edit in edits)
            {
                content = ApplyOne(content, edit);
            }

            return content;
        }

        private static string ApplyOne(string content, ScriptEdit edit)
        {
            var oldText = ScriptText.MatchLineEndings(edit.OldText ?? string.Empty, content);
            var newText = ScriptText.MatchLineEndings(edit.NewText ?? string.Empty, content);
            var count = Count(content, oldText);
            if (count == 0 || (count > 1 && !edit.ReplaceAll))
            {
                var problem = count == 0 ? "was not found" : $"matches {count} times; add context or set replaceAll";
                throw new InvalidOperationException($"oldText {problem}: {Preview(edit.OldText)}");
            }

            return content.Replace(oldText, newText);
        }

        private static int Count(string content, string text)
        {
            if (text.Length == 0)
            {
                return 0;
            }

            var count = 0;
            for (var index = content.IndexOf(text, StringComparison.Ordinal); index >= 0;
                 index = content.IndexOf(text, index + text.Length, StringComparison.Ordinal))
            {
                count++;
            }

            return count;
        }

        private static string Preview(string text)
        {
            var line = (text ?? string.Empty).Split('\n')[0].Trim();
            return line.Length > 80 ? line.Substring(0, 80) + "..." : line;
        }
    }

    public class ScriptEdit
    {
        [JsonProperty("oldText")]
        public string OldText { get; set; }

        [JsonProperty("newText")]
        public string NewText { get; set; }

        [JsonProperty("replaceAll")]
        public bool ReplaceAll { get; set; }
    }

    internal class EditScriptArgs
    {
        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("edits")]
        public List<ScriptEdit> Edits { get; set; }

        [JsonProperty("expectedHash")]
        public string ExpectedHash { get; set; }

        [JsonProperty("validate")]
        public bool Validate { get; set; } = true;
    }
}
