using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

/// <summary>クライアントの要求を Editor へ送り、応答を返す。つながらない間は代わりに応答し、つながり次第知らせる</summary>
internal sealed class Relay
{
    private const string ToolsChanged = "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/tools/list_changed\"}";
    private static readonly TimeSpan InitializeTimeout = TimeSpan.FromSeconds(5);
    private readonly EditorConnection editor;
    private readonly OfflineReplies offline;
    private readonly MessageWriter output;
    private readonly SemaphoreSlim connecting = new SemaphoreSlim(1, 1);
    private RpcMessage initialize;
    private int watching;
    private bool hasOpenedStream;

    public Relay(EditorConnection editor, OfflineReplies offline, MessageWriter output)
    {
        this.editor = editor;
        this.offline = offline;
        this.output = output;
    }

    public async Task Forward(RpcMessage message)
    {
        try
        {
            if (message.Method == "initialize")
            {
                await Initialize(message);
                return;
            }

            await Send(message);
        }
        catch (Exception error)
        {
            Reply(message, "The connection to the Unity Editor failed: " + error.Message +
                           " The request may have been executed; check the state before retrying.");
        }
    }

    // Editor が開いていない場合や起動中の場合も、クライアントの時間切れになる前に応答する
    private async Task Initialize(RpcMessage message)
    {
        initialize = message;
        editor.Forget(editor.SessionId);
        try
        {
            output.Write(await editor.Initialize(message.Json, InitializeTimeout));
        }
        catch (Exception)
        {
            Reply(message, UnavailableReason());
        }

        if (Interlocked.Exchange(ref watching, 1) == 0)
        {
            _ = Task.Run(Watch);
        }
    }

    private async Task Send(RpcMessage message)
    {
        // 一覧は接続の直後に要求されるため、長く待たせない
        var wait = message.Method != null && message.Method.EndsWith("/list", StringComparison.Ordinal) ? 10 : 120;
        var deadline = DateTime.UtcNow.AddSeconds(wait);
        while (true)
        {
            var session = editor.SessionId;
            if (session != null || initialize == null)
            {
                if (await TrySend(message, session, true))
                {
                    return;
                }
            }
            else if (!message.HasId)
            {
                // つながった時点で初期化の通知は送り直すため、ここでは捨ててよい
                return;
            }
            else if (editor.IsEditorOpen() && await TryConnect())
            {
                continue;
            }

            if (DateTime.UtcNow >= deadline || !editor.IsEditorOpen())
            {
                Reply(message, UnavailableReason());
                return;
            }

            await Task.Delay(1000);
        }
    }

    // Editor に届かなかった場合と、セッションが消えていた場合は false（送り直してよい）
    private async Task<bool> TrySend(RpcMessage message, string session, bool resendIfLost)
    {
        try
        {
            using (var response = await editor.PostAsync(message.Json, session))
            {
                if (session != null && EditorConnection.IsSessionLost(response))
                {
                    return await Resend(message, session, response, resendIfLost);
                }

                await WriteResponse(message, response);
                return true;
            }
        }
        catch (Exception error) when (EditorConnection.FailedToConnect(error))
        {
            return false;
        }
    }

    private async Task<bool> Resend(RpcMessage message, string session, HttpResponseMessage response, bool allowed)
    {
        if (allowed)
        {
            editor.Forget(session);
            return await TryConnect() && await TrySend(message, editor.SessionId, false);
        }

        // サーバーのエラーには要求の id が付かないことがあり、そのまま送るとクライアントが待ち続ける
        Reply(message, "The Unity Editor rejected the request: " + await response.Content.ReadAsStringAsync());
        return true;
    }

    private async Task<bool> TryConnect()
    {
        await connecting.WaitAsync();
        try
        {
            if (editor.SessionId != null)
            {
                return true;
            }

            await editor.Initialize(initialize.Json, InitializeTimeout);
            if (editor.SessionId == null)
            {
                return false;
            }

            await editor.NotifyInitialized(InitializeTimeout);
            output.Write(ToolsChanged);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            connecting.Release();
        }
    }

    // つながっていなければつなぎ直し、つながっている間はサーバーからの通知を受け取り続ける
    private async Task Watch()
    {
        while (true)
        {
            if (editor.SessionId != null || await TryConnect())
            {
                await Listen(editor.SessionId);
            }

            await Task.Delay(2000);
        }
    }

    private async Task Listen(string session)
    {
        try
        {
            using (var response = await editor.OpenStream(session))
            {
                if (EditorConnection.IsSessionLost(response))
                {
                    editor.Forget(session);
                    return;
                }

                NotifyIfReconnected(response);
                using (var reader = new StreamReader(await response.Content.ReadAsStreamAsync()))
                {
                    string line;
                    while ((line = await reader.ReadLineAsync()) != null)
                    {
                        output.Write(EventData(line));
                    }
                }
            }
        }
        catch (Exception)
        {
            // Editor の再起動中など。Watch が少し待ってつなぎ直す
        }
    }

    // 通知の経路がつなぎ直されたのは、Editor が再起動していた（リロード中など）ということ。
    // その間の tools/list には覚えておいた一覧で答えているため、クライアントに取り直させる
    private void NotifyIfReconnected(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            return;
        }

        if (hasOpenedStream)
        {
            output.Write(ToolsChanged);
        }

        hasOpenedStream = true;
    }

    private async Task WriteResponse(RpcMessage message, HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var isStream = response.Content.Headers.ContentType?.MediaType == "text/event-stream";
        IEnumerable<string> messages = isStream ? Array.ConvertAll(body.Split('\n'), EventData) : new[] { body };
        foreach (var json in messages)
        {
            output.Write(json);
            if (message.Method == "tools/list" && json.Length > 0)
            {
                offline.RememberTools(json);
            }
        }
    }

    private static string EventData(string line)
    {
        return line.StartsWith("data:", StringComparison.Ordinal) ? line.Substring(5) : string.Empty;
    }

    private void Reply(RpcMessage message, string reason)
    {
        if (message.HasId)
        {
            output.Write(offline.Create(message, reason));
        }
    }

    private string UnavailableReason()
    {
        return editor.IsEditorOpen()
            ? "The Unity Editor is starting, compiling or busy. Wait a little and try again."
            : "The Unity project is not open in the Editor. Ask the user to open it; the tools connect automatically.";
    }
}
