// Unity MCP Server の stdio 中継。stdio でしか MCP サーバーを起動できないクライアント用。
// 標準入力の JSON-RPC を Editor 内の HTTP サーバーへ送り、応答とサーバーからの通知を標準出力へ書く。
// Editor が開いていなくても初期化には応答し、開いた時点で自動でつなぐ。
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var projectRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        var output = new MessageWriter(Console.OpenStandardOutput());
        var relay = new Relay(new EditorConnection(projectRoot), new OfflineReplies(projectRoot), output);

        string line;
        while ((line = await input.ReadLineAsync()) != null)
        {
            var message = RpcMessage.TryParse(line);
            if (message == null)
            {
                continue;
            }

            if (message.Method == "initialize" || !message.HasId)
            {
                // 初期化と通知は届いた順に送る
                await relay.Forward(message);
                continue;
            }

            _ = Task.Run(() => relay.Forward(message));
        }

        return 0;
    }
}
