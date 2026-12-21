using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityMcp.Models;
using UnityMcp.Tools.Build;

namespace UnityMcp.Tools.Particles
{
    /// <summary>
    /// ParticleSystem を分かりやすい名前で編集し、Play Mode に入らずに指定した時刻の見た目を返す。
    /// </summary>
    public class EditParticles : IMcpTool
    {
        private const int MaxPreviews = 6;
        private const float MaxPreviewTime = 60f;
        private const int DefaultPreviewSize = 320;

        public string Name => "edit_particles";

        public string Description =>
            "Edit a ParticleSystem in the open scene or a prefab, and see it at given times without entering Play Mode. " +
            "Create it first with build_objects (kind ParticleSystem). Omitted settings stay as they are; false turns a module off. " +
            "V = number, [min,max] (random) or a curve [{time,value}] (time 0-1). " +
            "C = '#RRGGBBAA', two colors (random) or a gradient [{time,color}] (alpha fades).";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"target\":{\"type\":\"string\",\"description\":\"'scene' (default) or a prefab path\"}," +
            "\"path\":{\"type\":\"string\",\"description\":\"Object path; '' is the prefab root\"}," +
            "\"main\":{\"type\":\"object\",\"description\":\"duration, loop, prewarm, playOnAwake, startDelay V, lifetime V, speed V, size V, " +
            "rotation V (degrees), color C, gravity V, maxParticles, simulationSpace (Local, World), simulationSpeed, stopAction (None, Disable, Destroy, Callback)\"}," +
            "\"emission\":{\"description\":\"rate V (per second), rateOverDistance V, bursts [{time,count V,cycles,interval,probability}]\"}," +
            "\"shape\":{\"description\":\"type (Cone, Sphere, Hemisphere, Box, Circle, SingleSidedEdge, Donut...), radius, radiusThickness, angle, arc, " +
            "position, rotation, scale {x,y,z}\"}," +
            "\"velocityOverLifetime\":{\"description\":\"x V, y V, z V, space\"}," +
            "\"sizeOverLifetime\":{\"description\":\"V, multiplies the size\"}," +
            "\"colorOverLifetime\":{\"description\":\"C, multiplies the color\"}," +
            "\"rotationOverLifetime\":{\"description\":\"V, degrees per second\"}," +
            "\"noise\":{\"description\":\"strength V, frequency, scrollSpeed V, octaves\"}," +
            "\"collision\":{\"description\":\"With world colliders: mode (Collision3D, Collision2D), bounce V, dampen V, lifetimeLoss V, sendMessages\"}," +
            "\"trails\":{\"description\":\"ratio, lifetime V, width V, color C\"}," +
            "\"textureSheet\":{\"description\":\"tilesX, tilesY, cycles\"}," +
            "\"renderer\":{\"description\":\"mode (Billboard, Stretch, HorizontalBillboard, VerticalBillboard, Mesh, None), material, trailMaterial, " +
            "lengthScale, velocityScale, sortingLayer, sortingOrder\"}," +
            "\"previewTimes\":{\"type\":\"array\",\"items\":{\"type\":\"number\"},\"description\":\"Return an image of these times in seconds, left to right (max 6)\"}," +
            "\"previewSize\":{\"type\":\"integer\",\"description\":\"Pixels per time (default 320)\"}," +
            "\"save\":{\"type\":\"boolean\",\"description\":\"Save the scene too (prefabs are always saved)\"}" +
            "}}";

        public Task<object> Execute(string args)
        {
            var json = JObject.Parse(string.IsNullOrEmpty(args) ? "{}" : args);
            var target = json.Value<string>("target");
            var prefabPath = string.IsNullOrEmpty(target) || target == "scene" ? null : target;
            var path = json.Value<string>("path") ?? string.Empty;
            var sections = ParticleSettings.SectionNames.Where(name => json[name] != null).ToArray();
            var times = ReadTimes(json["previewTimes"]);
            if (sections.Length == 0 && times.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Nothing to do. Pass previewTimes or one of: {string.Join(", ", ParticleSettings.SectionNames)}.");
            }

            var save = json.Value<bool?>("save") ?? false;
            if (sections.Length > 0)
            {
                Edit(prefabPath, path, json, sections, save);
            }

            var size = Mathf.Clamp(json.Value<int?>("previewSize") ?? DefaultPreviewSize, 64, 1024);
            var preview = times.Length > 0 ? Preview(FindSource(prefabPath, path), times, size) : default;
            var summary = new
            {
                target = prefabPath ?? "scene",
                path,
                changed = sections,
                preview = times.Select((time, i) => new { time, particles = preview.Counts[i] }),
                message = Describe(prefabPath != null, sections.Length > 0, save)
            };
            return Task.FromResult<object>(ToResult(summary, preview.Jpeg));
        }

