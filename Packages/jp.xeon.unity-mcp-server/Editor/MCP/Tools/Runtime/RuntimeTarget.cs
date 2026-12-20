using System;
using UnityEngine;

namespace UnityMcp.Tools.Runtime
{
    /// <summary>
    /// GameObject、またはそのコンポーネントを型名で取り出す。
    /// </summary>
    internal static class RuntimeTarget
    {
        public static object Resolve(string gameObjectPath, string componentType)
        {
            var go = GameObjectLocator.Find(gameObjectPath);
            if (go == null)
            {
                throw new InvalidOperationException($"GameObject not found: '{gameObjectPath}'");
            }

            if (string.IsNullOrEmpty(componentType) || componentType == nameof(GameObject))
            {
                return go;
            }

            foreach (var component in go.GetComponents<Component>())
            {
                if (component != null && Matches(component.GetType(), componentType))
                {
                    return component;
                }
            }

            throw new InvalidOperationException($"'{gameObjectPath}' has no component '{componentType}'.");
        }

        private static bool Matches(Type type, string name)
        {
            return type.Name == name || type.FullName == name;
        }
    }
}
