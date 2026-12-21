using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools.Asset;


namespace UnityMcp.Tools.Animation
{
    /// <summary>
    /// キーフレームを指定してアニメーションクリップを作る。値のカーブと、スプライトなどの参照の切り替えを扱う。
    /// </summary>
    public class CreateAnimationClip : IMcpTool
    {
        public string Name => "create_animation_clip";

        public string Description =>
            "Create an AnimationClip from keyframes. Each curve names the child path (\"\" for the animated object), " +
            "component type and property (serialized name, e.g. 'm_LocalPosition.y', 'm_Color.a'; Transform also accepts " +
            "'localPosition.y', 'localScale.x', 'localEulerAngles.z'). Keys are {time, value}, or {time, asset} for sprite swaps.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\",\"description\":\"'Assets/....anim'\"}," +
            "\"loop\":{\"type\":\"boolean\"},\"frameRate\":{\"type\":\"number\",\"default\":60}," +
            "\"curves\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{" +
            "\"path\":{\"type\":\"string\"},\"type\":{\"type\":\"string\"},\"property\":{\"type\":\"string\"}," +
            "\"keys\":{\"type\":\"array\"}},\"required\":[\"type\",\"property\",\"keys\"]}}," +
            "\"overwrite\":{\"type\":\"boolean\"}" +
            "},\"required\":[\"path\",\"curves\"]}";

        private static readonly Dictionary<string, string> TransformAliases = new()
        {
            { "localPosition", "m_LocalPosition" },
            { "localScale", "m_LocalScale" },
            { "localEulerAngles", "localEulerAnglesRaw" }
        };

        public Task<object> Execute(string args)
        {
            var p = JsonConvert.DeserializeObject<CreateClipArgs>(args ?? "{}") ?? new CreateClipArgs();
            AssetWriter.RequireNew(p.Path, ".anim", p.Overwrite);

            var clip = new AnimationClip { frameRate = p.FrameRate };
            foreach (var curve in p.Curves ?? new List<ClipCurve>())
            {
                AddCurve(clip, curve);
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = p.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetWriter.Save(clip, p.Path);
            return Task.FromResult<object>(new { path = p.Path, length = clip.length, curves = p.Curves?.Count ?? 0 });
        }

        private static void AddCurve(AnimationClip clip, ClipCurve curve)
        {
            var type = ResolveType(curve.Type);
            var property = Alias(type, curve.Property ?? string.Empty);
            if (curve.Keys.Any(key => key["asset"] != null))
            {
                var binding = EditorCurveBinding.PPtrCurve(curve.Path ?? string.Empty, type, property);
                AnimationUtility.SetObjectReferenceCurve(clip, binding, curve.Keys.Select(ToObjectKey).ToArray());
                return;
            }

            var floatBinding = EditorCurveBinding.FloatCurve(curve.Path ?? string.Empty, type, property);
            var keys = curve.Keys.Select(key => new Keyframe(key.Value<float>("time"), key.Value<float>("value"))).ToArray();
            AnimationUtility.SetEditorCurve(clip, floatBinding, new AnimationCurve(keys));
        }

        private static ObjectReferenceKeyframe ToObjectKey(JObject key)
        {
            var path = key.Value<string>("asset");
            var asset = AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(o => o is Sprite)
                        ?? AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Asset not found: '{path}'");
            }

            return new ObjectReferenceKeyframe { time = key.Value<float>("time"), value = asset };
        }

        private static Type ResolveType(string name)
        {
            return UnityTypeFinder.FindDerived<Component>(name ?? string.Empty)
                   ?? throw new InvalidOperationException($"Component type not found: '{name}'");
        }

        private static string Alias(Type type, string property)
        {
            if (type != typeof(Transform))
            {
                return property;
            }

            var dot = property.IndexOf('.');
            var head = dot < 0 ? property : property.Substring(0, dot);
            return TransformAliases.TryGetValue(head, out var serialized) ? serialized + property.Substring(head.Length) : property;
        }
    }

    internal class CreateClipArgs
    {
        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("loop")]
        public bool Loop { get; set; }

        [JsonProperty("frameRate")]
        public float FrameRate { get; set; } = 60f;

        [JsonProperty("curves")]
        public List<ClipCurve> Curves { get; set; }

        [JsonProperty("overwrite")]
        public bool Overwrite { get; set; }
    }

    internal class ClipCurve
    {
        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("property")]
        public string Property { get; set; }

        [JsonProperty("keys")]
        public List<JObject> Keys { get; set; } = new();
    }
}
