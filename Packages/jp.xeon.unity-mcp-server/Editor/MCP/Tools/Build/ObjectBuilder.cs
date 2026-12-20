using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// 指定の木を順に作成・変更・削除する。参照は全オブジェクトが揃ってから設定する。
    /// </summary>
    internal sealed class ObjectBuilder
    {
        private readonly IBuildTarget target;
        private readonly List<(ObjectSpec Spec, GameObject Go)> built = new();

        public ObjectBuilder(IBuildTarget target)
        {
            this.target = target;
        }

        public List<BuiltObject> Created { get; } = new();

        public List<string> Modified { get; } = new();

        public List<string> Deleted { get; } = new();

        public void Build(IEnumerable<ObjectSpec> specs, Transform parent)
        {
            foreach (var spec in specs)
            {
                BuildOne(spec, parent);
            }
        }

        public void ApplyProperties()
        {
            foreach (var (spec, go) in built)
            {
                ObjectConfigurator.ApplyProperties(go, spec, target.Find);
            }
        }

        public List<BuiltObject> Describe(List<BuiltObject> items)
        {
            // 作った後に兄弟が増えると番号付きのパスに変わるため、最後に求め直す
            foreach (var item in items)
            {
                item.Refresh(target);
            }

            return items;
        }

        private void BuildOne(ObjectSpec spec, Transform parent)
        {
            // プレハブのルートは path に空文字を渡して指定する
            var go = spec.Path == null ? CreateNew(spec, parent) : FindExisting(spec);
            if (go == null)
            {
                return;
            }

            ObjectConfigurator.ApplyBasics(go, spec);
            built.Add((spec, go));
            Build(spec.Children ?? new List<ObjectSpec>(), go.transform);
        }

        private GameObject FindExisting(ObjectSpec spec)
        {
            var go = target.Find(spec.Path);
            go = go != null ? go : throw new InvalidOperationException($"GameObject not found: '{spec.Path}'");
            if (spec.Delete)
            {
                Deleted.Add(spec.Path);
                target.Delete(go);
                return null;
            }

            target.BeforeModify(go);
            Modified.Add(spec.Path);
            return go;
        }

        private GameObject CreateNew(ObjectSpec spec, Transform parent)
        {
            if (string.IsNullOrEmpty(spec.Name))
            {
                throw new InvalidOperationException("Each object needs 'name' (to create) or 'path' (to change).");
            }

            var go = ObjectCreator.Create(spec, parent);
            target.Adopt(go, parent);
            go.name = spec.Name;
            Created.Add(new BuiltObject(go));
            if (string.Equals(spec.Kind, "Canvas", StringComparison.OrdinalIgnoreCase) && target.AllowsEventSystem)
            {
                AddEventSystem();
            }

            return go;
        }

        private void AddEventSystem()
        {
            var eventSystem = ObjectCreator.CreateEventSystemIfMissing();
            if (eventSystem != null)
            {
                target.Adopt(eventSystem, null);
                Created.Add(new BuiltObject(eventSystem));
            }
        }
    }

    internal class BuiltObject
    {
        private readonly GameObject go;

        public BuiltObject(GameObject go)
        {
            this.go = go;
        }

        [JsonProperty("path")]
        public string Path { get; private set; }

        [JsonProperty("instanceId", NullValueHandling = NullValueHandling.Ignore)]
        public string InstanceId { get; private set; }

        public void Refresh(IBuildTarget target)
        {
            Path = target.PathOf(go);
            InstanceId = target is SceneBuildTarget ? GameObjectLocator.ToReference(go) : null;
        }
    }
}
