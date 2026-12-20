using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// 自動操作の間に出たエラーを集める。batchmodeでも動くよう、Consoleのキャッシュは使わない。
    /// </summary>
    internal sealed class ErrorMonitor : IDisposable
    {
        private readonly List<string> pending = new();

        public ErrorMonitor()
        {
            Application.logMessageReceived += OnLog;
        }

        /// <summary>前回の呼び出し以降のエラーを返す</summary>
        public List<string> Drain()
        {
            var result = new List<string>(pending);
            pending.Clear();
            return result;
        }

        public void Dispose()
        {
            Application.logMessageReceived -= OnLog;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert)
            {
                // 発生箇所が分かるように、スタックトレースの先頭行を添える
                pending.Add($"{condition} @ {stackTrace.Split('\n')[0].Trim()}");
            }
        }
    }
}
