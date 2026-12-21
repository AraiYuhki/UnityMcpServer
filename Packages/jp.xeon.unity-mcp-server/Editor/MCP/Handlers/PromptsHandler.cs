using System.Linq;
using Newtonsoft.Json.Linq;
using UnityMcp.JsonRpc;

namespace UnityMcp.Handlers
{
    /// <summary>
    /// MCP の prompts。クライアントではスラッシュコマンドなどとして表示される、定型の作業手順。
    /// </summary>
    public class PromptsHandler
    {
        private static readonly (string Name, string Description, string Argument, string Template)[] Prompts =
        {
            ("fix_compile_errors", "Fix compile errors until verify_changes passes", null,
                "Call get_compile_errors. Fix each error in the scripts (check fixes with validate_script before saving), " +
                "then call verify_changes. Repeat until the verdict is 'passed', and summarize what you changed."),
            ("build_scene", "Build something in the open scene with build_objects", "what",
                "Build this in the open scene: {0}\n" +
                "Use build_objects (one call for the whole hierarchy). Make sprites with create_sprite and materials with " +
                "create_material when needed. Do not write scripts that create or lay out these objects at runtime. " +
                "Save the scene, then check the result with take_screenshot."),
            ("playtest", "Play the game at random and report errors", "focus",
                "Playtest the open scene. Focus: {0}\n" +
                "Enter Play Mode, call get_interactables, then run_monkey_test (about 50 steps). If it finds an error, " +
                "replay the saved scenario with run_scenario, find the cause in the scripts and report it. Exit Play Mode at the end."),
            ("profile", "Find what makes the game slow", "scenario",
                "Find performance problems. Situation to measure: {0}\n" +
                "Load the tools with load_tools ['profiling'] if needed. Enter Play Mode, reproduce the situation, " +
                "call profile_frames, and explain the top markers, GC allocation and draw calls, with concrete fixes.")
        };

        public JsonRpcResponse List(JsonRpcRequest request)
        {
            var prompts = Prompts.Select(p =>
            {
                var prompt = new JObject { ["name"] = p.Name, ["description"] = p.Description };
                if (p.Argument != null)
                {
                    prompt["arguments"] = new JArray(new JObject { ["name"] = p.Argument, ["required"] = false });
                }

                return prompt;
            });
            return JsonRpcResponse.Success(request.Id, new JObject { ["prompts"] = new JArray(prompts) });
        }

        public JsonRpcResponse Get(JsonRpcRequest request)
        {
            var name = request.Params?.Value<string>("name");
            var prompt = Prompts.FirstOrDefault(p => p.Name == name);
            if (prompt.Name == null)
            {
                return JsonRpcResponse.Failure(request.Id, new JsonRpcError
                {
                    Code = JsonRpcErrorCodes.InvalidParams,
                    Message = $"Unknown prompt: {name}"
                });
            }

            var argument = prompt.Argument == null ? null : request.Params?["arguments"]?.Value<string>(prompt.Argument);
            var text = string.Format(prompt.Template, string.IsNullOrWhiteSpace(argument) ? "(not specified)" : argument);
            var message = new JObject
            {
                ["role"] = "user",
                ["content"] = new JObject { ["type"] = "text", ["text"] = text }
            };
            return JsonRpcResponse.Success(request.Id, new JObject
            {
                ["description"] = prompt.Description,
                ["messages"] = new JArray(message)
            });
        }
    }
}
