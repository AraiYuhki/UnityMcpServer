using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityMcp
{
    /// <summary>
    /// 複数のMCPクライアントを同時に扱うため、セッションIDごとにセッションとルーターを管理する。
    /// 上限を超えた場合は最後に使われてから最も時間が経ったセッションを破棄する。
    /// スレッドプールからも呼ばれるため全操作をロックする。
    /// </summary>
    public class McpSessionRegistry
    {
        public const int DefaultMaxSessions = 32;

        private readonly object gate = new object();
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        private readonly int maxSessions;
        private long useCounter;

        private class Entry
        {
            public McpMethodRouter Router;
            public long LastUsed;
        }

        public McpSessionRegistry(int maxSessions = DefaultMaxSessions)
        {
            if (maxSessions < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSessions));
            }

            this.maxSessions = maxSessions;
        }

        public int Count
        {
            get
            {
                lock (gate)
                {
                    return entries.Count;
                }
            }
        }

        /// <summary>
        /// 新しいセッションを作成して登録する。
        /// </summary>
        public McpMethodRouter Create()
        {
            return Add(new McpSession());
        }

        /// <summary>
        /// ドメインリロード後に、保存しておいたセッションIDをReady状態で復元する。
        /// </summary>
        public McpMethodRouter Restore(string sessionId)
        {
            var session = new McpSession(sessionId);
            session.Restore();
            return Add(session);
        }

        /// <summary>
        /// セッションIDからルーターを取得し、使用順を更新する。IDが無い・未登録なら false。
        /// </summary>
        public bool TryGet(string sessionId, out McpMethodRouter router)
        {
            router = null;
            if (string.IsNullOrEmpty(sessionId))
            {
                return false;
            }

            lock (gate)
            {
                if (!entries.TryGetValue(sessionId, out var entry))
                {
                    return false;
                }

                entry.LastUsed = ++useCounter;
                router = entry.Router;
                return true;
            }
        }

        public bool Remove(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId))
            {
                return false;
            }

            lock (gate)
            {
                return entries.Remove(sessionId);
            }
        }

        public string[] SnapshotIds()
        {
            lock (gate)
            {
                return entries.Keys.ToArray();
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                entries.Clear();
            }
        }

        private McpMethodRouter Add(McpSession session)
        {
            lock (gate)
            {
                EvictLeastRecentlyUsedIfFull();
                var router = new McpMethodRouter(session);
                entries[session.SessionId] = new Entry { Router = router, LastUsed = ++useCounter };
                return router;
            }
        }

        private void EvictLeastRecentlyUsedIfFull()
        {
            if (entries.Count < maxSessions)
            {
                return;
            }

            var oldest = entries.OrderBy(pair => pair.Value.LastUsed).First().Key;
            entries.Remove(oldest);
        }
    }
}
// touch
