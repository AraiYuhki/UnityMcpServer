using System.Text.Json;

/// <summary>クライアントから届いた JSON-RPC の1メッセージ</summary>
internal sealed class RpcMessage
{
    private RpcMessage(string json, string method, string id)
    {
        Json = json;
        Method = method;
        Id = id;
    }

    public string Json { get; }

    public string Method { get; }

    /// <summary>JSON のままの id。通知では null</summary>
    public string Id { get; }

    public bool HasId => Id != null;

    /// <summary>空行や壊れた JSON では null</summary>
    public static RpcMessage TryParse(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            using (var document = JsonDocument.Parse(line))
            {
                var root = document.RootElement;
                var method = root.TryGetProperty("method", out var value) ? value.GetString() : null;
                var id = root.TryGetProperty("id", out var idValue) ? idValue.GetRawText() : null;
                return new RpcMessage(line, method, id);
            }
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>このメッセージへの成功の応答を作る</summary>
    public string Result(string resultJson)
    {
        return "{\"jsonrpc\":\"2.0\",\"id\":" + Id + ",\"result\":" + resultJson + "}";
    }

    /// <summary>このメッセージへのエラーの応答を作る</summary>
    public string Error(string reason)
    {
        return "{\"jsonrpc\":\"2.0\",\"id\":" + Id + ",\"error\":{\"code\":-32603,\"message\":" + JsonSerializer.Serialize(reason) + "}}";
    }
}
