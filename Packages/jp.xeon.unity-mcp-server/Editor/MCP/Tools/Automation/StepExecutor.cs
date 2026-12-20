using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityMcp.Models;
using UnityMcp.Tools.Editor;
using UnityMcp.Tools.Scene;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// シナリオの1手順を実行して、成否を判定する。
    /// </summary>
    internal static class StepExecutor
    {
        // ドメインリロードで実行中のシナリオが失われるもの、長時間かかるもの、自分自身
        private static readonly HashSet<string> Unsupported = new()
        {
            "enter_play_mode", "exit_play_mode", "compile_and_wait", "verify_changes", "run_editmode_tests",
            "run_playmode_tests", "build_project", "import_asset", "create_script", "run_scenario", "run_monkey_test"
        };

        /// <summary>失敗した理由を返す。成功ならnull。warningには注意点が入る。</summary>
        public static async Task<(string Error, string Warning)> Run(ScenarioStep step)
        {
            try
            {
                RequireRunnable(step.Tool);
                var arguments = step.Args?.ToString(Formatting.None) ?? "{}";
                var result = await McpToolRouter.Execute(step.Tool, arguments);
                return Judge(result);
            }
            catch (Exception exception)
            {
                return (exception.Message, null);
            }
        }

        public static async Task AdvanceFrames(int count)
        {
            for (var i = 0; i < count && EditorApplication.isPlaying; i++)
            {
                await PlayerLoopDriver.WaitForNextFrameAsync();
            }
        }

        /// <summary>画面を保存してパスを返す。撮れない場合はnull。</summary>
        public static async Task<string> TryCapture()
        {
            if (!EditorApplication.isPlaying)
            {
                return null;
            }

            try
            {
                var result = (CallToolResult)await new TakeScreenshot()
                    .Execute("{\"view\":\"game\",\"includeUi\":true,\"width\":960,\"height\":540}");
                return ScenarioFiles.SaveScreenshot(result.Content.OfType<ImageContent>().First().Data);
            }
            catch (InvalidOperationException)
            {
                // カメラの無いシーンなど。撮影できないことは判定に影響しない
                return null;
            }
        }

        private static void RequireRunnable(string tool)
        {
            if (Unsupported.Contains(tool))
            {
                throw new InvalidOperationException($"'{tool}' cannot be a scenario step.");
            }

            if (!ToolAvailability.IsEnabled(tool))
            {
                throw new InvalidOperationException($"Tool '{tool}' is disabled.");
            }
        }

        private static (string Error, string Warning) Judge(object result)
        {
            if (result is CallToolResult call)
            {
                var text = call.Content.OfType<TextContent>().FirstOrDefault()?.Text;
                return (call.IsError ? text ?? "The tool failed." : null, null);
            }

            var json = result == null ? new JObject() : JObject.FromObject(result);
            if (json.Value<bool?>("met") == false)
            {
                return ($"Condition not met. Actual: {json["actual"]?.ToString(Formatting.None)}", null);
            }

            return (null, json.Value<string>("warning"));
        }
    }
}
