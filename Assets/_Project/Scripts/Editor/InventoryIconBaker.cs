using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class InventoryIconBaker
    {
        const string Output = "Assets/_Project/Resources/Interface/Inventory";
        const int IconSize = 192;
        static readonly Color Backdrop = new(.046f, .072f, .088f);

        public static void Bake()
        {
            Directory.CreateDirectory(Output);
            var original = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Render("torch", AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Resources/TorchVisual/MaritimeTorch.fbx"), new(1, .4f, 1), true);
                Render(CampaignAxeEquipment.ItemId, GameplayPropAssets.Load("FireAxe"), new(1, .24f, 1));
                Render("FuelCan", GameplayPropAssets.Load("FuelJerrycan"), new(1, .45f, 1));
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act1.unity");
                Render(FusePanel.SpareId, SceneObject("Spare C cartridge"), new(1, .5f, 1));
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act4.unity");
                Render("CraneRoomKey", SceneObject("Inserted key presentation"), new(.4f, 1, .35f));
                var ledger = UnityEngine.Object.FindAnyObjectByType<Ledger>(FindObjectsInactive.Include);
                Render("HarborBoardLedger", ledger ? ledger.gameObject : null, new(.45f, 1, .65f));
            }
            finally
            {
                if (original.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(original);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            AssetDatabase.Refresh();
        }

        public static void ExportFinalLedger()
        {
            var original = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act4.unity");
                var ledger = UnityEngine.Object.FindAnyObjectByType<Ledger>(FindObjectsInactive.Include);
                if (!ledger || !ledger.TryGetComponent<MeshFilter>(out var source) ||
                    !ledger.TryGetComponent<MeshRenderer>(out var appearance))
                    throw new InvalidOperationException("The authored Harbor Board ledger has no render mesh.");
                var root = new GameObject("Final ledger prop");
                try
                {
                    var page = new GameObject("Original ledger mesh", typeof(MeshFilter), typeof(MeshRenderer));
                    page.transform.SetParent(root.transform, false);
                    page.transform.localScale = ledger.transform.lossyScale;
                    page.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    page.GetComponent<MeshRenderer>().sharedMaterials = appearance.sharedMaterials;
                    PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Project/Resources/Interface/FinalLedgerVisual.prefab");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            finally
            {
                if (original.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(original);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        static GameObject SceneObject(string name) => UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .First(transform => transform.name == name).gameObject;

        static byte DisplayChannel(byte linear) =>
            (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(Mathf.LinearToGammaSpace(linear / 255f * 1.25f)));

        static void Render(string id, GameObject source, Vector3 direction, bool rawTorch = false)
        {
            if (!source) throw new InvalidOperationException($"Missing production item geometry for {id}.");
            var preview = new PreviewRenderUtility();
            Material torchMaterial = null;
            try
            {
                var root = new GameObject(id);
                preview.AddSingleGO(root);
                Bounds bounds = default;
                bool hasMesh = false;
                foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var original) || !original.enabled)
                        continue;
                    var part = new GameObject(filter.name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(root.transform, false);
                    part.transform.localPosition = Quaternion.Inverse(source.transform.rotation) * (filter.transform.position - source.transform.position);
                    part.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * filter.transform.rotation;
                    part.transform.localScale = filter.transform.lossyScale;
                    part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var renderer = part.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials = original.sharedMaterials;
                    if (rawTorch && renderer.sharedMaterials.All(material => !material || material.name == "Default-Material"))
                    {
                        if (!torchMaterial)
                        {
                            torchMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                            torchMaterial.SetColor("_BaseColor", new Color(.34f, .40f, .42f));
                            torchMaterial.SetFloat("_Metallic", .65f);
                        }
                        renderer.sharedMaterials = Enumerable.Repeat(torchMaterial, filter.sharedMesh.subMeshCount).ToArray();
                    }
                    if (hasMesh) bounds.Encapsulate(renderer.bounds);
                    else { bounds = renderer.bounds; hasMesh = true; }
                }
                if (!hasMesh) throw new InvalidOperationException($"No mesh renderers on {source.name}.");
                var camera = preview.camera;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Backdrop;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(.01f, bounds.extents.magnitude * 1.16f);
                camera.nearClipPlane = .001f;
                camera.farClipPlane = camera.orthographicSize * 12f;
                camera.transform.position = bounds.center + direction.normalized * camera.orthographicSize * 4f;
                camera.transform.LookAt(bounds.center);
                preview.lights[0].intensity = 2.4f;
                preview.lights[1].intensity = 1f;
                preview.ambientColor = new Color(.48f, .53f, .58f);
                preview.BeginPreview(new Rect(0, 0, IconSize, IconSize), GUIStyle.none);
                preview.Render(true);
                var render = preview.EndPreview();
                var previous = RenderTexture.active;
                var icon = new Texture2D(render.width, render.height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = (RenderTexture)render;
                    icon.ReadPixels(new Rect(0, 0, render.width, render.height), 0, 0);
                    var pixels = icon.GetPixels32();
                    for (int index = 0; index < pixels.Length; index++)
                    {
                        var pixel = pixels[index];
                        pixels[index] = new Color32(DisplayChannel(pixel.r), DisplayChannel(pixel.g),
                            DisplayChannel(pixel.b), 255);
                    }
                    icon.SetPixels32(pixels);
                    icon.Apply();
                    File.WriteAllBytes($"{Output}/{id}.png", icon.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous;
                    UnityEngine.Object.DestroyImmediate(icon);
                }
                Debug.Log($"INVENTORY ICON {id}: {source.name}");
            }
            finally
            {
                preview.Cleanup();
                if (torchMaterial) UnityEngine.Object.DestroyImmediate(torchMaterial);
            }
        }
    }
}
