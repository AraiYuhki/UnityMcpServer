using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Editor 内の HTTP サーバーとの接続とセッション。
/// 接続先のポートとトークンは要求のたびにプロジェクトから読むため、Editor の再起動やポートの変更に追従する。
/// </summary>
internal sealed class EditorConnection
{
    private const string InitializedNotification = "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}";
    private readonly HttpClient http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    private readonly string projectRoot;
    private volatile string sessionId;

    public EditorConnection(string projectRoot)
    {
        this.projectRoot = projectRoot;
    }

    public string SessionId => sessionId;

    /// <summary>このプロジェクトを Editor で開いているか。Editor は開いている間 Temp/UnityLockfile をロックしたまま離さない</summary>
    public bool IsEditorOpen()
    {
        var path = Path.Combine(projectRoot, "Temp", "UnityLockfile");
        if (!File.Exists(path) || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return File.Exists(path);
        }

        try
        {
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                return false;
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return File.Exists(path);
        }
    }

    /// <summary>セッションが無効になった。別の要求がすでに作り直していれば、そのまま残す</summary>
    public void Forget(string lostSessionId)
    {
        if (sessionId == lostSessionId)
        {
            sessionId = null;
        }
    }

    /// <summary>initialize を送り、応答の本文を返す。Editor が応答しなければ timeout で例外にする</summary>
    public async Task<string> Initialize(string initializeJson, TimeSpan timeout)
    {
        using (var cancellation = new CancellationTokenSource(timeout))
        using (var response = await Send(Post(initializeJson, null), cancellation.Token))
        {
            var body = await response.Content.ReadAsStringAsync();
            if (response.Headers.TryGetValues("Mcp-Session-Id", out var ids))
            {
                sessionId = string.Join(string.Empty, ids);
            }

            return body;
        }
    }

    public async Task NotifyInitialized(TimeSpan timeout)
    {
        using (var cancellation = new CancellationTokenSource(timeout))
        using (await Send(Post(InitializedNotification, sessionId), cancellation.Token))
        {
        }
    }

    public Task<HttpResponseMessage> PostAsync(string json, string session)
    {
        return Send(Post(json, session), CancellationToken.None);
    }

    /// <summary>サーバーからの通知を受け取るストリームを開く</summary>
    public Task<HttpResponseMessage> OpenStream(string session)
    {
        return Send(CreateRequest(HttpMethod.Get, session), CancellationToken.None);
    }

    /// <summary>要求が Editor に届く前に失敗したか。届いた後の失敗では、二重に実行しないよう送り直さない</summary>
    public static bool FailedToConnect(Exception error)
    {
        return error is HttpRequestException && error.InnerException is SocketException;
    }

    public static bool IsSessionLost(HttpResponseMessage response)
    {
        return response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.NotFound;
    }

    private Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken token)
    {
        return http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
    }

    private HttpRequestMessage Post(string json, string session)
    {
        var request = CreateRequest(HttpMethod.Post, session);
        request.Content = new StringContent(json, new UTF8Encoding(false), "application/json");
        return request;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string session)
    {
        var endpoint = ReadText(Path.Combine("Library", "UnityMcp", "endpoint.txt"), "http://localhost:7000/mcp/");
        var token = ReadText(Path.Combine("UserSettings", "UnityMcpAuthToken"), string.Empty);
        var request = new HttpRequestMessage(method, endpoint);
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (session != null)
        {
            request.Headers.Add("Mcp-Session-Id", session);
        }

        return request;
    }

    private string ReadText(string relativePath, string fallback)
    {
        var path = Path.Combine(projectRoot, relativePath);
        return File.Exists(path) ? File.ReadAllText(path).Trim() : fallback;
    }
}
