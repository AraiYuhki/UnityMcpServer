using System;
using System.Linq;
using UnityEditor;
using UnityMcp.Tools.Common;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// プロパティを読み書きするアセット。サブアセットは型名で選ぶ。ProjectSettings のファイルも扱う。
    /// </summary>
    public static class AssetPropertyTarget
    {
        private const string ProjectSettingsRoot = "ProjectSettings/";

        public static UnityEngine.Object Load(string path, string typeName)
        {
            RequirePath(path ?? string.Empty);
            var objects = AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o != null).ToArray();
            if (objects.Length == 0)
            {
                throw new InvalidOperationException($"Asset not found: '{path}'");
            }

            if (string.IsNullOrEmpty(typeName))
            {
                return AssetDatabase.LoadMainAssetAtPath(path) ?? objects[0];
            }

            var match = objects.FirstOrDefault(o => ObjectReferenceResolver.IsOfType(o.GetType(), typeName));
            return match != null
                ? match
                : throw new InvalidOperationException(
                    $"No '{typeName}' in '{path}'. It has: {string.Join(", ", objects.Select(o => o.GetType().Name).Distinct())}");
        }

        private static void RequirePath(string path)
        {
            if (path.StartsWith(ProjectSettingsRoot, StringComparison.OrdinalIgnoreCase) && !path.Contains(".."))
            {
                return;
            }

            ProjectAssetPath.Require(path, "path");
        }
    }
}
