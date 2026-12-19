using UnityEditor.PackageManager;
using UnityMcp.Models;

namespace UnityMcp
{
    /// <summary>
    /// クライアントへ名乗るサーバー情報
    /// </summary>
    public static class ServerIdentity
    {
        /// <summary>
        /// package.json のバージョンを持つサーバー情報を作る。メインスレッドから呼ぶこと。
        /// </summary>
        public static ServerInfo Create()
        {
            var package = PackageInfo.FindForAssembly(typeof(ServerIdentity).Assembly);
            return new ServerInfo
            {
                Name = "unity-mcp-server",
                Version = package?.version ?? "unknown"
            };
        }
    }
}
