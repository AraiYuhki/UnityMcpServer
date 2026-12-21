using System;
using UnityEditor;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// 新しいアセットを保存する。上書きは overwrite を指定したときだけ。
    /// </summary>
    public static class AssetWriter
    {
        public static void RequireNew(string path, string extension, bool overwrite)
        {
            ProjectAssetPath.Require(path ?? string.Empty, "path", allowPackages: false);
            if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"path must end with '{extension}'.");
            }

            if (!overwrite && AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                throw new InvalidOperationException($"'{path}' already exists. Pass overwrite=true to replace it.");
            }
        }

        /// <summary>
        /// 同じ型の既存アセットは中身だけ置き換え、GUID（参照）を保つ。
        /// </summary>
        public static void Save(UnityEngine.Object asset, string path)
        {
            AssetFolders.Ensure(path);
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null && existing.GetType() == asset.GetType())
            {
                EditorUtility.CopySerialized(asset, existing);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
        }
    }
}
