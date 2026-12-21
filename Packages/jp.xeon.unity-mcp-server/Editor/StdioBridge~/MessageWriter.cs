using System.IO;
using System.Text;
using System.Text.Json;

/// <summary>標準出力へ、1メッセージ1行で書く。複数のスレッドから呼べる</summary>
internal sealed class MessageWriter
{
    private readonly object gate = new object();
    private readonly StreamWriter writer;

    public MessageWriter(Stream output)
    {
        writer = new StreamWriter(output, new UTF8Encoding(false)) { AutoFlush = true };
    }

    public void Write(string json)
    {
        json = json.Trim();
        if (json.Length == 0)
        {
            return;
        }

        if (json.IndexOf('\n') >= 0 || json.IndexOf('\r') >= 0)
        {
            using (var document = JsonDocument.Parse(json))
            {
                json = JsonSerializer.Serialize(document.RootElement);
            }
        }

        lock (gate)
        {
            writer.Write(json + "\n");
        }
    }
}
