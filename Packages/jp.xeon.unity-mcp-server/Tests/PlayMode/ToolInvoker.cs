using System.Collections;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace UnityMcp.PlayModeTests
{
    /// <summary>
    /// MCP経由と同じJSON引数でツールを呼び、終わるまでフレームを進める。
    /// </summary>
    internal class ToolInvoker
    {
        private Task<object> task;

        public JObject Result => JObject.FromObject(task.Result);

        public IEnumerator Invoke(IMcpTool tool, object args)
        {
            task = tool.Execute(JObject.FromObject(args).ToString());
            while (!task.IsCompleted)
            {
                yield return null;
            }

            // 失敗は例外としてテストへ伝える
            task.GetAwaiter().GetResult();
        }
    }
}
