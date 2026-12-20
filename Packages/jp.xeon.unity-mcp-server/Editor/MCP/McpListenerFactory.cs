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
        public static HttpListener Start(int preferredPort, out int port)
        {
            if (TryStart(preferredPort, out var listener, out var error))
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
