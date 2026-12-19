using System;
using UnityEditor;

namespace UnityMcp.Tools
{
    /// <summary>
    /// 型名から、指定した基底型の派生型を探す
    /// </summary>
    public static class UnityTypeFinder
    {
        /// <summary>
        /// 型名か完全修飾名が一致する派生型を返す。無ければnull。
        /// </summary>
        public static Type FindDerived<TBase>(string typeName)
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<TBase>())
            {
                if (type.FullName == typeName || type.Name == typeName)
                {
                    return type;
                }
            }

            return null;
        }
    }
}
