namespace UnityMcp.JsonRpc
{
    public static class JsonRpcErrorCodes
    {
        public static int ParseError => -32700;
        public static int InvalidRequest => -32600;
        public static int MethodNotFound => -32601;
        public static int InvalidParams => -32602;
        public static int InternalError => -32603;

        /// <summary>
        /// サーバーがビジー（コンパイル中・ドメインリロード中・アセット更新中）で処理できない。
        /// 同一リクエストの安全な再送が可能であることを示す。
        /// </summary>
        public static int ServerBusy => -32001;

        /// <summary>
        /// セッションIDが一致しない。initialize からやり直す必要がある。
        /// </summary>
        public static int InvalidSession => -32002;

        /// <summary>
        /// 認証トークンが無い・不正、またはブラウザ/不正なHostからのリクエスト。
        /// </summary>
        public static int Unauthorized => -32003;

        /// <summary>MCP 2026-07-28: ヘッダーが本文と一致しない</summary>
        public static int HeaderMismatch => -32020;

        /// <summary>MCP 2026-07-28: 要求された版に対応していない</summary>
        public static int UnsupportedProtocolVersion => -32022;
    }
}
