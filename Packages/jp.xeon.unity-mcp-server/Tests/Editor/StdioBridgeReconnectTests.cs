using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityMcp.Auth.Clients;

namespace UnityMcp.Tests
{
    /// <summary>
    /// Editor を再起動してセッションが消えたときに、中継プログラムが黙って初期化し直すことを確かめる。
    /// 本物のサーバーを再起動すると利用者の接続も切れるため、偽のサーバーを相手にする。
    /// 偽のサーバーは TcpListener で作る（Mono の HttpListener は、待ち受け中に閉じるとメインスレッドごと止まることがある）
    /// </summary>
    public class StdioBridgeReconnectTests
    {
        private const string InitializeRequest = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{}}";

        private string root;
        private TcpListener listener;
        private int port;
        private int initializeCount;
        private bool answersStreams;
        private string toolsList;

        [SetUp]
        public void SetUp()
        {
            // NUnit はクラスのインスタンスをテスト間で使い回す
            initializeCount = 0;
            answersStreams = false;
            toolsList = "{\"tools\":[]}";
            root = Path.Combine(Path.GetTempPath(), "UnityMcpBridge_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Library", "UnityMcp"));
            Directory.CreateDirectory(Path.Combine(root, "UserSettings"));
            File.WriteAllText(Path.Combine(root, "UserSettings", "UnityMcpAuthToken"), "token");
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            port = ((IPEndPoint)listener.LocalEndpoint).Port;
            File.WriteAllText(Path.Combine(root, "Library", "UnityMcp", "endpoint.txt"), $"http://127.0.0.1:{port}/mcp/");
            listener.Stop();
        }

        [TearDown]
        public void TearDown()
        {
            listener.Stop();
            Directory.Delete(root, true);
        }

        [Test]
        public void ReinitializesWhenTheSessionIsGone()
        {
            StartServer();
            using (var process = StartBridge())
            {
                Send(process, InitializeRequest);
                ReadReply(process, 1);
                Send(process, "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"ping\"}");
                var reply = ReadReply(process, 2);
                Close(process);

                Assert.IsNotNull(reply["result"], reply.ToString());
                Assert.AreEqual(2, initializeCount);
            }
        }

        // クライアントを Editor より先に起動した場合。初期化は成功させ、開いたら自動でつなぐ
        [Test]
        public void AnswersWhileTheEditorIsClosedAndConnectsLater()
        {
            using (var process = StartBridge())
            {
                Send(process, InitializeRequest);
                Assert.IsNotNull(ReadReply(process, 1)["result"]["protocolVersion"]);
                Send(process, "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"check_status\"}}");
                Assert.IsTrue((bool)ReadReply(process, 2)["result"]["isError"]);

                // 最初のセッションは偽のサーバーが拒否するため、つなぎ直しまで通る
                StartServer();
                ReadUntil(process, message => (string)message["method"] == "notifications/tools/list_changed");
                Send(process, "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"ping\"}");
                var reply = ReadReply(process, 3);
                Close(process);

                Assert.IsNotNull(reply["result"], reply.ToString());
            }
        }

        // Editor がリロードすると通知の経路が切れる。その間の一覧は古いので、つなぎ直したら取り直させる
        [Test]
        public void NotifiesToolsChangedWhenTheStreamReconnects()
        {
            answersStreams = true;
            StartServer();
            using (var process = StartBridge())
            {
                Send(process, InitializeRequest);
                ReadReply(process, 1);

                // 偽のサーバーは通知の経路をすぐ閉じるため、つなぎ直しが起きる
                var notice = ReadUntil(process, message => (string)message["method"] == "notifications/tools/list_changed");
                Close(process);

                Assert.IsNotNull(notice);
            }
        }

        // つながらない間は、共有のファイルではなく、このクライアントが受け取った一覧を返す
        [Test]
        public void AnswersWithItsOwnToolListWhileTheEditorIsAway()
        {
            File.WriteAllText(Path.Combine(root, "Library", "UnityMcp", "tools-list.json"), "{\"tools\":[{\"name\":\"other_client\"}]}");
            toolsList = "{\"tools\":[{\"name\":\"loaded_here\"}]}";
            StartServer();
            using (var process = StartBridge())
            {
                Send(process, InitializeRequest);
                ReadReply(process, 1);
                Send(process, "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
                ReadReply(process, 2);

                PointToClosedPort();
                Send(process, "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/list\"}");
                var reply = ReadReply(process, 3);
                Close(process);

                Assert.AreEqual("loaded_here", (string)reply["result"]["tools"][0]["name"], reply.ToString());
            }
        }

        private Process StartBridge()
        {
            var (command, args) = StdioBridge.Prepare();
            return Process.Start(new ProcessStartInfo(command, $"\"{args[0]}\" \"{root}\"")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8,
                CreateNoWindow = true
            });
        }

        private void StartServer()
        {
            listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            new Thread(Serve) { IsBackground = true }.Start();
        }

        // Editor が閉じた状態にする。待ち受け中の別スレッドから閉じると、Mono では閉じきらずに
        // 接続を受け付け続けることがあるため、中継プログラムが毎回読む接続先を空いているポートへ向ける
        private void PointToClosedPort()
        {
            var unused = new TcpListener(IPAddress.Loopback, 0);
            unused.Start();
            var closedPort = ((IPEndPoint)unused.LocalEndpoint).Port;
            unused.Stop();
            File.WriteAllText(Path.Combine(root, "Library", "UnityMcp", "endpoint.txt"), $"http://127.0.0.1:{closedPort}/mcp/");
        }

        private static void Send(Process process, string json)
        {
            process.StandardInput.WriteLine(json);
        }

        private static void Close(Process process)
        {
            process.StandardInput.Close();
            process.WaitForExit(5000);
        }

        private static JObject ReadReply(Process process, int id)
        {
            return ReadUntil(process, message => (int?)message["id"] == id);
        }

        // 途中に届く通知は読み飛ばす
        private static JObject ReadUntil(Process process, Func<JObject, bool> isWanted)
        {
            JObject message;
            do
            {
                message = JObject.Parse(ReadLine(process));
            }
            while (!isWanted(message));

            return message;
        }

        private static string ReadLine(Process process)
        {
            var line = process.StandardOutput.ReadLineAsync();
            Assert.IsTrue(line.Wait(TimeSpan.FromSeconds(20)), "The bridge did not answer.");
            return line.Result;
        }

        // 最初のセッションは、初期化の直後に消えたことにする（Editor の再起動と同じ 400 を返す）
        private void Serve()
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    return;
                }

                using (client)
                {
                    Respond(client.GetStream());
                }
            }
        }

        private void Respond(NetworkStream stream)
        {
            var (method, session, body) = FakeHttp.Read(stream);
            if (method == "GET")
            {
                FakeHttp.Write(stream, answersStreams ? 200 : 405, string.Empty, null);
                return;
            }

            var message = JObject.Parse(body);
            var id = message["id"];
            if ((string)message["method"] == "initialize")
            {
                initializeCount++;
                FakeHttp.Write(stream, 200, "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":{}}", "session-" + initializeCount);
                return;
            }

            if ((string)message["method"] == "tools/list")
            {
                FakeHttp.Write(stream, 200, "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":" + toolsList + "}", null);
                return;
            }

            if (session != "session-2")
            {
                FakeHttp.Write(stream, 400, "{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32002,\"message\":\"Invalid session\"}}", null);
                return;
            }

            FakeHttp.Write(stream, id == null ? 202 : 200, id == null ? string.Empty : "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":{}}", null);
        }
    }
}
