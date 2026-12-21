using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityMcp.Tools.Particles
{
    /// <summary>
    /// 指定した時刻ごとの見た目を、左から順に1枚の画像へ並べる。
    /// 複製をプレビュー用のシーンで進めるので、元のオブジェクトと開いているシーンは変わらない。
    /// </summary>
    internal sealed class ParticlePreview : IDisposable
    {
        private const float FieldOfView = 40f;
        private const float MinRadius = 0.25f;
        private const float Margin = 1.1f;
        private const float MinVisibility = 0.15f;
        private const int JpegQuality = 80;
        private const uint Seed = 12345;
        private static readonly Color Background = new(0.12f, 0.12f, 0.14f);

        private readonly UnityEngine.SceneManagement.Scene scene;
        private ParticleSystem root;
        private ParticleSystem[] systems;
        private Camera camera;

        public ParticlePreview(GameObject source)
        {
            scene = EditorSceneManager.NewPreviewScene();
            try
            {
                CopyParticles(source);
                AddLight();
                AddCamera();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <returns>JPEG と、時刻ごとの粒の数</returns>
        public (byte[] Jpeg, int[] Counts) Capture(IReadOnlyList<float> times, int size)
        {
            var counts = new int[times.Count];
            var visible = new List<Bounds>();
            for (var i = 0; i < times.Count; i++)
            {
                SimulateTo(times[i]);
                counts[i] = systems.Sum(system => system.particleCount);
                visible.AddRange(systems.SelectMany(MeasureVisible));
            }

            Frame(visible);
            return (Render(times, size), counts);
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        private void CopyParticles(GameObject source)
        {
            var copy = Object.Instantiate(source, new InstantiateParameters { scene = scene });
            copy.transform.SetPositionAndRotation(Vector3.zero, source.transform.rotation);
            copy.transform.localScale = source.transform.lossyScale;
            copy.SetActive(true);
            root = copy.GetComponent<ParticleSystem>();
            systems = copy.GetComponentsInChildren<ParticleSystem>();

            // 毎回同じ絵になるよう乱数を固定する。再生中は変更できないので先に止める
            root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var system in systems)
            {
                system.useAutoRandomSeed = false;
                system.randomSeed = Seed;
            }
        }

        private void AddLight()
        {
            var light = CreateInScene("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
        }

        private void AddCamera()
        {
            camera = CreateInScene("Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.cameraType = CameraType.Preview;
            camera.fieldOfView = FieldOfView;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
        }

        // 普通に作ってから移すと、開いているシーンが変更扱いになることがある
        private GameObject CreateInScene(string name)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private void SimulateTo(float time)
        {
            root.Simulate(time, true, true, true);
        }

        // 消えかけの粒まで収めると、肝心の部分が小さく写ってしまう
        private static IEnumerable<Bounds> MeasureVisible(ParticleSystem system)
        {
            var particles = new ParticleSystem.Particle[system.particleCount];
            var count = system.GetParticles(particles);
            var isLocal = system.main.simulationSpace == ParticleSystemSimulationSpace.Local;
            return particles.Take(count).Where(particle => IsVisible(particle, system)).Select(particle => new Bounds(
                isLocal ? system.transform.TransformPoint(particle.position) : particle.position,
                Vector3.one * particle.GetCurrentSize(system)));
        }

        private static bool IsVisible(ParticleSystem.Particle particle, ParticleSystem system)
        {
            var alpha = particle.GetCurrentColor(system).a / 255f;
            return alpha * particle.GetCurrentSize(system) >= particle.startSize * MinVisibility;
        }

        /// <summary>見えている粒がすべての時刻で収まるようにカメラを置く。大きさの変化が分かるよう、時刻ごとには動かさない</summary>
        private void Frame(IReadOnlyList<Bounds> particles)
        {
            var bounds = particles.FirstOrDefault();
            foreach (var particle in particles)
            {
                bounds.Encapsulate(particle);
            }

            var rotation = Quaternion.Euler(10f, 0f, 0f);
            var distance = particles
                .Select(particle => DistanceToFit(Quaternion.Inverse(rotation) * (particle.center - bounds.center), particle.extents.x))
                .Append(DistanceToFit(Vector3.zero, MinRadius))
                .Max();
            camera.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * distance, rotation);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = distance + bounds.extents.magnitude * 4f + 1f;
        }

        // 中心からの位置 offset にある粒が、画面の端までに収まる距離
        private static float DistanceToFit(Vector3 offset, float radius)
        {
            var halfWidth = (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) + radius) * Margin;
            return halfWidth / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) - offset.z;
        }

        private byte[] Render(IReadOnlyList<float> times, int size)
        {
            var target = RenderTexture.GetTemporary(size, size, 24);
            var sheet = new Texture2D(size * times.Count, size, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                for (var i = 0; i < times.Count; i++)
                {
                    SimulateTo(times[i]);
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, size, size), size * i, 0);
                }

                return sheet.EncodeToJPG(JpegQuality);
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
