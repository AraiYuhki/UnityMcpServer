using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityMcp.Tools.Asset;

namespace UnityMcp.Tools.Animation
{
    /// <summary>
    /// パラメータ・ステート・遷移を指定して Animator Controller を作る。上書きでは GUID を保つ。
    /// </summary>
    public class CreateAnimatorController : IMcpTool
    {
        public string Name => "create_animator_controller";

        public string Description =>
            "Create an Animator Controller with parameters, states (each with a clip) and transitions with conditions. " +
            "'from' can be 'Any'. Assign it with build_objects: {type:'Animator', properties:{controller:'<path>'}}.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\",\"description\":\"'Assets/....controller'\"}," +
            "\"parameters\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"name\":{\"type\":\"string\"}," +
            "\"type\":{\"type\":\"string\",\"enum\":[\"Float\",\"Int\",\"Bool\",\"Trigger\"]},\"default\":{}}}}," +
            "\"states\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"name\":{\"type\":\"string\"}," +
            "\"clip\":{\"type\":\"string\"},\"speed\":{\"type\":\"number\"}}}}," +
            "\"defaultState\":{\"type\":\"string\",\"description\":\"First state if omitted\"}," +
            "\"transitions\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{" +
            "\"from\":{\"type\":\"string\"},\"to\":{\"type\":\"string\"},\"duration\":{\"type\":\"number\"}," +
            "\"exitTime\":{\"type\":\"number\",\"description\":\"Wait until this normalized time; omit for none\"}," +
            "\"conditions\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"parameter\":{\"type\":\"string\"}," +
            "\"mode\":{\"type\":\"string\",\"enum\":[\"If\",\"IfNot\",\"Greater\",\"Less\",\"Equals\",\"NotEqual\"]}," +
            "\"threshold\":{\"type\":\"number\"}}}}}}}," +
            "\"overwrite\":{\"type\":\"boolean\"}" +
            "},\"required\":[\"path\",\"states\"]}";

        public Task<object> Execute(string args)
        {
            var p = JsonConvert.DeserializeObject<ControllerArgs>(args ?? "{}") ?? new ControllerArgs();
            AssetWriter.RequireNew(p.Path, ".controller", p.Overwrite);
            if (p.States == null || p.States.Count == 0)
            {
                throw new InvalidOperationException("states needs at least one state.");
            }

            var controller = OpenEmpty(p.Path);
            p.Parameters?.ForEach(parameter => AddParameter(controller, parameter));
            var machine = controller.layers[0].stateMachine;
            var states = p.States.ToDictionary(spec => spec.Name, spec => AddState(machine, spec));
            machine.defaultState = Find(states, p.DefaultState ?? p.States[0].Name);
            p.Transitions?.ForEach(transition => AnimatorTransitions.Add(machine, states, transition));

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return Task.FromResult<object>(new
            {
                path = p.Path,
                states = states.Keys,
                parameters = controller.parameters.Select(parameter => parameter.name),
                transitions = p.Transitions?.Count ?? 0
            });
        }

        // 既存のものは中身を消して作り直し、参照を保つ
        private static AnimatorController OpenEmpty(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing == null)
            {
                AssetFolders.Ensure(path);
                return AnimatorController.CreateAnimatorControllerAtPath(path);
            }

            foreach (var parameter in existing.parameters)
            {
                existing.RemoveParameter(parameter);
            }

            while (existing.layers.Length > 0)
            {
                existing.RemoveLayer(0);
            }

            existing.AddLayer("Base Layer");
            return existing;
        }

        private static void AddParameter(AnimatorController controller, ControllerParameter spec)
        {
            if (!Enum.TryParse<AnimatorControllerParameterType>(spec.Type, true, out var type))
            {
                throw new InvalidOperationException($"Unknown parameter type '{spec.Type}'. Use Float, Int, Bool or Trigger.");
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = spec.Name,
                type = type,
                defaultFloat = spec.Default,
                defaultInt = (int)spec.Default,
                defaultBool = spec.Default != 0f
            });
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, ControllerState spec)
        {
            var state = machine.AddState(spec.Name);
            state.speed = spec.Speed;
            if (!string.IsNullOrEmpty(spec.Clip))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(spec.Clip);
                state.motion = clip != null ? clip : throw new InvalidOperationException($"Clip not found: '{spec.Clip}'");
            }

            return state;
        }

        public static AnimatorState Find(IReadOnlyDictionary<string, AnimatorState> states, string name)
        {
            return states.TryGetValue(name ?? string.Empty, out var state)
                ? state
                : throw new InvalidOperationException($"Unknown state '{name}'.");
        }
    }

    internal class ControllerArgs
    {
        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("parameters")]
        public List<ControllerParameter> Parameters { get; set; }

        [JsonProperty("states")]
        public List<ControllerState> States { get; set; }

        [JsonProperty("defaultState")]
        public string DefaultState { get; set; }

        [JsonProperty("transitions")]
        public List<ControllerTransition> Transitions { get; set; }

        [JsonProperty("overwrite")]
        public bool Overwrite { get; set; }
    }

    internal class ControllerParameter
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; } = "Float";

        [JsonProperty("default")]
        public float Default { get; set; }
    }

    internal class ControllerState
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("clip")]
        public string Clip { get; set; }

        [JsonProperty("speed")]
        public float Speed { get; set; } = 1f;
    }

    internal class ControllerTransition
    {
        [JsonProperty("from")]
        public string From { get; set; }

        [JsonProperty("to")]
        public string To { get; set; }

        [JsonProperty("duration")]
        public float Duration { get; set; } = 0.1f;

        [JsonProperty("exitTime")]
        public float? ExitTime { get; set; }

        [JsonProperty("conditions")]
        public List<ControllerCondition> Conditions { get; set; }
    }

    internal class ControllerCondition
    {
        [JsonProperty("parameter")]
        public string Parameter { get; set; }

        [JsonProperty("mode")]
        public string Mode { get; set; } = "If";

        [JsonProperty("threshold")]
        public float Threshold { get; set; }
    }
}
