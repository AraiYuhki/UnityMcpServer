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

            var alias = "m_" + char.ToUpperInvariant(name[0]) + name.Substring(1);
            return serialized.FindProperty(name) ?? serialized.FindProperty(alias);
        }
    }
}
