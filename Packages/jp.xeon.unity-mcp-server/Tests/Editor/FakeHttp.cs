using System;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace UnityMcp.Tests
{
    /// <summary>
    /// テスト用の最小限の HTTP/1.1。1接続で1要求を読み、応答したら閉じる。
    /// </summary>
    internal static class FakeHttp
    {
        public static (string Method, string SessionId, string Body) Read(NetworkStream stream)
        {
            var header = new StringBuilder();
            while (!header.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
            {
                var value = stream.ReadByte();
                if (value < 0)
                {
                    break;
                }

                header.Append((char)value);
            }

            var lines = header.ToString().Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            var method = lines.Length > 0 ? lines[0].Split(' ')[0] : string.Empty;
            var length = 0;
            string session = null;
            foreach (var line in lines)
            {
                length = HeaderValue(line, "content-length") is { } text ? int.Parse(text) : length;
                session = HeaderValue(line, "mcp-session-id") ?? session;
            }

            var body = new byte[length];
            var read = 0;
            while (read < length)
            {
                read += stream.Read(body, read, length - read);
            }

            return (method, session, Encoding.UTF8.GetString(body));
        }

        public static void Write(NetworkStream stream, int status, string json, string sessionId)
        {
            var body = Encoding.UTF8.GetBytes(json);
            var header = $"HTTP/1.1 {status} X\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n" +
                         (sessionId == null ? string.Empty : $"Mcp-Session-Id: {sessionId}\r\n") + "\r\n";
            var bytes = Encoding.ASCII.GetBytes(header);
            stream.Write(bytes, 0, bytes.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private static string HeaderValue(string line, string name)
        {
            var colon = line.IndexOf(':');
            return colon > 0 && line.Substring(0, colon).Trim().Equals(name, StringComparison.OrdinalIgnoreCase)
                ? line.Substring(colon + 1).Trim()
                : null;
        }
    }
}
