using System;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace UnityMcp.Tools.Runtime
{
    /// <summary>
    /// "velocity.x" や "items[0].name" の形のパスで、オブジェクトのフィールドとプロパティを読む。
    /// </summary>
    public static class RuntimeMemberReader
    {
        private const BindingFlags Flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Regex Segment = new(@"^(\w+)(?:\[(\d+)\])?$");

        public static object Read(object root, string path)
        {
            var current = root;
            foreach (var part in path.Split('.'))
            {
                var match = Segment.Match(part);
                if (!match.Success)
                {
                    throw new InvalidOperationException($"Invalid member path: '{path}'");
                }

                current = ReadMember(current, match.Groups[1].Value);
                if (match.Groups[2].Success)
                {
                    current = ReadIndex(current, int.Parse(match.Groups[2].Value), part);
                }
            }

            return current;
        }

        private static object ReadMember(object target, string name)
        {
            if (target == null)
            {
                throw new InvalidOperationException($"Cannot read '{name}' of null.");
            }

            RequireNoInstantiation(target, name);
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty(name, Flags);
                if (property != null && property.CanRead && property.GetIndexParameters().Length == 0)
                {
                    return property.GetValue(target);
                }

                var field = type.GetField(name, Flags);
                if (field != null)
                {
                    return field.GetValue(target);
                }
            }

            throw new InvalidOperationException($"'{target.GetType().Name}' has no field or property '{name}'.");
        }

        // これらは読むだけでマテリアルやメッシュが複製され、シーンの状態が変わる
        private static void RequireNoInstantiation(object target, string name)
        {
            var instantiates = (target is Renderer && (name == "material" || name == "materials"))
                               || (target is MeshFilter && name == "mesh");
            if (instantiates)
            {
                var shared = "shared" + char.ToUpperInvariant(name[0]) + name.Substring(1);
                throw new InvalidOperationException($"Reading '{name}' would instantiate a copy. Use '{shared}'.");
            }
        }

        private static object ReadIndex(object collection, int index, string part)
        {
            if (collection is IList list && index < list.Count)
            {
                return list[index];
            }

            throw new InvalidOperationException($"'{part}' is out of range or not a list.");
        }
    }
}
