using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// プレハブアセットの中身へ組み立てる。保存するまでアセットは変わらないので、失敗しても元のまま。
    /// 新しいプレハブは、1つだけ指定されたオブジェクトをルートにする。
    /// </summary>
    internal sealed class PrefabBuildTarget : IBuildTarget, IDisposable
    {
        private readonly string assetPath;
        private readonly bool isNew;
        private UnityEngine.SceneManagement.Scene previewScene;
        private GameObject root;

        // TextMeshPro の部品はアクティブなシーンに作られ、移した後もシーンが変更扱いになる
        private readonly List<UnityEngine.SceneManagement.Scene> cleanScenes = new();

        public PrefabBuildTarget(string assetPath)
        {
            ProjectAssetPath.Require(assetPath, "target", allowPackages: false);
            this.assetPath = assetPath;
            RememberCleanScenes();
            isNew = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath) == null;
            if (isNew)
            {
                previewScene = EditorSceneManager.NewPreviewScene();
                return;
            }

            root = PrefabUtility.LoadPrefabContents(assetPath);
        }

        public bool IsNew => isNew;

        public bool AllowsEventSystem => false;

        public GameObject Find(string path)
        {
            if (string.IsNullOrEmpty(path) || root == null)
            {
                return root;
            }

            var child = root.transform.Find(path);
            return child != null ? child.gameObject : null;
        }

        public string PathOf(GameObject go)
        {
            return go == root ? string.Empty : AnimationUtility.CalculateTransformPath(go.transform, root.transform);
        }

        public void Adopt(GameObject created, Transform parent)
        {
            if (parent != null)
            {
                created.transform.SetParent(parent, false);
                return;
            }

            if (root != null)
            {
                throw new InvalidOperationException("A prefab has a single root. Create objects under it.");
            }

            root = created;
            SceneManager.MoveGameObjectToScene(created, previewScene);
        }

        public void BeforeModify(GameObject go)
        {
        }

        public void Delete(GameObject go)
        {
            if (go == root)
            {
                throw new InvalidOperationException("The prefab root cannot be deleted. Use delete_asset.");
            }

            Object.DestroyImmediate(go);
        }

        public void Commit()
        {
            if (root == null)
            {
                throw new InvalidOperationException("A new prefab needs one object to become its root.");
            }

            Asset.AssetFolders.Ensure(assetPath);
            PrefabUtility.SaveAsPrefabAsset(root, assetPath, out var success);
            if (!success)
            {
                throw new InvalidOperationException($"Could not save the prefab: '{assetPath}'");
            }
        }

        public void Dispose()
        {
            if (isNew)
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
            else
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            RestoreCleanScenes();
        }

        private void RememberCleanScenes()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !scene.isDirty && !string.IsNullOrEmpty(scene.path))
                {
                    cleanScenes.Add(scene);
                }
            }
        }

        // 中身は変わっていないので、保存して変更なしの状態に戻す
        private void RestoreCleanScenes()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            foreach (var scene in cleanScenes.Where(scene => scene.isLoaded && scene.isDirty))
            {
                EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
