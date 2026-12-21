using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityMcp.Auth;
using UnityMcp.Auth.Clients;
using UnityMcp.JsonRpc;
using UnityMcp.Modern;
using UnityMcp.Transport;

namespace UnityMcp
{
    /// <summary>
    /// MCP server running in the Unity Editor.
    /// Implements Streamable HTTP transport for the Model Context Protocol.
    /// Accepts HTTP requests and routes them through the JSON-RPC method router.
    /// </summary>
    [InitializeOnLoad]
    public static class McpServer
    {
        private static HttpListener listener;
        private static Thread thread;
        private static readonly McpSessionRegistry sessions = new McpSessionRegistry();
        private static string authToken;
        private static readonly ModernRouter modernRouter = new ModernRouter();
        private static int listeningPort;

        /// <summary>現在待ち受けているポート。未起動なら0。</summary>
        public static int Port => listeningPort;

        /// <summary>クライアントが Authorization: Bearer に載せる認証トークン。</summary>
        public static string AuthToken => authToken;

        /// <summary>リスナーが起動しているか。</summary>
        public static bool IsRunning => listener != null && listener.IsListening;

        /// <summary>ドメインリロードをまたいでセッションID一覧（JSON配列）を保持するためのSessionStateキー</summary>
        private const string SessionIdsKey = "UnityMcp.SessionIds";

        /// <summary>単一セッション時代のキー。残っていれば削除する</summary>
        private const string LegacySessionIdKey = "UnityMcp.SessionId";

        /// <summary>
        /// メインスレッドでの実行待ちリクエスト。
        /// ドメインリロードで破棄する際、無応答にせずビジーエラーを返すために保持する。
        /// </summary>
        private static readonly ConcurrentDictionary<HttpListenerContext, JsonRpcRequest> pendingRequests = new();

        static McpServer()
        {
            // バッチモードのエディタは AssetImportWorker などの補助プロセスでもあるため、ポートを奪わないよう起動しない
            if (Application.isBatchMode)
            {
                return;
            }
            Start();
            EditorApplication.quitting += Stop;
            // 終了時に自動登録したクライアント設定を解除する（ドメインリロードでは呼ばれない）
            EditorApplication.quitting += McpClientRegistrar.UnregisterOnQuit;
            // ドメインリロード前にリスナーを閉じないと、リロード後の Start で同じポートを bind できず起動失敗する
            AssemblyReloadEvents.beforeAssemblyReload += StopForReload;
        }

        /// <summary>
        /// Restarts the MCP server via the Unity Editor menu.
        /// </summary>
        [MenuItem("Tools/Restart MCP Server")]
        public static void Restart()
        {
            EditorApplication.quitting -= Stop;
            AssemblyReloadEvents.beforeAssemblyReload -= StopForReload;
            Stop();
            // 手動の再起動では、切り替えていたポートを忘れて設定のポートから試し直す
            McpSessionPort.Forget();
            Start(true);
            EditorApplication.quitting += Stop;
            AssemblyReloadEvents.beforeAssemblyReload += StopForReload;
        }

        private static void Start(bool waitForPreferredPort = false)
        {
            try
            {
                var configuredPort = ResolvePort();
                authToken = McpAuthToken.LoadOrCreate();

                RestoreSessions();
                McpToolRouter.Initialize();

                var preferredPort = McpSessionPort.Resolve(configuredPort);
                listener = McpListenerFactory.Start(preferredPort, out var port, waitForPreferredPort);
                McpSessionPort.Remember(configuredPort, port);
                if (port != configuredPort)
                {
                    Debug.LogWarning($"[MCP] Port {configuredPort} is in use (another Editor?). Using port {port} for this session.");
                }

                thread = new Thread(ListenLoop);
                thread.IsBackground = true;
                thread.Start();
                listeningPort = port;
                Auth.Clients.StdioBridge.WriteEndpoint(port);
                McpClientRegistrar.RegisterIfChanged();
                McpClientConfigurator.SyncConfigured();
                Auth.Clients.StdioClients.SyncConfigured();

                Debug.Log($"[MCP] Server started on http://localhost:{port}/mcp/");
            }
            catch (Exception e)
            {
                Debug.LogError($"[MCP] Failed to start server: {e.Message}");
            }
        }

