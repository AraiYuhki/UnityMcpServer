using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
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

        private static readonly Regex IndexedSegment = new(@"^(.*)\[(\d+)\]$");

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
            var parts = path.Split('/');
            var current = FindRoot(parts[0]);
            for (var i = 1; i < parts.Length && current != null; i++)
            {
                current = FindChild(current.transform, parts[i]);
            }

            return current;
        }

        /// <summary>
        /// Find で同じオブジェクトが得られる階層パスを返す。同名の兄弟は "名前[番号]" で区別する。
        /// IDと違い、Play Mode に入り直しても変わらないので、操作の記録に使う。
        /// </summary>
        public static string ToPath(GameObject go)
        {
            var segments = new List<string>();
            for (var current = go.transform; current != null; current = current.parent)
            {
                segments.Add(SegmentOf(current));
            }

            segments.Reverse();
            return string.Join("/", segments);
        }

        private static string SegmentOf(Transform target)
        {
            var index = 0;
            var count = 0;
            foreach (var sibling in SiblingsOf(target))
            {
                if (sibling.name != target.name)
                {
                    continue;
                }

                if (sibling == target)
                {
                    index = count;
                }

                count++;
            }

            return count > 1 ? $"{target.name}[{index}]" : target.name;
        }

        private static IEnumerable<Transform> SiblingsOf(Transform target)
        {
            return target.parent != null
                ? target.parent.Cast<Transform>()
                : target.gameObject.scene.GetRootGameObjects().Select(go => go.transform);
        }

        private static GameObject FindRoot(string segment)
        {
            return Pick(AllRoots().Select(go => go.transform), segment);
        }

        private static GameObject FindChild(Transform parent, string segment)
        {
            return Pick(parent.Cast<Transform>(), segment);
        }

        private static GameObject Pick(IEnumerable<Transform> candidates, string segment)
        {
            var list = candidates.ToList();
            var exact = list.FirstOrDefault(t => t.name == segment);
            if (exact != null)
            {
                return exact.gameObject;
            }

            var match = IndexedSegment.Match(segment);
            if (!match.Success)
            {
                return null;
            }

            var sameName = list.Where(t => t.name == match.Groups[1].Value);
            var picked = sameName.ElementAtOrDefault(int.Parse(match.Groups[2].Value));
            return picked != null ? picked.gameObject : null;
        }

        // アクティブシーンを優先し、次に他のシーンと DontDestroyOnLoad を探す
        private static IEnumerable<GameObject> AllRoots()
        {
            var active = SceneManager.GetActiveScene();
            foreach (var go in active.GetRootGameObjects())
            {
                yield return go;
            }

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene == active || !scene.isLoaded)
                {
                    continue;
                }

                foreach (var go in scene.GetRootGameObjects())
                {
                    yield return go;
                }
            }

            foreach (var go in PersistentRoots())
            {
                yield return go;
            }
        }

        // DontDestroyOnLoad のシーンは列挙できないため、そこへ移した仮のオブジェクトから辿る
        private static GameObject[] PersistentRoots()
        {
            if (!EditorApplication.isPlaying)
            {
                return Array.Empty<GameObject>();
            }

            var probe = new GameObject("McpPersistentProbe");
            UnityEngine.Object.DontDestroyOnLoad(probe);
            var scene = probe.scene;
            UnityEngine.Object.DestroyImmediate(probe);
            return scene.GetRootGameObjects();
        }
    }
}
