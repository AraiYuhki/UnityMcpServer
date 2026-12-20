using UnityEditor;

namespace UnityMcp
{
    /// <summary>
    /// このEditorセッションで使っているポートを覚える。
    /// ドメインリロードのたびに接続先が変わると、クライアントの接続が切れるため。
    /// </summary>
    internal static class McpSessionPort
    {
        private const string ConfiguredKey = "UnityMcp.Port.Configured";
        private const string ActualKey = "UnityMcp.Port.Actual";

        /// <summary>設定が変わっていなければ前回のポート、変わっていれば設定のポートを返す</summary>
        public static int Resolve(int configuredPort)
        {
            return SessionState.GetInt(ConfiguredKey, 0) == configuredPort
                ? SessionState.GetInt(ActualKey, configuredPort)
                : configuredPort;
        }

        public static void Remember(int configuredPort, int actualPort)
        {
            SessionState.SetInt(ConfiguredKey, configuredPort);
            SessionState.SetInt(ActualKey, actualPort);
        }

        public static void Forget()
        {
            SessionState.EraseInt(ConfiguredKey);
            SessionState.EraseInt(ActualKey);
        }
    }
}
