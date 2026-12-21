using System;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Tools.Editor
{
    /// <summary>
    /// プレイヤーループを能動的に駆動するための共通処理。
    /// エディタが非フォーカスだとPlayが自動で進まないことがあるため、
    /// フレーム待ち・押しっぱなしの保持は必ずこのクラス経由で行う。
    /// </summary>
    public static class PlayerLoopDriver
    {
        private const int FrameTimeoutMs = 5000;

        /// <summary>
        /// プレイヤーループが次のフレームへ進むまで待機する。
        /// <para>
        /// 一時停止中は1フレームだけ再開し、進んだら止め直す。<see cref="EditorApplication.Step"/> による
        /// コマ送りでは Input System がキューのイベントを処理せず、注入した入力が再開するまで届かないため。
        /// </para>
        /// </summary>
        public static async Task WaitForNextFrameAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
            var startFrame = Time.frameCount;
            var wasPaused = EditorApplication.isPaused;

            void Finish()
            {
                EditorApplication.update -= OnUpdate;
                if (wasPaused && EditorApplication.isPlaying)
                {
                    EditorApplication.isPaused = true;
                }
            }

            void OnUpdate()
            {
                if (Time.frameCount <= startFrame)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    return;
                }

                Finish();
                tcs.TrySetResult(true);
            }

            EditorApplication.update += OnUpdate;
            if (wasPaused)
            {
                EditorApplication.isPaused = false;
            }

            EditorApplication.QueuePlayerLoopUpdate();

            var completed = await Task.WhenAny(tcs.Task, Task.Delay(FrameTimeoutMs));
            if (completed == tcs.Task)
            {
                return;
            }

            Finish();
            throw new TimeoutException(
                "Timed out waiting for the player loop to advance. Is Play Mode running and the editor not throttled?");
        }

        /// <summary>
        /// 指定ミリ秒のあいだフレームを進め続ける。押しっぱなし入力の保持に使う。
        /// </summary>
        /// <param name="durationMs">保持する時間（ミリ秒）</param>
        public static async Task HoldAsync(int durationMs)
        {
            if (durationMs <= 0)
            {
                await WaitForNextFrameAsync();
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.ElapsedMilliseconds < durationMs)
            {
                await WaitForNextFrameAsync();
            }
        }
    }
}
