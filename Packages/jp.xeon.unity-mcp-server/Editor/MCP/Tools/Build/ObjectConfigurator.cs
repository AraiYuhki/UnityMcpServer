using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// 指定に従って、配置・見た目・コンポーネントを設定する。
    /// </summary>
    internal static class ObjectConfigurator
    {
        public static void ApplyBasics(GameObject go, ObjectSpec spec)
        {
            ApplyTransform(go.transform, spec);
            if (spec.Rect != null)
            {
                ApplyRect(go, spec.Rect);
            }

            ApplyFlags(go, spec);
            ApplyLooks(go, spec);
            foreach (var component in spec.Components ?? Enumerable.Empty<ComponentSpec>())
            {
                var type = ResolveType(component.Type);
                if (go.GetComponent(type) == null)
                {
                    go.AddComponent(type);
                }
            }
        }

        /// <summary>参照先が揃ってから呼ぶ。参照は findObject で探す。</summary>
        public static void ApplyProperties(GameObject go, ObjectSpec spec, Func<string, GameObject> findObject)
        {
            foreach (var component in spec.Components ?? Enumerable.Empty<ComponentSpec>())
            {
                if (component.Properties == null)
                {
                    continue;
                }

                var serialized = new SerializedObject(go.GetComponent(ResolveType(component.Type)));
                foreach (var property in component.Properties.Properties())
                {
                    var target = FindProperty(serialized, property.Name, component.Type);
                    SerializedPropertyWriter.Apply(target, property.Value, findObject);
                }

                serialized.ApplyModifiedProperties();
            }
        }

        private static Type ResolveType(string name)
        {
            return UnityTypeFinder.FindDerived<Component>(name)
                   ?? throw new InvalidOperationException($"Component type not found: '{name}'");
        }

        // 'mass' のように m_ を省いた名前でも探す
        private static SerializedProperty FindProperty(SerializedObject serialized, string name, string componentType)
        {
            var alias = "m_" + char.ToUpperInvariant(name[0]) + name.Substring(1);
            return serialized.FindProperty(name) ?? serialized.FindProperty(alias)
                   ?? throw new InvalidOperationException(
                       $"Property '{name}' not found on {componentType}. Use get_component_info for property paths.");
        }

        private static void ApplyTransform(Transform transform, ObjectSpec spec)
        {
            if (spec.Position != null)
            {
                transform.localPosition = JsonVector.Read(spec.Position, transform.localPosition);
            }

            if (spec.Rotation != null)
            {
                transform.localEulerAngles = JsonVector.Read(spec.Rotation, transform.localEulerAngles);
            }

            if (spec.Scale != null)
            {
                transform.localScale = JsonVector.Read(spec.Scale, transform.localScale);
            }
        }

        private static void ApplyRect(GameObject go, JObject rect)
        {
            if (go.transform is not RectTransform rt)
            {
                throw new InvalidOperationException($"'{go.name}' is not a UI object, so 'rect' cannot be set.");
            }

            rt.anchorMin = JsonVector.Read(rect["anchorMin"], rt.anchorMin);
            rt.anchorMax = JsonVector.Read(rect["anchorMax"], rt.anchorMax);
            rt.pivot = JsonVector.Read(rect["pivot"], rt.pivot);
            rt.sizeDelta = JsonVector.Read(rect["sizeDelta"], rt.sizeDelta);
            rt.anchoredPosition = JsonVector.Read(rect["anchoredPosition"], rt.anchoredPosition);
        }

        private static void ApplyFlags(GameObject go, ObjectSpec spec)
        {
            if (!string.IsNullOrEmpty(spec.Tag))
            {
                go.tag = spec.Tag;
            }

            if (!string.IsNullOrEmpty(spec.Layer))
            {
                var layer = LayerMask.NameToLayer(spec.Layer);
                go.layer = layer >= 0 ? layer : throw new InvalidOperationException($"Layer not defined: '{spec.Layer}'");
            }

            go.SetActive(spec.Active ?? go.activeSelf);
            go.isStatic = spec.IsStatic ?? go.isStatic;
        }

        private static void ApplyLooks(GameObject go, ObjectSpec spec)
        {
            if (spec.Text != null)
            {
                SetText(go, spec.Text);
            }

            if (spec.Color != null)
            {
                SetColor(go, JsonVector.ReadColor(spec.Color));
            }

            if (spec.Sprite != null)
            {
                SetSprite(go, LoadAsset<Sprite>(spec.Sprite));
            }

            if (spec.Material != null)
            {
                RequireComponent<Renderer>(go, "material").sharedMaterial = LoadAsset<UnityEngine.Material>(spec.Material);
            }
        }

        private static void SetText(GameObject go, string text)
        {
#if MCP_UGUI
            if (UiText.TrySetLabel(go, text))
            {
                return;
            }
#endif
            RequireComponent<TextMesh>(go, "text").text = text;
        }

        private static void SetColor(GameObject go, Color color)
        {
            switch (FindColored(go))
            {
                case SpriteRenderer sprite:
                    sprite.color = color;
                    break;
                case Light light:
                    light.color = color;
                    break;
                case Camera camera:
                    camera.backgroundColor = color;
                    break;
                default:
                    SetGraphicColor(go, color);
                    break;
            }
        }

        // GetComponent は見つからないとき Unity 独自の null を返し、?? では判定できない
        private static Component FindColored(GameObject go)
        {
            if (go.TryGetComponent<SpriteRenderer>(out var sprite))
            {
                return sprite;
            }

            return go.TryGetComponent<Light>(out var light) ? light : go.TryGetComponent<Camera>(out var camera) ? camera : null;
        }

        private static void SetGraphicColor(GameObject go, Color color)
        {
#if MCP_UGUI
            if (go.TryGetComponent<UnityEngine.UI.Graphic>(out var graphic))
            {
                graphic.color = color;
                return;
            }
#endif
            throw new InvalidOperationException(
                $"'{go.name}' has nothing to color. For meshes, create a material with create_material and set 'material'.");
        }

        private static void SetSprite(GameObject go, Sprite sprite)
        {
            if (go.TryGetComponent<SpriteRenderer>(out var renderer))
            {
                renderer.sprite = sprite;
                return;
            }
#if MCP_UGUI
            RequireComponent<UnityEngine.UI.Image>(go, "sprite").sprite = sprite;
#else
            throw new InvalidOperationException($"'{go.name}' has no SpriteRenderer.");
#endif
        }

        private static T RequireComponent<T>(GameObject go, string field) where T : Component
        {
            return go.TryGetComponent<T>(out var component)
                ? component
                : throw new InvalidOperationException($"'{field}' needs a {typeof(T).Name} on '{go.name}'.");
        }

        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>().FirstOrDefault()
                   ?? throw new InvalidOperationException($"No {typeof(T).Name} at '{path}'.");
        }
    }
}