        private static void Edit(string prefabPath, string path, JObject json, string[] sections, bool save)
        {
            if (prefabPath == null)
            {
                using var sceneTarget = new SceneBuildTarget();
                Apply(sceneTarget, path, json, sections);
                sceneTarget.Commit(save);
                return;
            }

            LoadPrefab(prefabPath);
            using var prefabTarget = new PrefabBuildTarget(prefabPath);
            Apply(prefabTarget, path, json, sections);
            prefabTarget.Commit();
        }

        private static void Apply(IBuildTarget target, string path, JObject json, string[] sections)
        {
            var particles = RequireParticles(target.Find(path), path);
            target.BeforeModify(particles.gameObject);

            // 再生中は duration などを変更できない
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var section in sections)
            {
                ParticleSettings.Apply(particles, section, json[section]);
            }

            RecordChange(particles);
            RecordChange(particles.GetComponent<ParticleSystemRenderer>());
        }

        // SerializedObject を通さない変更は、保存とプレハブの上書きの対象として明示する
        private static void RecordChange(Component component)
        {
            EditorUtility.SetDirty(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        private static GameObject FindSource(string prefabPath, string path)
        {
            if (prefabPath == null)
            {
                return RequireParticles(string.IsNullOrEmpty(path) ? null : GameObjectLocator.Find(path), path).gameObject;
            }

            var root = LoadPrefab(prefabPath).transform;
            var child = string.IsNullOrEmpty(path) ? root : root.Find(path);
            return RequireParticles(child != null ? child.gameObject : null, path).gameObject;
        }

        private static GameObject LoadPrefab(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            return prefab != null
                ? prefab
                : throw new InvalidOperationException($"Prefab not found: '{prefabPath}'. Create it with build_objects (kind ParticleSystem).");
        }

        private static ParticleSystem RequireParticles(GameObject go, string path)
        {
            if (go == null)
            {
                throw new InvalidOperationException($"Object not found: '{path}'");
            }

            return go.TryGetComponent<ParticleSystem>(out var particles)
                ? particles
                : throw new InvalidOperationException($"'{go.name}' has no ParticleSystem. Create one with build_objects (kind ParticleSystem).");
        }

        private static (byte[] Jpeg, int[] Counts) Preview(GameObject source, IReadOnlyList<float> times, int size)
        {
            using var preview = new ParticlePreview(source);
            return preview.Capture(times, size);
        }

        private static float[] ReadTimes(JToken token)
        {
            var times = token?.Values<float>().ToArray() ?? Array.Empty<float>();
            if (times.Length > MaxPreviews || times.Any(time => time < 0f || time > MaxPreviewTime))
            {
                throw new InvalidOperationException($"previewTimes takes up to {MaxPreviews} times between 0 and {MaxPreviewTime} seconds.");
            }

            // 複製したときに、付いているスクリプトの Awake が動いてしまう
            if (times.Length > 0 && EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("previewTimes works in Edit Mode only. In Play Mode, use take_screenshot.");
            }

            return times;
        }

        private static string Describe(bool isPrefab, bool isChanged, bool isSaved)
        {
            if (!isChanged)
            {
                return "Nothing was changed.";
            }

            if (isPrefab)
            {
                return "Prefab saved.";
            }

            return isSaved ? "Scene saved." : "Call save_scene to keep the changes.";
        }

        private static CallToolResult ToResult(object summary, byte[] jpeg)
        {
            var result = CallToolResult.SuccessText(JsonConvert.SerializeObject(summary));
            if (jpeg != null)
            {
                result.Content.Add(new ImageContent { Data = Convert.ToBase64String(jpeg), MimeType = "image/jpeg" });
            }

            return result;
        }
    }
}
