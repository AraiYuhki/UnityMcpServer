using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace UnityMcp.Tools.Docs
{
    /// <summary>
    /// この Editor に読み込まれている API を調べる。Unity のバージョンや導入パッケージに合った、実在する型とメンバーだけを返す。
    /// </summary>
    public class LookupApi : IMcpTool
    {
        private const int MaxTypes = 10;
        private const int MaxMembers = 80;

        public string Name => "lookup_api";

        public string Description =>
            "Look up types and members that really exist in this Editor (Unity version, packages and project code), " +
            "with signatures and [Obsolete] messages, before writing code. Query 'Rigidbody', 'Rigidbody.AddForce' or " +
            "'UnityEngine.InputSystem.Keyboard'. For Unity types, docs: true also fetches the Scripting API page " +
            "(description, remarks, examples) for this Unity version from docs.unity.com.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"query\":{\"type\":\"string\",\"description\":\"Type or Type.Member\"}," +
            "\"includeNonPublic\":{\"type\":\"boolean\"}," +
            "\"docs\":{\"type\":\"boolean\",\"description\":\"Fetch the Scripting API page for the first match\"}," +
            "\"maxDocChars\":{\"type\":\"integer\",\"description\":\"Default 6000\"}" +
            "},\"required\":[\"query\"]}";

        public async Task<object> Execute(string args)
        {
            var json = JObject.Parse(args ?? "{}");
            var query = (json.Value<string>("query") ?? string.Empty).Trim();
            if (query.Length == 0)
            {
                throw new InvalidOperationException("query is required.");
            }

            var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            if (json.Value<bool?>("includeNonPublic") == true)
            {
                flags |= BindingFlags.NonPublic;
            }

            var (types, member) = Resolve(query);
            if (member != null)
            {
                // 'Object.Destroy' のように同名の型が複数ある場合は、そのメンバーを持つ型だけにする
                types = types.Where(type => ApiDescriber.HasMember(type, member, flags)).ToList();
            }

            if (types.Count == 0)
            {
                throw new InvalidOperationException($"Nothing named '{query}' is loaded. Check the name or the package.");
            }

            var unityVersion = UnityEngine.Application.unityVersion;
            var matches = types.Take(MaxTypes)
                .Select(type => ApiDescriber.Describe(type, member, flags, MaxMembers, ScriptReferenceFetcher.PageUrl(type, member, unityVersion)))
                .ToList();
            if (json.Value<bool?>("docs") != true)
            {
                return new { matches };
            }

            var page = ScriptReferenceFetcher.PageUrl(types[0], member, unityVersion);
            var maxChars = Math.Max(500, json.Value<int?>("maxDocChars") ?? 6000);
            var docs = page == null ? null : await ScriptReferenceFetcher.Fetch(page, maxChars).ConfigureAwait(false);
            return new { matches, docs = docs ?? "No Scripting API page for this type (package types are documented per package)." };
        }

        // 'Type.Member' は、まず全体を型名として探し、無ければ最後の要素をメンバー名とみなす
        private static (List<Type> Types, string Member) Resolve(string query)
        {
            var exact = FindTypes(query);
            if (exact.Count > 0)
            {
                return (exact, null);
            }

            var dot = query.LastIndexOf('.');
            return dot > 0 ? (FindTypes(query.Substring(0, dot)), query.Substring(dot + 1)) : (exact, null);
        }

        private static List<Type> FindTypes(string name)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic)
                .SelectMany(SafeTypes)
                .Where(type => type.FullName == name || type.Name == name || (type.FullName ?? string.Empty).EndsWith("." + name))
                .Where(type => type.IsPublic || type.IsNestedPublic)
                .OrderBy(type => type.FullName == name ? 0 : type.Namespace?.StartsWith("Unity") == true ? 1 : 2)
                .ToList();
        }

        private static IEnumerable<Type> SafeTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException error)
            {
                return error.Types.Where(type => type != null);
            }
        }
    }
}
