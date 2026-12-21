using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace UnityMcp.Tools.Code
{
    /// <summary>
    /// Unity Editorに同梱のRoslynコンパイラで、C#ソースをDLLへコンパイルする。
    /// ドメインリロードは発生しない。メインスレッド以外からも呼べる。
    /// </summary>
    public class CSharpCompiler
    {
        private const int TimeoutMilliseconds = 60000;

        private readonly string editorContentsPath;

        /// <param name="editorContentsPath">EditorApplication.applicationContentsPath の値</param>
        public CSharpCompiler(string editorContentsPath)
        {
            this.editorContentsPath = editorContentsPath;
        }

        /// <summary>
        /// コンパイルして生成したアセンブリのバイト列を返す。失敗した場合はコンパイラの出力を例外にする。
        /// </summary>
        public byte[] Compile(string source, IReadOnlyList<string> references)
        {
            var directory = Path.Combine(Path.GetTempPath(), "UnityMcpCode", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                return CompileIn(directory, source, references);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private byte[] CompileIn(string directory, string source, IReadOnlyList<string> references)
        {
            var sourcePath = Path.Combine(directory, "Script.cs");
            var outputPath = Path.Combine(directory, $"McpScript_{Path.GetFileName(directory)}.dll");
            var responsePath = Path.Combine(directory, "csc.rsp");
            File.WriteAllText(sourcePath, source, Encoding.UTF8);
            var arguments = BuildArguments(outputPath, references).Append($"\"{sourcePath}\"");
            File.WriteAllLines(responsePath, arguments, Encoding.UTF8);

            var output = RunCompiler(responsePath);
            if (!File.Exists(outputPath))
            {
                throw new InvalidOperationException($"Compilation failed:\n{output}");
            }

            return File.ReadAllBytes(outputPath);
        }

        /// <summary>
        /// 複数のソースをコンパイルして、コンパイラの出力（エラー・警告の行）を返す。生成物は捨てる。
        /// </summary>
        public string Diagnose(
            IEnumerable<string> sourcePaths, IReadOnlyList<string> references, IEnumerable<string> defines, bool allowUnsafe)
        {
            var directory = Path.Combine(Path.GetTempPath(), "UnityMcpCode", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var arguments = BuildArguments(Path.Combine(directory, "Check.dll"), references)
                    .Append("-define:" + string.Join(";", defines))
                    .Append(allowUnsafe ? "-unsafe+" : "-unsafe-")
                    .Concat(sourcePaths.Select(path => $"\"{path}\""));
                var responsePath = Path.Combine(directory, "csc.rsp");
                File.WriteAllLines(responsePath, arguments, Encoding.UTF8);
                return RunCompiler(responsePath);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        /// 実行ファイル（dotnet で起動する DLL）を作る。失敗した場合はコンパイラの出力を例外にする。
        /// </summary>
        public void CompileProgram(IEnumerable<string> sourcePaths, IReadOnlyList<string> references, string outputPath)
        {
            var directory = Path.Combine(Path.GetTempPath(), "UnityMcpCode", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var arguments = BuildArguments(outputPath, references, "exe")
                    .Concat(sourcePaths.Select(path => $"\"{path}\""));
                var responsePath = Path.Combine(directory, "csc.rsp");
                File.WriteAllLines(responsePath, arguments, Encoding.UTF8);
                var output = RunCompiler(responsePath);
                if (!File.Exists(outputPath))
                {
                    throw new InvalidOperationException($"Compilation failed:\n{output}");
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Editor 同梱の dotnet の場所</summary>
        public string DotnetPath => FindFile("dotnet.exe", "dotnet");

        private static IEnumerable<string> BuildArguments(
            string outputPath, IReadOnlyList<string> references, string target = "library")
        {
            yield return "-target:" + target;
            yield return "-nostdlib+";
            yield return "-nologo";
            yield return "-nowarn:0162,1701,1702";
            yield return "-utf8output";
            yield return "-preferreduilang:en-US";
            yield return $"-out:\"{outputPath}\"";
            foreach (var reference in references)
            {
                yield return $"-r:\"{reference}\"";
            }
        }

        private string RunCompiler(string responsePath)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = DotnetPath,
                Arguments = $"\"{FindCompiler()}\" -noconfig \"@{responsePath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using (var process = Process.Start(startInfo))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                if (!process.WaitForExit(TimeoutMilliseconds))
                {
                    process.Kill();
                    throw new InvalidOperationException("Compilation timed out.");
                }

                return output.Result;
            }
        }

        private string FindFile(string windowsName, string otherName)
        {
            var name = Path.DirectorySeparatorChar == '\\' ? windowsName : otherName;
            var candidates = new[] { "DotNetSdk", "NetCoreRuntime" };
            var path = candidates
                .Select(folder => Path.Combine(editorContentsPath, folder, name))
                .FirstOrDefault(File.Exists);
            return path ?? throw new InvalidOperationException($"'{name}' was not found in the Unity Editor.");
        }

        private string FindCompiler()
        {
            var folders = new[] { "DotNetSdk", "DotNetSdkRoslyn" };
            var path = folders
                .Select(folder => Path.Combine(editorContentsPath, folder))
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.EnumerateFiles(folder, "csc.dll", SearchOption.AllDirectories))
                .FirstOrDefault();
            return path ?? throw new InvalidOperationException("The C# compiler was not found in the Unity Editor.");
        }
    }
}
