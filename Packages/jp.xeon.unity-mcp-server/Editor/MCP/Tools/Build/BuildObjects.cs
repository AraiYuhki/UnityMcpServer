using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// シーン、またはプレハブアセットの中身を、宣言した木の形でまとめて組み立てるツール。
    /// </summary>
    public class BuildObjects : IMcpTool
    {
        public string Name => "build_objects";

        public string Description =>
            "Create, change or delete GameObjects in the open scene or inside a prefab asset in one call: nested children, " +
            "primitives, lights, cameras, uGUI controls, prefab instances, ProBuilder shapes, components and their values. " +
            "Place content this way instead of writing scripts that build it at runtime.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"target\":{\"type\":\"string\",\"description\":\"'scene' (default) or a prefab path; a new prefab takes one root object\"}," +
            "\"parentPath\":{\"type\":\"string\",\"description\":\"Where new objects go; inside a prefab, relative to its root\"}," +
            "\"save\":{\"type\":\"boolean\",\"description\":\"Save the scene too (prefabs are always saved)\"}," +
            "\"objects\":{\"type\":\"array\",\"items\":{\"$ref\":\"#/$defs/object\"}}" +
            "},\"required\":[\"objects\"],\"$defs\":{\"object\":{\"type\":\"object\",\"properties\":{" +
            "\"name\":{\"type\":\"string\",\"description\":\"Create a new object\"}," +
            "\"path\":{\"type\":\"string\",\"description\":\"Or change an existing one ('' is the prefab root)\"}," +
            "\"delete\":{\"type\":\"boolean\"}," +
            "\"kind\":{\"type\":\"string\",\"description\":\"Empty (default), Cube, Sphere, Capsule, Cylinder, Plane, Quad, Camera, DirectionalLight, " +
            "PointLight, SpotLight, Sprite, ParticleSystem (then edit_particles), AudioSource, ReflectionProbe, LightProbeGroup, Canvas, Panel, Image, Text, Button, Toggle, Slider, InputField, Dropdown, ScrollView, ProBuilder\"}," +
            "\"prefab\":{\"type\":\"string\",\"description\":\"Instantiate this prefab instead\"}," +
            "\"position\":{\"type\":\"object\",\"description\":\"Local {x,y,z}\"},\"rotation\":{\"type\":\"object\",\"description\":\"Euler\"},\"scale\":{\"type\":\"object\"}," +
            "\"rect\":{\"type\":\"object\",\"description\":\"UI: anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta as {x,y}\"}," +
            "\"text\":{\"type\":\"string\",\"description\":\"Label; placeholder for InputField\"}," +
            "\"color\":{\"description\":\"'#RRGGBBAA': UI, sprite, light, camera background\"}," +
            "\"sprite\":{\"type\":\"string\"},\"material\":{\"type\":\"string\"}," +
            "\"shape\":{\"type\":\"object\",\"description\":\"ProBuilder: type (Cube, Stair, CurvedStair, Prism, Cylinder, Cone, Pipe, Plane, Door, " +
            "Arch, Sphere, Torus, Polygon), size {x,y,z}, radius, height, sides, steps, points [{x,z}] for Polygon, collider\"}," +
            "\"components\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"type\":{\"type\":\"string\"}," +
            "\"properties\":{\"type\":\"object\",\"description\":\"Serialized field: value. Curve [{time,value}], gradient [{time,color}], array, or object of fields. References: asset path, or object path in the same scene/prefab\"}}}}," +
            "\"tag\":{\"type\":\"string\"},\"layer\":{\"type\":\"string\"},\"active\":{\"type\":\"boolean\"},\"isStatic\":{\"type\":\"boolean\"}," +
            "\"children\":{\"type\":\"array\",\"items\":{\"$ref\":\"#/$defs/object\"}}}}}}";

        public Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<BuildObjectsArgs>(args ?? "{}") ?? new BuildObjectsArgs();
            if (parameters.Objects == null || parameters.Objects.Count == 0)
            {
                throw new InvalidOperationException("objects is required.");
            }

            var isScene = string.IsNullOrEmpty(parameters.Target) || parameters.Target == "scene";
            return Task.FromResult<object>(isScene ? BuildInScene(parameters) : BuildInPrefab(parameters));
        }

        private static object BuildInScene(BuildObjectsArgs parameters)
        {
            using var target = new SceneBuildTarget();
            var builder = Build(target, parameters);
            target.Commit(parameters.Save);
            var hint = parameters.Save ? "Scene saved." : "Call save_scene to keep the changes.";
            return Report(builder, "scene", hint);
        }

        private static object BuildInPrefab(BuildObjectsArgs parameters)
        {
            using var target = new PrefabBuildTarget(parameters.Target);
            if (target.IsNew && (parameters.Objects.Count != 1 || !string.IsNullOrEmpty(parameters.ParentPath)))
            {
                throw new InvalidOperationException("A new prefab is built from exactly one object, which becomes its root.");
            }

            var builder = Build(target, parameters);
            target.Commit();
            return Report(builder, parameters.Target, "Prefab saved.");
        }

        private static ObjectBuilder Build(IBuildTarget target, BuildObjectsArgs parameters)
        {
            var parent = target.Find(parameters.ParentPath);
            if (parent == null && !string.IsNullOrEmpty(parameters.ParentPath))
            {
                throw new InvalidOperationException($"Parent not found: '{parameters.ParentPath}'");
            }

            var builder = new ObjectBuilder(target);
            builder.Build(parameters.Objects, parent != null ? parent.transform : null);
            builder.ApplyProperties();
            return builder;
        }

        private static object Report(ObjectBuilder builder, string targetName, string hint)
        {
            return new
            {
                target = targetName,
                created = builder.Describe(builder.Created),
                modified = builder.Modified,
                deleted = builder.Deleted,
                message = $"Created {builder.Created.Count}, changed {builder.Modified.Count}, deleted {builder.Deleted.Count}. {hint}"
            };
        }
    }

    internal class BuildObjectsArgs
    {
        [JsonProperty("target")]
        public string Target { get; set; }

        [JsonProperty("parentPath")]
        public string ParentPath { get; set; }

        [JsonProperty("save")]
        public bool Save { get; set; }

        [JsonProperty("objects")]
        public List<ObjectSpec> Objects { get; set; }
    }
}
