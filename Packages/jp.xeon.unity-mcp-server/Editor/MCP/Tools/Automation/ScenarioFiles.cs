using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// シナリオと撮影画像の保存先。プロジェクトの外は読み書きしない。
    /// </summary>
    public static class ScenarioFiles
    {
        public const string Folder = "McpScenarios";
        private const string ScreenshotFolder = "Library/UnityMcp/Screenshots";

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        /// <summary>ファイル、またはフォルダ内の全シナリオを読む</summary>
        public static List<Scenario> Load(string path)
        {
            var full = Resolve(path);
            var files = Directory.Exists(full)
                ? Directory.GetFiles(full, "*.json", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray()
                : new[] { full };
            if (files.Length == 0 || !File.Exists(files[0]))
            {
                throw new InvalidOperationException($"Scenario not found: '{path}'");
            }

            return files.Select(Read).ToList();
        }

        public static string Save(Scenario scenario, string path, bool overwrite)
        {
            var full = Resolve(path);
            if (!full.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("A scenario path must end with '.json'.");
            }

            if (File.Exists(full) && !overwrite)
            {
                throw new InvalidOperationException($"'{path}' already exists. Pass overwrite=true to replace it.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, JsonConvert.SerializeObject(scenario, Formatting.Indented));
            return path;
        }

        public static string SaveScreenshot(string base64)
        {
            var relative = $"{ScreenshotFolder}/{DateTime.Now:yyyyMMdd-HHmmss-fff}.jpg";
            var full = Resolve(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, Convert.FromBase64String(base64));
            return relative;
        }

        private static string Resolve(string path)
        {
            var root = Path.GetFullPath(ProjectRoot) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(Path.Combine(root, path));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"The path must be inside the project: '{path}'");
            }

            return full;
        }

        private static Scenario Read(string file)
        {
            var scenario = JsonConvert.DeserializeObject<Scenario>(File.ReadAllText(file))
                           ?? throw new InvalidOperationException($"Empty scenario: '{file}'");
            scenario.Name ??= Path.GetFileNameWithoutExtension(file);
            return scenario;
        }
    }
}
