using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityMcp.Transport
{
    /// <summary>
    /// セッションごとに開いている GET のイベントストリーム。サーバーからの通知を送るのに使う。
    /// </summary>
    public static class SessionStreams
    {
        private static readonly object Gate = new();
        private static readonly Dictionary<string, List<SseWriter>> Streams = new();

        public static void Register(string sessionId, SseWriter writer)
        {
            lock (Gate)
            {
                if (!Streams.TryGetValue(sessionId, out var writers))
                {
                    writers = new List<SseWriter>();
                    Streams[sessionId] = writers;
                }

                writers.Add(writer);
            }
        }

        public static void Unregister(string sessionId, SseWriter writer)
        {
            lock (Gate)
            {
                if (Streams.TryGetValue(sessionId, out var writers) && writers.Remove(writer) && writers.Count == 0)
                {
                    Streams.Remove(sessionId);
                }
            }
        }

        /// <summary>通知を送れたら true。ストリームが開いていなければ false</summary>
        public static bool Notify(string sessionId, string method)
        {
            var message = "{\"jsonrpc\":\"2.0\",\"method\":\"" + method + "\"}";
            lock (Gate)
            {
                if (sessionId == null || !Streams.TryGetValue(sessionId, out var writers))
                {
                    return false;
                }

                return writers.ToArray().Count(writer => TryWrite(sessionId, writer, message)) > 0;
            }
        }

        private static bool TryWrite(string sessionId, SseWriter writer, string message)
        {
            try
            {
                writer.WriteEvent(message);
                return true;
            }
            catch (Exception)
            {
                // 切断済みのストリームは捨てる
                Unregister(sessionId, writer);
                return false;
            }
        }
    }
}
