using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityMcp.Tools.Code;

namespace UnityMcp.Tools.Script
{
    /// <summary>
    /// スクリプトを、属するアセンブリごと Editor 同梱のコンパイラでコンパイルして、エラーを集める。
    /// ドメインリロードは起きない。ソースジェネレーターは実行しない。
    /// </summary>
    public static class ScriptCheck
    {
        private static readonly Regex DiagnosticLine = new(
            @"^(?<file>.+?)\((?<line>\d+),(?<column>\d+)\): (?<kind>error|warning) (?<code>\w+): (?<message>.*)$",
            RegexOptions.Multiline);

        public static ScriptCheckResult Check(string assetPath, string content)
        {
            var (assembly, ownSources) = FindAssembly(assetPath);
            var directory = Path.Combine(Path.GetTempPath(), "UnityMcpCheck", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var candidate = Path.Combine(directory, Path.GetFileName(assetPath));
                File.WriteAllText(candidate, content, new UTF8Encoding(false));
                var sources = (ownSources ? assembly.sourceFiles : Array.Empty<string>())
                    .Where(source => !SamePath(source, assetPath))
                    .Select(Path.GetFullPath)
                    .Append(candidate);
                var output = new CSharpCompiler(EditorApplication.applicationContentsPath).Diagnose(
                    sources, assembly.allReferences, assembly.defines, assembly.compilerOptions.AllowUnsafeCode);
                return Parse(output, assembly.name, candidate, assetPath);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        // 属するアセンブリにまだスクリプトが無い場合（Assembly-CSharp が空など）は、
        // Editor 用アセンブリの参照を借りて、そのファイルだけをコンパイルする
        private static (UnityEditor.Compilation.Assembly, bool) FindAssembly(string assetPath)
        {
            var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            var name = Path.GetFileNameWithoutExtension(CompilationPipeline.GetAssemblyNameFromScriptPath(assetPath));
            var assembly = assemblies.FirstOrDefault(a => a.sourceFiles.Any(source => SamePath(source, assetPath)))
                           ?? assemblies.FirstOrDefault(a => a.name == name);
            if (assembly != null)
            {
                return (assembly, true);
            }

            var donor = assemblies.FirstOrDefault(a => a.name == "Assembly-CSharp-Editor") ?? assemblies.FirstOrDefault();
            return donor != null
                ? (donor, false)
                : throw new InvalidOperationException($"No assembly compiles '{assetPath}'.");
        }

        private static ScriptCheckResult Parse(string output, string assemblyName, string candidate, string assetPath)
        {
            var root = Path.GetFullPath(".") + Path.DirectorySeparatorChar;
            var diagnostics = DiagnosticLine.Matches(output).Cast<Match>()
                .Select(match => new ScriptDiagnostic(
                    ToAssetPath(match.Groups["file"].Value, candidate, assetPath, root),
                    int.Parse(match.Groups["line"].Value),
                    int.Parse(match.Groups["column"].Value),
                    match.Groups["kind"].Value,
                    match.Groups["code"].Value,
                    match.Groups["message"].Value.Trim()))
                .Distinct()
                .ToList();
            return new ScriptCheckResult(assemblyName, diagnostics);
        }

        private static string ToAssetPath(string file, string candidate, string assetPath, string root)
        {
            if (SamePath(file, candidate))
            {
                return assetPath;
            }

            var full = Path.GetFullPath(file);
            return full.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                ? full.Substring(root.Length).Replace('\\', '/')
                : full;
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class ScriptCheckResult
    {
        public string Assembly { get; }
        public IReadOnlyList<ScriptDiagnostic> Errors { get; }
        public int WarningCount { get; }

        public ScriptCheckResult(string assembly, IReadOnlyList<ScriptDiagnostic> diagnostics)
        {
            Assembly = assembly;
            Errors = diagnostics.Where(d => d.Kind == "error").ToList();
            WarningCount = diagnostics.Count(d => d.Kind == "warning");
        }

        public bool Passed => Errors.Count == 0;
    }

    public sealed class ScriptDiagnostic : IEquatable<ScriptDiagnostic>
    {
        public string File { get; }
        public int Line { get; }
        public int Column { get; }
        public string Kind { get; }
        public string Code { get; }
        public string Message { get; }

        public ScriptDiagnostic(string file, int line, int column, string kind, string code, string message)
        {
            File = file;
            Line = line;
            Column = column;
            Kind = kind;
            Code = code;
            Message = message;
        }

        public bool Equals(ScriptDiagnostic other)
        {
            return other != null && File == other.File && Line == other.Line && Column == other.Column && Code == other.Code;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ScriptDiagnostic);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(File, Line, Column, Code);
        }
    }
}
