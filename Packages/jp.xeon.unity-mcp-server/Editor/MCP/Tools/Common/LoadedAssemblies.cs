using System.Collections.Generic;
using System.Reflection;
#if UNITY_6000_6_OR_NEWER
using UnityEngine;
using UnityEngine.Assemblies;
#else
using System;
#endif

namespace UnityMcp.Tools
{
    /// <summary>
    /// 読み込み済みアセンブリの操作。Unityの版によって使うべきAPIが異なるため、ここで吸収する。
    /// </summary>
    public static class LoadedAssemblies
    {
        public static IEnumerable<Assembly> GetAll()
        {
#if UNITY_6000_6_OR_NEWER
            return CurrentAssemblies.GetLoadedAssemblies();
#else
            return AppDomain.CurrentDomain.GetAssemblies();
#endif
        }

        /// <summary>
        /// ファイルから読み込まれていないアセンブリは空文字かnullになる
        /// </summary>
        public static string GetPath(Assembly assembly)
        {
#if UNITY_6000_6_OR_NEWER
            return assembly.GetLoadedAssemblyPath();
#else
            return assembly.Location;
#endif
        }

        public static Assembly Load(byte[] bytes)
        {
#if UNITY_6000_6_OR_NEWER
            return CurrentAssemblies.LoadFromBytes(bytes);
#else
            return Assembly.Load(bytes);
#endif
        }
    }
}
