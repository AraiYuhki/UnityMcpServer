using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;

namespace UnityMcp.Tools.Package
{
    /// <summary>
    /// Package Manager の要求が終わるまで、Editor を止めずに待つ。
    /// </summary>
    public static class PackageRequestAwaiter
    {
        private const int TimeoutMs = 180000;

        public static async Task<T> Wait<T>(T request) where T : Request
        {
            var completion = new TaskCompletionSource<bool>();
            void Poll()
            {
                if (request.IsCompleted)
                {
                    completion.TrySetResult(true);
                }
            }

            EditorApplication.update += Poll;
            try
            {
                var finished = await Task.WhenAny(completion.Task, Task.Delay(TimeoutMs));
                if (finished != completion.Task)
                {
                    throw new TimeoutException("Package Manager did not answer within 3 minutes.");
                }
            }
            finally
            {
                EditorApplication.update -= Poll;
            }

            if (request.Status == StatusCode.Failure)
            {
                throw new InvalidOperationException($"Package Manager: {request.Error?.message}");
            }

            return request;
        }
    }
}
