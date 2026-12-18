using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class FinalUiPlaybackCapture
    {
        internal static bool Enabled => Environment.GetEnvironmentVariable("LIGHTHOUSE_UI_EVIDENCE") == "1";
        const string Folder = "evidence/final-ui-cinematic";

        internal static void Save(string name, int width = 1280, int height = 720, Camera camera = null, float uiDistance = 0f)
        {
            camera = camera ? camera : Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (!camera) throw new InvalidOperationException("No live camera for " + name);
            var canvases = Object.FindObjectsByType<Canvas>()
                .Where(canvas => canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                .Select(canvas => (canvas, canvas.worldCamera, canvas.planeDistance, scaler: canvas.GetComponent<CanvasScaler>()))
                .ToArray();
            var scales = canvases.Where(item => item.scaler && item.scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                .Select(item => (item.scaler, item.scaler.scaleFactor, canvasScale: item.canvas.scaleFactor)).ToArray();
            // A camera-space substitute for the overlay must render after the arms.
            // Submit the arm layer in the base pass when an eyelid or full-screen device would mask it.
            var overlay = camera.transform.Find("First Person Overlay")?.GetComponent<Camera>();
            var lids = Object.FindAnyObjectByType<EyelidCurtain>();
            bool combined = overlay && overlay.enabled && ((lids && lids.isActiveAndEnabled) || Interactor.EditorDeviceInterfaceOpen);
            int mask = camera.cullingMask;
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                if (combined)
                {
                    overlay.enabled = false;
                    camera.cullingMask |= overlay.cullingMask;
                }
                foreach (var item in canvases)
                {
                    item.canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    item.canvas.worldCamera = camera;
                    item.canvas.planeDistance = Mathf.Max(uiDistance, camera.nearClipPlane + .002f) +
                        item.canvas.sortingOrder * .000002f;
                }
                foreach (var item in scales)
                {
                    var ratio = new Vector2(width / item.scaler.referenceResolution.x, height / item.scaler.referenceResolution.y);
                    float scale = item.scaler.screenMatchMode switch
                    {
                        CanvasScaler.ScreenMatchMode.Expand => Mathf.Min(ratio.x, ratio.y),
                        CanvasScaler.ScreenMatchMode.Shrink => Mathf.Max(ratio.x, ratio.y),
                        _ => Mathf.Pow(ratio.x, 1f - item.scaler.matchWidthOrHeight) *
                             Mathf.Pow(ratio.y, item.scaler.matchWidthOrHeight)
                    };
                    item.scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                    item.scaler.scaleFactor = scale;
                    item.scaler.GetComponent<Canvas>().scaleFactor = scale;
                }
                Canvas.ForceUpdateCanvases();
                foreach (var label in Object.FindObjectsByType<TMPro.TMP_Text>())
                    if (label.isActiveAndEnabled) label.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), image.EncodeToJPG(87));
                Debug.Log($"FINAL UI CAPTURE {name} {width}x{height} camera={camera.name}");
            }
            finally
            {
                foreach (var item in scales)
                {
                    item.scaler.GetComponent<Canvas>().scaleFactor = item.canvasScale;
                    item.scaler.scaleFactor = item.scaleFactor;
                    item.scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                }
                foreach (var item in canvases)
                {
                    item.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    item.canvas.worldCamera = item.worldCamera;
                    item.canvas.planeDistance = item.planeDistance;
                }
                if (combined)
                {
                    overlay.enabled = true;
                    camera.cullingMask = mask;
                }
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }
}
