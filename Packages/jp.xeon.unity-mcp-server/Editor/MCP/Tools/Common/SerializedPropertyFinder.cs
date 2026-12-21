using UnityEditor;

namespace UnityMcp.Tools.Common
{
    /// <summary>
    /// 'mass' のように m_ を省いた名前でもシリアライズされたプロパティを探す。
    /// </summary>
    public static class SerializedPropertyFinder
    {
        public static SerializedProperty Find(SerializedObject serialized, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            return serialized.FindProperty(name) ?? serialized.FindProperty(Alias(name));
        }

        public static SerializedProperty FindRelative(SerializedProperty parent, string name)
        {
            return parent.FindPropertyRelative(name) ?? parent.FindPropertyRelative(Alias(name));
        }

        private static string Alias(string name)
        {
            return "m_" + char.ToUpperInvariant(name[0]) + name.Substring(1);
        }
    }
}
