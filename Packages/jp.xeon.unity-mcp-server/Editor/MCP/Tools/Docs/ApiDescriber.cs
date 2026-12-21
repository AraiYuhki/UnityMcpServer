using System;
using System.Linq;
using System.Reflection;

namespace UnityMcp.Tools.Docs
{
    /// <summary>
    /// 型とメンバーを、C# に近い短い文字列で表す。
    /// </summary>
    internal static class ApiDescriber
    {
        private static readonly System.Collections.Generic.Dictionary<Type, string> Aliases = new()
        {
            { typeof(int), "int" }, { typeof(float), "float" }, { typeof(double), "double" }, { typeof(bool), "bool" },
            { typeof(string), "string" }, { typeof(long), "long" }, { typeof(object), "object" }, { typeof(byte), "byte" },
            { typeof(uint), "uint" }, { typeof(char), "char" }, { typeof(void), "void" }
        };

        public static bool HasMember(Type type, string member, BindingFlags flags)
        {
            return type.GetMembers(flags).Any(m => string.Equals(m.Name, member, StringComparison.OrdinalIgnoreCase));
        }

        public static object Describe(Type type, string member, BindingFlags flags, int maxMembers, string docsUrl)
        {
            var members = type.GetMembers(flags)
                .Where(m => member == null || string.Equals(m.Name, member, StringComparison.OrdinalIgnoreCase))
                .Where(m => !(m is MethodInfo method && method.IsSpecialName))
                .OrderBy(m => m.MemberType.ToString())
                .ThenBy(m => m.Name)
                .ToList();
            if (member != null && members.Count == 0)
            {
                throw new InvalidOperationException($"'{type.FullName}' has no member '{member}'. Query the type to list its members.");
            }

            return new
            {
                type = type.FullName,
                kind = Kind(type),
                assembly = type.Assembly.GetName().Name,
                baseType = type.BaseType?.FullName,
                obsolete = Obsolete(type),
                docs = docsUrl,
                members = members.Take(maxMembers).Select(Signature),
                memberCount = members.Count
            };
        }

        private static string Kind(Type type)
        {
            if (type.IsEnum)
            {
                return "enum";
            }

            if (type.IsInterface)
            {
                return "interface";
            }

            return type.IsValueType ? "struct" : "class";
        }

        private static string Signature(MemberInfo member)
        {
            var text = member switch
            {
                MethodInfo m => $"{Static(m.IsStatic)}{Name(m.ReturnType)} {m.Name}{Generic(m)}({Parameters(m)})",
                ConstructorInfo c => $"new {c.DeclaringType?.Name}({Parameters(c)})",
                PropertyInfo p => $"{Static(p.GetMethod?.IsStatic == true)}{Name(p.PropertyType)} {p.Name} {{{(p.CanRead ? " get;" : "")}{(p.CanWrite ? " set;" : "")} }}",
                FieldInfo f => $"{Static(f.IsStatic)}{Name(f.FieldType)} {f.Name}",
                EventInfo e => $"event {Name(e.EventHandlerType)} {e.Name}",
                Type t => $"nested {Kind(t)} {t.Name}",
                _ => member.Name
            };
            var obsolete = Obsolete(member);
            return obsolete == null ? text : $"{text}  [Obsolete: {obsolete}]";
        }

        private static string Static(bool isStatic)
        {
            return isStatic ? "static " : string.Empty;
        }

        private static string Generic(MethodInfo method)
        {
            return method.IsGenericMethodDefinition
                ? "<" + string.Join(", ", method.GetGenericArguments().Select(a => a.Name)) + ">"
                : string.Empty;
        }

        private static string Parameters(MethodBase method)
        {
            return string.Join(", ", method.GetParameters().Select(p =>
                $"{(p.IsOut ? "out " : p.ParameterType.IsByRef ? "ref " : "")}{Name(p.ParameterType)} {p.Name}" +
                (p.HasDefaultValue ? $" = {p.DefaultValue ?? "null"}" : "")));
        }

        private static string Name(Type type)
        {
            if (type == null)
            {
                return "void";
            }

            if (type.IsByRef)
            {
                return Name(type.GetElementType());
            }

            if (Aliases.TryGetValue(type, out var alias))
            {
                return alias;
            }

            if (type.IsArray)
            {
                return Name(type.GetElementType()) + "[]";
            }

            if (!type.IsGenericType)
            {
                return type.Name;
            }

            var name = type.Name.Split('`')[0];
            return $"{name}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>";
        }

        private static string Obsolete(MemberInfo member)
        {
            var attribute = member.GetCustomAttribute<ObsoleteAttribute>(false);
            return attribute == null ? null : string.IsNullOrEmpty(attribute.Message) ? "obsolete" : attribute.Message;
        }
    }
}
