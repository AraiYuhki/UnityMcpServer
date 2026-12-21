using System;
using System.IO;
using System.Text.Json;

/// <summary>Editor につながらない間の応答を作る。前回のツール一覧を覚えておき、つながらない間も一覧を返す</summary>
/// <remarks>
/// ファイルは同じプロジェクトにつなぐ全クライアントで共有されるため、ほかのクライアントの一覧が入っていることがある。
/// このクライアントが受け取った一覧があればそちらを返し、ファイルは起動直後で一覧をまだ持たないときだけ使う。
/// </remarks>
internal sealed class OfflineReplies
{
    private readonly string toolsPath;
    private volatile string rememberedTools;

    public OfflineReplies(string projectRoot)
    {
        toolsPath = Path.Combine(projectRoot, "Library", "UnityMcp", "tools-list.json");
    }

    /// <summary>tools/list の応答を覚える</summary>
    public void RememberTools(string responseJson)
    {
        try
        {
            using (var document = JsonDocument.Parse(responseJson))
            {
                if (document.RootElement.TryGetProperty("result", out var result))
                {
                    rememberedTools = result.GetRawText();
                    File.WriteAllText(toolsPath, rememberedTools);
                }
            }
        }
        catch (Exception error) when (error is JsonException || error is IOException || error is UnauthorizedAccessException)
        {
            // 覚えられなくても、つながっている間の動作には影響しない
        }
    }

    public string Create(RpcMessage message, string reason)
    {
        switch (message.Method)
        {
            case "initialize":
                return message.Result(InitializeResult(message, reason));
            case "tools/list":
                return message.Result(LoadTools());
            case "prompts/list":
                return message.Result("{\"prompts\":[]}");
            case "resources/list":
                return message.Result("{\"resources\":[]}");
            case "ping":
                return message.Result("{}");
            case "tools/call":
                return message.Result("{\"isError\":true,\"content\":[{\"type\":\"text\",\"text\":" + JsonSerializer.Serialize(reason) + "}]}");
            default:
                return message.Error(reason);
        }
    }

    private static string InitializeResult(RpcMessage message, string reason)
    {
        return "{\"protocolVersion\":" + JsonSerializer.Serialize(RequestedVersion(message)) +
               ",\"capabilities\":{\"tools\":{\"listChanged\":true},\"resources\":{},\"prompts\":{}}" +
               ",\"serverInfo\":{\"name\":\"unity-mcp-server\",\"version\":\"offline\"}" +
               ",\"instructions\":" + JsonSerializer.Serialize(reason) + "}";
    }

    private static string RequestedVersion(RpcMessage message)
    {
        using (var document = JsonDocument.Parse(message.Json))
        {
            var known = document.RootElement.TryGetProperty("params", out var parameters)
                        && parameters.TryGetProperty("protocolVersion", out _);
            return known ? parameters.GetProperty("protocolVersion").GetString() : "2025-03-26";
        }
    }

    private string LoadTools()
    {
        if (rememberedTools != null)
        {
            return rememberedTools;
        }

        try
        {
            return File.ReadAllText(toolsPath);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return "{\"tools\":[]}";
        }
    }
}
