#if MCP_PROBUILDER
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// ProBuilder の形状を作る。形状はメッシュとしてシーンやプレハブに保存され、ProBuilder で後から編集できる。
    /// </summary>
    internal static class ProBuilderShapeFactory
    {
        private const PivotLocation Pivot = PivotLocation.Center;

        private static readonly Dictionary<string, Func<ShapeArgs, ProBuilderMesh>> Shapes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Cube"] = a => ShapeGenerator.GenerateCube(Pivot, a.Size(Vector3.one)),
                ["Prism"] = a => ShapeGenerator.GeneratePrism(Pivot, a.Size(Vector3.one)),
                ["Stair"] = a => ShapeGenerator.GenerateStair(Pivot, a.Size(new Vector3(2f, 2.5f, 4f)), a.Int("steps", 6), a.Bool("sides", true)),
                ["CurvedStair"] = a => ShapeGenerator.GenerateCurvedStair(Pivot, a.Float("width", 2f), a.Float("height", 2.5f),
                    a.Float("innerRadius", 2f), a.Float("angle", 90f), a.Int("steps", 8), a.Bool("sides", true)),
                ["Cylinder"] = a => ShapeGenerator.GenerateCylinder(Pivot, a.Int("sides", 16), a.Float("radius", 0.5f), a.Float("height", 1f), 0),
                ["Cone"] = a => ShapeGenerator.GenerateCone(Pivot, a.Float("radius", 0.5f), a.Float("height", 1f), a.Int("sides", 16)),
                ["Pipe"] = a => ShapeGenerator.GeneratePipe(Pivot, a.Float("radius", 1f), a.Float("height", 1f), a.Float("thickness", 0.25f), a.Int("sides", 16), 0),
                ["Plane"] = a => ShapeGenerator.GeneratePlane(Pivot, a.Size(new Vector3(10f, 0f, 10f)).x, a.Size(new Vector3(10f, 0f, 10f)).z,
                    a.Int("subdivisions", 0), a.Int("subdivisions", 0), Axis.Up),
                ["Door"] = a => ShapeGenerator.GenerateDoor(Pivot, a.Size(new Vector3(4f, 4f, 0.5f)).x, a.Size(new Vector3(4f, 4f, 0.5f)).y,
                    a.Float("ledgeHeight", 1f), a.Float("legWidth", 1f), a.Size(new Vector3(4f, 4f, 0.5f)).z),
                ["Arch"] = a => ShapeGenerator.GenerateArch(Pivot, a.Float("angle", 180f), a.Float("radius", 2f), a.Float("width", 0.5f),
                    a.Float("depth", 0.5f), a.Int("sides", 12), true, true, true, true, true),
                ["Sphere"] = a => ShapeGenerator.GenerateIcosahedron(Pivot, a.Float("radius", 0.5f), a.Int("subdivisions", 2)),
                ["Torus"] = a => ShapeGenerator.GenerateTorus(Pivot, a.Int("sides", 16), a.Int("sides", 16),
                    a.Float("thickness", 0.25f), a.Float("radius", 1f), true, 360f, 360f),
                ["Polygon"] = ExtrudePolygon
            };

        public static IEnumerable<string> Types => Shapes.Keys;

        public static GameObject Create(JObject shape)
        {
            var args = new ShapeArgs(shape ?? new JObject());
            var type = args.String("type", "Cube");
            if (!Shapes.TryGetValue(type, out var factory))
            {
                throw new InvalidOperationException($"Unknown ProBuilder shape '{type}'. Available: {string.Join(", ", Shapes.Keys)}");
            }

            var mesh = factory(args);
            var renderer = mesh.GetComponent<MeshRenderer>();
            if (renderer.sharedMaterial == null)
            {
                renderer.sharedMaterial = BuiltinMaterials.defaultMaterial;
            }

            mesh.ToMesh();
            mesh.Refresh();
            if (args.Bool("collider", true))
            {
                mesh.gameObject.AddComponent<MeshCollider>();
            }

            mesh.gameObject.name = type;
            return mesh.gameObject;
        }

        // 床や壁の平面図を、XZ平面の点列から高さ方向へ押し出す
        private static ProBuilderMesh ExtrudePolygon(ShapeArgs args)
        {
            var points = args.Points();
            var mesh = ProBuilderMesh.Create();
            var result = mesh.CreateShapeFromPolygon(points, args.Float("height", 1f), false);
            if (result.status == ActionResult.Status.Failure)
            {
                UnityEngine.Object.DestroyImmediate(mesh.gameObject);
                throw new InvalidOperationException($"Could not build the polygon: {result.notification}");
            }

            return mesh;
        }

        private sealed class ShapeArgs
        {
            private readonly JObject json;

            public ShapeArgs(JObject json)
            {
                this.json = json;
            }

            public string String(string key, string fallback) => json.Value<string>(key) ?? fallback;

            public float Float(string key, float fallback) => json.Value<float?>(key) ?? fallback;

            public int Int(string key, int fallback) => json.Value<int?>(key) ?? fallback;

            public bool Bool(string key, bool fallback) => json.Value<bool?>(key) ?? fallback;

            public Vector3 Size(Vector3 fallback)
            {
                return json["size"] is JObject size ? JsonVector.Read(size, fallback) : fallback;
            }

            public List<Vector3> Points()
            {
                if (json["points"] is not JArray array || array.Count < 3)
                {
                    throw new InvalidOperationException("Polygon needs 'points': at least 3 {x, z} in order.");
                }

                return array.Select(p => new Vector3(p.Value<float>("x"), 0f, p.Value<float?>("z") ?? p.Value<float>("y"))).ToList();
            }
        }
    }
}
#endif