        private static void Stop()
        {
            // 終了・手動再起動時は全セッションを破棄し、クライアントに initialize からやり直させる
            SessionState.EraseString(SessionIdsKey);
            SessionState.EraseString(LegacySessionIdKey);
            sessions.Clear();
            StopListener();
        }

        /// <summary>
        /// ドメインリロード前にリスナーだけ閉じる。全セッションIDを保存して、リロード後の Start で復元する。
        /// SessionState はメインスレッド専用なので、作成・破棄のたびではなくここでまとめて書き込む。
        /// </summary>
        private static void StopForReload()
        {
            SessionState.SetString(SessionIdsKey, JsonConvert.SerializeObject(sessions.SnapshotIds()));
            StopListener();
        }

        private static void RestoreSessions()
        {
            SessionState.EraseString(LegacySessionIdKey);
            var json = SessionState.GetString(SessionIdsKey, "");
            SessionState.EraseString(SessionIdsKey);
            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            foreach (var id in JsonConvert.DeserializeObject<string[]>(json) ?? new string[0])
            {
                sessions.Restore(id);
            }
        }

        private static void StopListener()
        {
            // 破棄する前に、待機中のリクエストへ「再送可能なビジーエラー」を返して無応答を防ぐ
            FailPendingRequests();
            McpDispatcher.Clear();

            try
            {
                listener?.Stop();
                listener?.Close();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Error while closing listener: {e.Message}");
            }
            finally
            {
                listener = null;
                listeningPort = 0;
            }

            thread?.Join(TimeSpan.FromSeconds(3));
            thread = null;
        }

        /// <summary>
        /// 実行待ち・実行中のまま打ち切られるリクエストへ、構造化されたビジーエラーを返す。
        /// ドメインリロードで応答が消え、クライアント側が "Unexpected content type: null" になるのを防ぐ。
        /// </summary>
        private static void FailPendingRequests()
        {
            foreach (var pair in pendingRequests)
            {
                if (!TryClaimResponse(pair.Key))
                {
                    continue;
                }

                JsonRpcHttpWriter.WriteError(
                    pair.Key,
                    pair.Value?.Id,
                    JsonRpcErrorCodes.ServerBusy,
                    "server busy: domain reloading. The request was interrupted and is safe to resend as-is.",
                    new { retryable = true, reason = "domain reloading" });
            }
        }

        private static int ResolvePort()
        {
            var setting = McpServerSetting.LoadFromProject();
            return setting != null ? setting.Port : 7000;
        }

        private static void ListenLoop()
        {
            while (listener.IsListening)
            {
                if (!TryAcceptConnection())
                {
                    break;
                }
            }
        }

