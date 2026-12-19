using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace UnityMcp.Tools.Code
{
    /// <summary>
    /// メソッド本体として書かれたコードを、実行できるソースに組み立てて呼び出す。
    /// </summary>
    public static class CodeSnippet
    {
        private const string TypeName = "UnityMcpScript";
        private const string MethodName = "Run";

        private static readonly string[] DefaultUsings =
        {
            "System", "System.Collections.Generic", "System.Linq", "UnityEngine", "UnityEditor"
        };

        /// <summary>
        /// コードをクラスとメソッドで包む。コンパイルエラーの行番号は渡されたコードの行番号になる。
        /// </summary>
        public static string BuildSource(string code, IEnumerable<string> usings)
        {
            var source = new StringBuilder();
            foreach (var name in DefaultUsings.Concat(usings ?? Enumerable.Empty<string>()).Distinct())
            {
                source.AppendLine($"using {name};");
            }

            source.AppendLine($"public static class {TypeName} {{ public static object {MethodName}() {{");
            source.AppendLine("#line 1");
            source.AppendLine(code);
            source.AppendLine("#line default");
            source.AppendLine("return null; } }");
            return source.ToString();
        }

        /// <summary>
        /// 現在読み込まれているアセンブリを参照先として返す
        /// </summary>
        public static List<string> CollectReferences()
        {
            return LoadedAssemblies.GetAll()
                .Where(assembly => !assembly.IsDynamic)
                .Select(LoadedAssemblies.GetPath)
                .Where(path => !string.IsNullOrEmpty(path))
                .Where(File.Exists)
                .ToList();
        }

        /// <summary>
        /// コンパイル済みのコードを実行して戻り値を返す。メインスレッドから呼ぶこと。
        /// </summary>
        public static object Invoke(byte[] assemblyBytes)
        {
            var method = LoadedAssemblies.Load(assemblyBytes).GetType(TypeName).GetMethod(MethodName);
            try
            {
                return method.Invoke(null, null);
            }
            catch (TargetInvocationException e)
            {
                throw new InvalidOperationException($"Exception in code: {e.InnerException}");
            }
        }
    }
}
