using System;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityMcp.Tools
{
    /// <summary>
    /// ツール引数の文字列からシーン上のGameObjectを特定する。
    /// '#&lt;instanceId&gt;' はIDで、それ以外はアクティブシーンのルートからの階層パスとして扱う。
    /// IDを使うと、同名のオブジェクトやアクティブでないシーンのオブジェクトも指定できる。
    /// </summary>
    public static class GameObjectLocator
    {
        private const char IdPrefix = '#';

        /// <summary>
        /// 対象を返す。見つからない場合はnull。
        /// </summary>
        public static GameObject Find(string reference)
        {
            if (string.IsNullOrEmpty(reference))
            {
                return null;
            }

            if (reference[0] == IdPrefix && ulong.TryParse(reference.Substring(1), out var id))
            {
                return FindById(id);
            }

            return FindByPath(reference);
        }

        /// <summary>
        /// Find に渡すと同じオブジェクトが得られるID文字列を返す
        /// </summary>
        public static string ToReference(GameObject go)
        {
#if UNITY_6000_5_OR_NEWER
            var id = EntityId.ToULong(go.GetEntityId());
#else
            // 負のIDが 64bit へ符号拡張されて長い数にならないよう、32bit のまま符号なしにする
            var id = unchecked((uint)go.GetInstanceID());
#endif
            return IdPrefix + id.ToString(CultureInfo.InvariantCulture);
        }

        private static GameObject FindById(ulong id)
        {
#if UNITY_6000_5_OR_NEWER
            var target = EditorUtility.EntityIdToObject(EntityId.FromULong(id));
#else
            var target = EditorUtility.InstanceIDToObject(unchecked((int)id));
#endif
            var go = target is Component component ? component.gameObject : target as GameObject;

            // Prefabアセット本体などシーンに無いオブジェクトは、誤って書き換えないよう対象外にする
            if (go == null || !go.scene.IsValid() || EditorSceneManager.IsPreviewScene(go.scene))
            {
                return null;
            }

            return go;
        }

        private static GameObject FindByPath(string path)
        {
            var parts = path.Split(new[] { '/' }, 2);
            var root = FindRoot(parts[0]);
            if (root == null || parts.Length == 1)
            {
                return root;
            }

            var child = root.transform.Find(parts[1]);
            return child != null ? child.gameObject : null;
        }

        private static GameObject FindRoot(string name)
        {
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (string.Equals(go.name, name, StringComparison.Ordinal))
                {
                    return go;
                }
            }

            return null;
        }
    }
}
