using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// 種類名（kind）やプレハブから、新しいGameObjectを作る。
    /// </summary>
    internal static class ObjectCreator
    {
        private static readonly Dictionary<string, Func<ObjectSpec, GameObject>> Factories =
            new(StringComparer.OrdinalIgnoreCase);

        static ObjectCreator()
        {
            Factories["Empty"] = _ => new GameObject();
            AddPrimitive(PrimitiveType.Cube);
            AddPrimitive(PrimitiveType.Sphere);
            AddPrimitive(PrimitiveType.Capsule);
            AddPrimitive(PrimitiveType.Cylinder);
            AddPrimitive(PrimitiveType.Plane);
            AddPrimitive(PrimitiveType.Quad);
            Factories["Camera"] = _ => new GameObject("Camera", typeof(Camera));
            Factories["DirectionalLight"] = _ => CreateLight(LightType.Directional);
            Factories["PointLight"] = _ => CreateLight(LightType.Point);
            Factories["SpotLight"] = _ => CreateLight(LightType.Spot);
            Factories["Sprite"] = _ => new GameObject("Sprite", typeof(SpriteRenderer));
#if MCP_UGUI
            UiControlFactory.Register(Factories);
#endif
#if MCP_PROBUILDER
            Factories["ProBuilder"] = spec => ProBuilderShapeFactory.Create(spec.Shape);
#endif
        }

        public static IEnumerable<string> Kinds => Factories.Keys;

        public static GameObject Create(ObjectSpec spec, Transform parent)
        {
            if (!string.IsNullOrEmpty(spec.Prefab))
            {
                return InstantiatePrefab(spec.Prefab, parent);
            }

            var kind = string.IsNullOrEmpty(spec.Kind) ? "Empty" : spec.Kind;
            if (!Factories.TryGetValue(kind, out var factory))
            {
                throw new InvalidOperationException(
                    $"Unknown kind '{kind}'. Available: {string.Join(", ", Factories.Keys)}" + MissingPackageHint(kind));
            }

            var go = factory(spec);
            // UIの下に置く空のオブジェクトは、配置できるよう RectTransform にする
            if (parent is RectTransform && go.transform is not RectTransform && kind.Equals("Empty", StringComparison.OrdinalIgnoreCase))
            {
                go.AddComponent<RectTransform>();
            }

            return go;
        }

        private static GameObject InstantiatePrefab(string path, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Prefab not found: '{path}'");
            }

            var scene = parent != null ? parent.gameObject.scene : SceneManager.GetActiveScene();
            return (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
        }

        private static void AddPrimitive(PrimitiveType type)
        {
            Factories[type.ToString()] = _ => GameObject.CreatePrimitive(type);
        }

        private static GameObject CreateLight(LightType type)
        {
            var go = new GameObject($"{type} Light");
            go.AddComponent<Light>().type = type;
            if (type == LightType.Directional)
            {
                go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            return go;
        }

        private static string MissingPackageHint(string kind)
        {
            return kind.Equals("ProBuilder", StringComparison.OrdinalIgnoreCase)
                ? ". ProBuilder (com.unity.probuilder) is not installed."
                : string.Empty;
        }

        /// <summary>読み込まれたシーンに EventSystem が無ければ作る</summary>
        public static GameObject CreateEventSystemIfMissing()
        {
#if MCP_UGUI
            var existing = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
            return existing != null ? null : UiControlFactory.CreateEventSystem();
#else
            return null;
#endif
        }
    }
}
