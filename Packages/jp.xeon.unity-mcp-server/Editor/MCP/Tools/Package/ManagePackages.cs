using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor.PackageManager;

namespace UnityMcp.Tools.Package
{
    /// <summary>
    /// パッケージの一覧・検索・追加・削除。
    /// </summary>
    public class ManagePackages : IMcpTool
    {
        private const int MaxSearchResults = 20;

        public string Name => "manage_packages";

        public string Description =>
            "List the project's packages, search the registry, or add or remove a package " +
            "(name, name@version, Git URL or 'file:' path). Adding or removing recompiles: call compile_and_wait afterwards.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"action\":{\"type\":\"string\",\"enum\":[\"list\",\"search\",\"add\",\"remove\"]}," +
            "\"package\":{\"type\":\"string\",\"description\":\"add/remove: package id; search: words in the name\"}," +
            "\"includeIndirect\":{\"type\":\"boolean\",\"description\":\"list: include dependencies of packages\"}" +
            "},\"required\":[\"action\"]}";

        public async Task<object> Execute(string args)
        {
            var p = JsonConvert.DeserializeObject<ManagePackagesArgs>(args ?? "{}") ?? new ManagePackagesArgs();
            switch (p.Action)
            {
                case "list":
                    return await List(p.IncludeIndirect);
                case "search":
                    return await Search(Require(p.Package));
                case "add":
                    return await Add(Require(p.Package));
                case "remove":
                    return await Remove(Require(p.Package));
                default:
                    throw new InvalidOperationException("action must be list, search, add or remove.");
            }
        }

        private static async Task<object> List(bool includeIndirect)
        {
            var request = await PackageRequestAwaiter.Wait(Client.List(true, includeIndirect));
            var packages = request.Result
                .Where(info => includeIndirect || info.isDirectDependency)
                .OrderBy(info => info.name)
                .Select(info => new { info.name, info.version, source = info.source.ToString() })
                .ToList();
            return new { count = packages.Count, packages };
        }

        private static async Task<object> Search(string words)
        {
            var request = await PackageRequestAwaiter.Wait(Client.SearchAll());
            var matches = request.Result
                .Where(info => Contains(info.name, words) || Contains(info.displayName, words))
                .Take(MaxSearchResults)
                .Select(info => new { info.name, info.displayName, latest = info.versions.latestCompatible })
                .ToList();
            return new { count = matches.Count, packages = matches };
        }

        private static async Task<object> Add(string id)
        {
            var request = await PackageRequestAwaiter.Wait(Client.Add(id));
            var info = request.Result;
            return new
            {
                info.name,
                info.version,
                message = "Added. Unity will recompile: call compile_and_wait before using it."
            };
        }

        private static async Task<object> Remove(string name)
        {
            await PackageRequestAwaiter.Wait(Client.Remove(name));
            return new { name, message = "Removed. Unity will recompile: call compile_and_wait." };
        }

        private static bool Contains(string text, string words)
        {
            return text != null && text.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Require(string package)
        {
            return string.IsNullOrWhiteSpace(package)
                ? throw new InvalidOperationException("'package' is required for this action.")
                : package.Trim();
        }
    }

    internal class ManagePackagesArgs
    {
        [JsonProperty("action")]
        public string Action { get; set; }

        [JsonProperty("package")]
        public string Package { get; set; }

        [JsonProperty("includeIndirect")]
        public bool IncludeIndirect { get; set; }
    }
}
