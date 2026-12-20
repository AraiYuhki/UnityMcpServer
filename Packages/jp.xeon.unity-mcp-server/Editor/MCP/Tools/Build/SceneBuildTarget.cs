using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// アクティブなシーンへ組み立てる。全体を1回の Undo にまとめ、失敗したら元に戻す。
    /// </summary>
    internal sealed class SceneBuildTarget : IBuildTarget, IDisposable
    {
        private readonly int undoGroup;
        private bool committed;

        public SceneBuildTarget()
        {
            if (EditorApplication.isPlaying)
            {
                throw new InvalidOperationException(
                    "Scene changes made in Play Mode are lost. Exit Play Mode first, or build into a prefab.");
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("MCP build_objects");
            undoGroup = Undo.GetCurrentGroup();
        }

        public bool AllowsEventSystem => true;

        public GameObject Find(string path)
        {
            return string.IsNullOrEmpty(path) ? null : GameObjectLocator.Find(path);
        }

        public string PathOf(GameObject go)
        {
            return GameObjectLocator.ToPath(go);
        }

        public void Adopt(GameObject created, Transform parent)
        {
            Undo.RegisterCreatedObjectUndo(created, "MCP create");
            if (parent != null)
            {
                created.transform.SetParent(parent, false);
            }
            else if (created.scene != SceneManager.GetActiveScene())
            {
                SceneManager.MoveGameObjectToScene(created, SceneManager.GetActiveScene());
            }
        }

        public void BeforeModify(GameObject go)
        {
            Undo.RegisterFullObjectHierarchyUndo(go, "MCP modify");
        }

        public void Delete(GameObject go)
        {
            Undo.DestroyObjectImmediate(go);
        }

        public void Commit(bool save)
        {
            committed = true;
            Undo.CollapseUndoOperations(undoGroup);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (save && !EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException("The objects were built but the scene could not be saved.");
            }
        }

        public void Dispose()
        {
            if (!committed)
            {
                Undo.RevertAllDownToGroup(undoGroup);
            }
        }
    }
}
