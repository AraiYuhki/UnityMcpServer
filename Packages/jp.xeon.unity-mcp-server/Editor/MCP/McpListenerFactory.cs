using System;
using System.Net;
using System.Net.Sockets;

namespace UnityMcp
{
    /// <summary>
    /// 待ち受けを開始する。希望のポートが使えなければ、空いているポートへ切り替える。
    /// </summary>
    public static class McpListenerFactory
    {
        /// <param name="waitForPreferred">直前に自分で閉じたポートを使い直すときに true。閉じた直後はまだ使えないことがある</param>
        public static HttpListener Start(int preferredPort, out int port, bool waitForPreferred = false)
        {
            var attempts = waitForPreferred ? 10 : 1;
            HttpListener listener = null;
            string error = null;
            for (var i = 0; i < attempts && listener == null; i++)
            {
                if (i > 0)
                {
                    System.Threading.Thread.Sleep(200);
                }

                TryStart(preferredPort, out listener, out error);
            }

            if (listener != null)
            {
                port = preferredPort;
                return listener;
            }

            if (McpPortSelector.TryPickAvailablePort(out port) && TryStart(port, out listener, out _))
            {
                return listener;
            }

            throw new InvalidOperationException($"Could not listen on port {preferredPort}: {error}");
        }

        private static bool TryStart(int port, out HttpListener listener, out string error)
        {
            listener = new HttpListener();
            try
            {
                listener.Prefixes.Add($"http://localhost:{port}/mcp/");
                listener.Start();
                error = null;
                return true;
            }
            catch (Exception e) when (e is HttpListenerException or SocketException)
            {
                error = e.Message;
                listener.Close();
                listener = null;
                return false;
            }
        }
    }
}
