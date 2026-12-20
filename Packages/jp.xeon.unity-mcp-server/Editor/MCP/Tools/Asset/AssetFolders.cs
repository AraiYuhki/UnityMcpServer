using System.IO;
using UnityEditor;

namespace UnityMcp.Tools.Asset
{
    /// <summary>
    /// アセットを保存する前に、無いフォルダを作る
    /// </summary>
    public static class AssetFolders
    {
        public static void Ensure(string assetPath)
        {
            var folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            Ensure(folder);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
        }
    }
}
