using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityMcp.Models;
#if MCP_UITOOLKIT
using UnityMcp.Tools.UiToolkit;
#endif

namespace UnityMcp.Tools.Scene
{
    /// <summary>
    /// SceneビューまたはGameビューのスクリーンショットをJPEGで取得するツール
    /// </summary>
    public class TakeScreenshot : IMcpTool
    {
        private const int DefaultWidth = 1920;
        private const int DefaultHeight = 1080;
        private const int DefaultQuality = 75;

        public string Name => "take_screenshot";

        public string Description =>
            "Capture the Scene or Game view as JPEG.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"view\":{\"type\":\"string\",\"enum\":[\"scene\",\"game\"],\"description\":\"Which view to capture: 'scene' for Scene view camera, 'game' for main camera (default: 'scene')\",\"default\":\"scene\"}," +
            "\"includeUi\":{\"type\":\"boolean\",\"description\":\"With 'game': also capture overlay canvases and, in Play Mode, UI Toolkit\",\"default\":false}," +
            "\"width\":{\"type\":\"integer\",\"description\":\"Image width in pixels (default: 1920)\",\"default\":1920}," +
            "\"height\":{\"type\":\"integer\",\"description\":\"Image height in pixels (default: 1080)\",\"default\":1080}," +
            "\"quality\":{\"type\":\"integer\",\"description\":\"1-100\",\"default\":75}" +
            "},\"required\":[]}";

        public async Task<object> Execute(string args)
        {
            var parameters = ParseArgs(args);
            var width = parameters.Width > 0 ? parameters.Width : DefaultWidth;
            var height = parameters.Height > 0 ? parameters.Height : DefaultHeight;
            var quality = Mathf.Clamp(parameters.Quality > 0 ? parameters.Quality : DefaultQuality, 1, 100);

            var camera = ResolveCamera(parameters.View);

            string base64;
            if (parameters.IncludeUi)
            {
                if (!string.Equals(parameters.View, "game", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("includeUi is only supported when view is 'game'.");
                }

                base64 = await CaptureWithUi(camera, width, height, quality);
            }
            else
            {
                base64 = CaptureFromCamera(camera, width, height, quality);
            }

            var result = CallToolResult.SuccessImage(base64, "image/jpeg");
            return result;
        }

        private static Camera ResolveCamera(string view)
        {
            if (string.Equals(view, "game", StringComparison.OrdinalIgnoreCase))
            {
                var mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    throw new InvalidOperationException(
                        "No main camera found in the scene. Ensure a Camera with tag 'MainCamera' exists.");
                }

                return mainCamera;
            }

            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                throw new InvalidOperationException("No active Scene View found.");
            }

            return sceneView.camera;
        }

        private static string CaptureFromCamera(Camera camera, int width, int height, int quality)
        {
            var rt = RenderTexture.GetTemporary(width, height, 24);
            try
            {
                Render(camera, rt);
                return Encode(rt, quality);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static async Task<string> CaptureWithUi(Camera camera, int width, int height, int quality)
        {
            var rt = RenderTexture.GetTemporary(width, height, 24);
            try
            {
                RenderWithOverlayCanvases(camera, rt);
#if MCP_UITOOLKIT
                // Edit Mode ではプレイヤーループが回らないので、パネルを描けない
                if (EditorApplication.isPlaying)
                {
                    await UiToolkitCapture.DrawAsync(rt);
                }
#else
                await Task.CompletedTask;
#endif
                return Encode(rt, quality);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static void Render(Camera camera, RenderTexture target)
        {
            var prevTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                camera.Render();
            }
            finally
            {
                camera.targetTexture = prevTarget;
            }
        }

        private static string Encode(RenderTexture source, int quality)
        {
            var prevActive = RenderTexture.active;
            var tex = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = source;
                tex.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                tex.Apply();
                return Convert.ToBase64String(tex.EncodeToJPG(quality));
            }
            finally
            {
                RenderTexture.active = prevActive;
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void RenderWithOverlayCanvases(Camera camera, RenderTexture target)
        {
            var overlayCanvases = new List<Canvas>();
            var originalCameras = new List<Camera>();
            var originalPlaneDistances = new List<float>();

#if UNITY_6000_6_OR_NEWER
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
#else
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
#endif
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    continue;
                }

                overlayCanvases.Add(canvas);
                originalCameras.Add(canvas.worldCamera);
                originalPlaneDistances.Add(canvas.planeDistance);

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                // 遠くに置くと手前の物体に隠れるため、カメラのすぐ前に置く
                canvas.planeDistance = camera.nearClipPlane + 0.01f;
            }

            try
            {
                Render(camera, target);
            }
            finally
            {
                for (var i = 0; i < overlayCanvases.Count; i++)
                {
                    overlayCanvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                    overlayCanvases[i].worldCamera = originalCameras[i];
                    overlayCanvases[i].planeDistance = originalPlaneDistances[i];
                }
            }
        }

        private static TakeScreenshotArgs ParseArgs(string args)
        {
            if (string.IsNullOrEmpty(args))
            {
                return new TakeScreenshotArgs();
            }

            return JsonConvert.DeserializeObject<TakeScreenshotArgs>(args) ?? new TakeScreenshotArgs();
        }
    }

    internal class TakeScreenshotArgs
    {
        [JsonProperty("view")]
        public string View { get; set; } = "scene";

        [JsonProperty("includeUi")]
        public bool IncludeUi { get; set; } = false;

        [JsonProperty("width")]
        public int Width { get; set; } = 1920;

        [JsonProperty("height")]
        public int Height { get; set; } = 1080;

        [JsonProperty("quality")]
        public int Quality { get; set; } = 75;
    }
}
