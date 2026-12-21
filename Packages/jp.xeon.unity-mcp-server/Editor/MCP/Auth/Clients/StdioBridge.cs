using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools.Code;

namespace UnityMcp.Auth.Clients
{
    /// <summary>
    /// stdio でしか接続できないクライアント用の中継プログラムを、Editor 同梱の .NET でビルドする。
    /// Node.js などを別に入れる必要はない。
    /// </summary>
    public static class StdioBridge
    {
        private const string EndpointFile = "Library/UnityMcp/endpoint.txt";
        private const string OutputFolder = "Library/UnityMcp/StdioBridge";

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        private static string OutputPath => Path.Combine(ProjectRoot, OutputFolder, "UnityMcpStdioBridge.dll");

        /// <summary>以前にビルドしたことがあるか。クライアントが使っているかもしれないため、更新の対象にする</summary>
        public static bool IsBuilt => File.Exists(OutputPath);

        /// <summary>中継プログラムが接続先を知るためのファイルを書く。サーバー起動時に呼ぶ。</summary>
        public static void WriteEndpoint(int port)
        {
            var path = Path.Combine(ProjectRoot, EndpointFile);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, $"http://localhost:{port}/mcp/");
        }

        /// <summary>
        /// 必要ならビルドして、クライアントに渡す起動コマンドと引数を返す。
        /// </summary>
        public static (string Command, string[] Args) Prepare()
        {
            var compiler = new CSharpCompiler(EditorApplication.applicationContentsPath);
            var runtime = FindRuntime(compiler.DotnetPath);
            var output = OutputPath;
            var sources = SourcePaths();
            var stamp = runtime + "|" + string.Join("|", sources.Select(path => $"{Path.GetFileName(path)}:{File.GetLastWriteTimeUtc(path).Ticks}"));
            var stampPath = Path.ChangeExtension(output, ".stamp");
            if (!File.Exists(output) || !File.Exists(stampPath) || File.ReadAllText(stampPath) != stamp)
            {
                Build(compiler, sources, runtime, output);
                File.WriteAllText(stampPath, stamp);
            }

            return (Path.GetFullPath(compiler.DotnetPath), new[] { Path.GetFullPath(output), ProjectRoot });
        }

        private static void Build(CSharpCompiler compiler, string[] sources, string runtime, string output)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            MoveAside(output);

            var references = Directory.GetFiles(runtime, "*.dll").Where(IsManaged).ToList();
            compiler.CompileProgram(sources, references, output);
            var version = Path.GetFileName(runtime);
            var config = "{\"runtimeOptions\":{\"tfm\":\"net" + version.Split('.')[0] + ".0\",\"rollForward\":\"LatestMajor\"," +
                         "\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"" + version + "\"}}}";
            File.WriteAllText(Path.ChangeExtension(output, ".runtimeconfig.json"), config);
        }

        // クライアントが実行中の DLL は Windows では消せないが、名前は変えられる。使い終わったものは次のビルドで消す
        private static void MoveAside(string output)
        {
            foreach (var old in Directory.GetFiles(Path.GetDirectoryName(output), "*.old"))
            {
                TryDelete(old);
            }

            if (File.Exists(output))
            {
                File.Move(output, $"{output}.{Guid.NewGuid():N}.old");
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // まだ使われている
            }
        }

        // ランタイムのフォルダにはネイティブの DLL も混ざっている。PE ヘッダーの CLR 情報の有無で見分ける
        // （Mono でアセンブリとして読むと、ネイティブの DLL でエラーのログが出るため）
        private static bool IsManaged(string path)
        {
            try
            {
                using (var reader = new BinaryReader(File.OpenRead(path)))
                {
                    reader.BaseStream.Position = 0x3C;
                    var header = reader.ReadInt32();
                    reader.BaseStream.Position = header + 24;
                    var directories = reader.ReadUInt16() == 0x20b ? 112 : 96;
                    reader.BaseStream.Position = header + 24 + directories + 14 * 8;
                    return reader.ReadUInt32() != 0;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // dotnet の隣の shared/Microsoft.NETCore.App から一番新しいものを選ぶ
        private static string FindRuntime(string dotnetPath)
        {
            var shared = Path.Combine(Path.GetDirectoryName(dotnetPath) ?? string.Empty, "shared", "Microsoft.NETCore.App");
            var newest = Directory.Exists(shared)
                ? Directory.GetDirectories(shared).OrderByDescending(dir => ParseVersion(Path.GetFileName(dir))).FirstOrDefault()
                : null;
            return newest ?? throw new InvalidOperationException("The .NET runtime bundled with Unity was not found.");
        }

        private static Version ParseVersion(string text)
        {
            return Version.TryParse(text.Split('-')[0], out var version) ? version : new Version(0, 0);
        }

        private static string[] SourcePaths()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(StdioBridge).Assembly);
            var folder = Path.Combine(package.resolvedPath, "Editor", "StdioBridge~");
            var paths = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.cs") : Array.Empty<string>();
            return paths.Length > 0 ? paths : throw new InvalidOperationException($"Bridge source not found: {folder}");
        }

        /// <summary>stdio のクライアント用の設定 JSON（mcpServers の1項目）</summary>
        public static string ConfigJson(string serverName)
        {
            var (command, args) = Prepare();
            var entry = new Newtonsoft.Json.Linq.JObject
            {
                ["command"] = command,
                ["args"] = new Newtonsoft.Json.Linq.JArray(args.Cast<object>().ToArray())
            };
            var root = new Newtonsoft.Json.Linq.JObject
            {
                ["mcpServers"] = new Newtonsoft.Json.Linq.JObject { [serverName] = entry }
            };
            return root.ToString();
        }
    }
}