        private static bool TryAcceptConnection()
        {
            try
            {
                var context = listener.GetContext();
                ThreadPool.QueueUserWorkItem(_ => HandleRequest(context));
                return true;
            }
            catch (HttpListenerException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        /// <summary>
        /// Top-level request handler. Catches unexpected errors and delegates by HTTP method.
        /// </summary>
        private static void HandleRequest(HttpListenerContext ctx)
        {
            try
            {
                if (!IsAuthorized(ctx))
                {
                    return;
                }

                DispatchByHttpMethod(ctx);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Request handling error: {e.Message}");
            }
        }

        /// <summary>
        /// Origin（ブラウザ）、Host（DNS rebinding）、Bearer トークンを検査する。
        /// 拒否時は理由を構造化 JSON で返して false を返す。
        /// </summary>
        private static bool IsAuthorized(HttpListenerContext ctx)
        {
            var headers = ctx.Request.Headers;
            var result = McpRequestAuthenticator.Evaluate(
                headers["Origin"], headers["Host"], headers["Authorization"], authToken);

            switch (result)
            {
                case McpRequestAuthenticator.Result.Allowed:
                    return true;
                case McpRequestAuthenticator.Result.Unauthorized:
                    ctx.Response.Headers["WWW-Authenticate"] = "Bearer";
                    RejectRequest(ctx, 401, "Authentication required. Register the client with Tools/Register MCP Client.");
                    return false;
                default:
                    RejectRequest(ctx, 403, $"Request rejected: {result}.");
                    return false;
            }
        }

        private static void RejectRequest(HttpListenerContext ctx, int statusCode, string message)
        {
            JsonRpcHttpWriter.WriteError(
                ctx, null, JsonRpcErrorCodes.Unauthorized, message, new { retryable = false }, statusCode);
        }

        private static void DispatchByHttpMethod(HttpListenerContext ctx)
        {
            switch (ctx.Request.HttpMethod)
            {
                case "POST":
                    HandlePost(ctx);
                    break;
                case "GET":
                    HandleGet(ctx);
                    break;
                case "DELETE":
                    HandleDelete(ctx);
                    break;
                default:
                    RespondMethodNotAllowed(ctx);
                    break;
            }
        }

        private static void HandlePost(HttpListenerContext ctx)
        {
            var request = ReadRequest(ctx);
            if (request == null)
            {
                return;
            }

            if (ModernProtocol.IsModern(request))
            {
                HandleModernPost(ctx, request);
                return;
            }

            // initialize は常に新しいセッションを作る。クライアントごとに独立したIDを持つため、
            // 1つのクライアントが切断・再接続しても他のクライアントのセッションは無効にならない
            McpMethodRouter router;
            if (request.Method == "initialize")
            {
                router = sessions.Create();
            }
            else if (!TryResolveSession(ctx, out router))
            {
                return;
            }

            Dispatch(ctx, request, () => router.RouteAsync(request), router.Session);
        }

        /// <summary>
        /// セッションを持たない方式のリクエストを処理する
        /// </summary>
        private static void HandleModernPost(HttpListenerContext ctx, JsonRpcRequest request)
        {
            if (request.IsNotification)
            {
                RespondAccepted(ctx, null);
                return;
            }

            var headers = ctx.Request.Headers;
            var error = ModernProtocol.Validate(
                request, headers["MCP-Protocol-Version"], headers["Mcp-Method"], headers["Mcp-Name"]);
            if (error != null)
            {
                JsonRpcHttpWriter.WriteError(ctx, request.Id, error.Code, error.Message, error.Data, 400);
                return;
            }

            Dispatch(ctx, request, () => modernRouter.RouteAsync(request), null);
        }

        /// <summary>
        /// メインスレッドでの処理を予約する
        /// </summary>
        private static void Dispatch(
            HttpListenerContext ctx, JsonRpcRequest request, Func<Task<JsonRpcResponse>> route, McpSession session)
        {
            pendingRequests[ctx] = request;
            McpDispatcher.Enqueue(() => ExecuteAndRespond(ctx, request, route, session));
        }

        /// <summary>
        /// リクエストボディをJSON-RPCへ変換する。失敗時はパースエラーを返してnullを返す。
        /// </summary>
        private static JsonRpcRequest ReadRequest(HttpListenerContext ctx)
        {
            string body;
            using (var reader = new StreamReader(ctx.Request.InputStream))
            {
                body = reader.ReadToEnd();
            }

            try
            {
                var request = JsonConvert.DeserializeObject<JsonRpcRequest>(body);
                if (request != null)
                {
                    return request;
                }
            }
            catch (JsonException e)
            {
                WriteParseError(ctx, e.Message);
                return null;
            }

            WriteParseError(ctx, "Empty or invalid JSON-RPC request");
            return null;
        }

        /// <summary>
        /// Routes the request and writes the response.
        /// Runs on the Unity main thread via McpDispatcher.
        /// </summary>
        private static async void ExecuteAndRespond(
            HttpListenerContext ctx, JsonRpcRequest request, Func<Task<JsonRpcResponse>> route, McpSession session)
        {
            try
            {
                var response = await route();
                if (TryClaimResponse(ctx))
                {
                    SendRouteResult(ctx, response, session);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MCP] Error executing request: {e.Message}");
                if (TryClaimResponse(ctx))
                {
                    JsonRpcHttpWriter.WriteError(ctx, request.Id, JsonRpcErrorCodes.InternalError, e.Message);
                }
            }
        }

        /// <summary>
        /// このコンテキストへの応答権を取得する。
        /// ドメインリロードによる打ち切りとの二重応答を防ぐため、除去に成功した側だけが書き込む。
        /// </summary>
        private static bool TryClaimResponse(HttpListenerContext ctx)
        {
            return pendingRequests.TryRemove(ctx, out _);
        }

        private static void SendRouteResult(HttpListenerContext ctx, JsonRpcResponse response, McpSession session)
        {
            if (response == null)
            {
                RespondAccepted(ctx, session);
                return;
            }

            // セッションを持たない方式では、未実装のメソッドを 404 で返す決まりになっている
            if (session == null && response.Error?.Code == JsonRpcErrorCodes.MethodNotFound)
            {
                JsonRpcHttpWriter.WriteJson(ctx, response, 404);
                return;
            }

            AddSessionHeader(ctx, session);

            if (AcceptsSse(ctx.Request))
            {
                JsonRpcHttpWriter.WriteSse(ctx, response);
            }
            else
            {
                JsonRpcHttpWriter.WriteJson(ctx, response);
            }
        }

        /// <summary>
        /// Opens an SSE stream for server-to-client notifications.
        /// Keeps the connection alive until the server stops or the client disconnects.
        /// </summary>
        private static void HandleGet(HttpListenerContext ctx)
        {
            if (!TryResolveSession(ctx, out var router))
            {
                return;
            }

            AddSessionHeader(ctx, router.Session);
            KeepSseConnectionAlive(ctx.Response, router.Session.SessionId);
        }

        // サーバーからの通知（ツール一覧の変更など）はこのストリームで送る
        private static void KeepSseConnectionAlive(HttpListenerResponse response, string sessionId)
        {
            var writer = new SseWriter(response);
            SessionStreams.Register(sessionId, writer);
            try
            {
                WaitWhileListening();
            }
            finally
            {
                SessionStreams.Unregister(sessionId, writer);
                TryCloseWriter(writer);
            }
        }

        private static void WaitWhileListening()
        {
            HttpListener current;
            while ((current = listener) != null && current.IsListening)
            {
                Thread.Sleep(1000);
            }
        }

        private static void TryCloseWriter(SseWriter writer)
        {
            try
            {
                writer.Close();
            }
            catch (Exception)
            {
                // Stream already closed by client disconnect or server shutdown
            }
        }

        /// <summary>
        /// Terminates only the requesting client's session. Other clients' sessions stay valid.
        /// </summary>
        private static void HandleDelete(HttpListenerContext ctx)
        {
            if (!TryResolveSession(ctx, out var router))
            {
                return;
            }

            sessions.Remove(router.Session.SessionId);

            ctx.Response.StatusCode = 200;
            ctx.Response.Close();
        }

        /// <summary>
        /// Mcp-Session-Id ヘッダーからセッションを引く。未登録なら構造化エラーを返して false。
        /// </summary>
        private static bool TryResolveSession(HttpListenerContext ctx, out McpMethodRouter router)
        {
            if (sessions.TryGet(ctx.Request.Headers["Mcp-Session-Id"], out router))
            {
                return true;
            }

            // ボディ無しの400を返すとクライアントが content-type: null で失敗するため、必ずJSONで返す
            JsonRpcHttpWriter.WriteError(
                ctx,
                null,
                JsonRpcErrorCodes.InvalidSession,
                "Invalid or missing Mcp-Session-Id header. Send 'initialize' to start a new session.",
                new { retryable = false },
                400);
            return false;
        }

        private static void AddSessionHeader(HttpListenerContext ctx, McpSession session)
        {
            if (session == null)
            {
                return;
            }

            ctx.Response.Headers.Add("Mcp-Session-Id", session.SessionId);
        }

        private static bool AcceptsSse(HttpListenerRequest request)
        {
            var accept = request.Headers["Accept"];
            if (accept == null)
            {
                return false;
            }

            return accept.Contains("text/event-stream");
        }

        private static void WriteParseError(HttpListenerContext ctx, string message)
        {
            JsonRpcHttpWriter.WriteError(ctx, null, JsonRpcErrorCodes.ParseError, message);
        }

        private static void RespondAccepted(HttpListenerContext ctx, McpSession session)
        {
            AddSessionHeader(ctx, session);
            // 202はボディを持たないため Content-Type は設定しない（空ボディをJSONと宣言しないため）
            ctx.Response.StatusCode = 202;
            ctx.Response.ContentLength64 = 0;
            ctx.Response.Close();
        }

        private static void RespondMethodNotAllowed(HttpListenerContext ctx)
        {
            JsonRpcHttpWriter.WriteError(
                ctx,
                null,
                JsonRpcErrorCodes.InvalidRequest,
                $"HTTP method not allowed: {ctx.Request.HttpMethod}",
                null,
                405);
        }
    }
}
