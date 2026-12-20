using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnityMcp.Tools
{
    /// <summary>
    /// 参照フィールドに入れる値を文字列から探す。
    /// 'Assets/' か 'Packages/' で始まればアセット、それ以外は階層パスとして探し、フィールドの型に合うものを選ぶ。
    /// </summary>
    public static class ObjectReferenceResolver
    {
        public static Object Resolve(SerializedProperty prop, string value, Func<string, GameObject> findObject)
        {
            var typeName = FieldTypeName(prop);
            if (IsAssetPath(value))
            {
                return FindAsset(value, typeName);
            }

            var go = findObject?.Invoke(value)
                     ?? throw new InvalidOperationException($"Neither an asset path nor a GameObject: '{value}'");
            return Pick(go, typeName)
                   ?? throw new InvalidOperationException($"'{value}' has no {typeName} for '{prop.propertyPath}'.");
        }

        /// <summary>型名かその基底型の名前が一致するか</summary>
        public static bool IsOfType(Type type, string typeName)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (current.Name == typeName || current.FullName == typeName)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAssetPath(string value)
        {
            return value.StartsWith("Assets/", StringComparison.Ordinal)
                   || value.StartsWith("Packages/", StringComparison.Ordinal);
        }

        // "PPtr<$Sprite>" や "PPtr<Transform>" から型名を取り出す
        private static string FieldTypeName(SerializedProperty prop)
        {
            var type = prop.type;
            return type.StartsWith("PPtr<", StringComparison.Ordinal)
                ? type.Substring(5, type.Length - 6).TrimStart('$')
                : nameof(Object);
        }

        // テクスチャの中のスプライトのように、サブアセットから型の合うものを選ぶ
        private static Object FindAsset(string path, string typeName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets.Length == 0)
            {
                throw new InvalidOperationException($"Asset not found at path: '{path}'");
            }

            var main = AssetDatabase.LoadMainAssetAtPath(path);
            var candidates = new[] { main }.Concat(assets).Where(asset => asset != null);
            if (main is GameObject prefab)
            {
                candidates = candidates.Concat(prefab.GetComponents<Component>());
            }

            return candidates.FirstOrDefault(asset => IsOfType(asset.GetType(), typeName))
                   ?? throw new InvalidOperationException($"'{path}' contains no {typeName}.");
        }

        private static Object Pick(GameObject go, string typeName)
        {
            if (IsOfType(typeof(GameObject), typeName))
            {
                return go;
            }

            return go.GetComponents<Component>().FirstOrDefault(c => c != null && IsOfType(c.GetType(), typeName));
        }
    }
}
