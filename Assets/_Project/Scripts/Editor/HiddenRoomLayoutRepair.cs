using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class HiddenRoomLayoutRepair
    {
        private const string Materials = "Assets/_Project/Materials/Reference/";

        [MenuItem("TheLightHouse/Environment/Repair Hidden Room (Acts 4–5)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Exit Play Mode and save open scenes before repairing the hidden room.");

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                for (int act = 4; act <= 5; act++)
                {
                    var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                    ApplyCurrent(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        internal static void ApplyCurrent(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var shelf = roots.Select(root => root.GetComponent<HiddenCellarRoom>()).First(value => value);
            var room = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(value => value.name == "Secret Recorded Radio Room");
            var workbench = room.Find("Radio & Ledger Workbench").GetComponent<BoxCollider>();
            var recorder = PlaceOnWorkbench<RecordedTransmitter>(roots, room, "Marta reel-to-reel recorder", workbench);
            PlaceOnWorkbench<Ledger>(roots, room, "Harbor board ledger", workbench);

            var alternatePlayback = recorder.GetComponent<ReelToReelRecording>();
            if (alternatePlayback)
                alternatePlayback.enabled = false;
            var recorderData = new SerializedObject(recorder);
            var greeting = recorderData.FindProperty("martaVoiceLine");
            if (!greeting.objectReferenceValue)
                greeting.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Voice.VoiceLine>(
                    "Assets/_Project/Audio/Voice/Lines/A1_MARTA_001.asset");
            recorderData.ApplyModifiedPropertiesWithoutUndo();

            var reels = recorder.GetComponent<ReelRotator>();
            if (!reels)
                reels = recorder.gameObject.AddComponent<ReelRotator>();
            var reelData = new SerializedObject(reels);
            reelData.FindProperty("leftReel").objectReferenceValue = recorder.transform.Find("Magnetic Tape Reel Left");
            reelData.FindProperty("rightReel").objectReferenceValue = recorder.transform.Find("Magnetic Tape Reel Right");
            reelData.FindProperty("rotationAxis").vector3Value = Vector3.up;
            reelData.ApplyModifiedPropertiesWithoutUndo();

            PlaceBarrelRack(shelf.transform, room);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static T PlaceOnWorkbench<T>(GameObject[] roots, Transform room, string name, BoxCollider workbench)
            where T : Component
        {
            var prop = room.Find(name);
            var original = roots.SingleOrDefault(root => root.name == name && root.GetComponent<T>());
            if (original)
            {
                original.transform.SetParent(room, false);
                original.transform.SetLocalPositionAndRotation(prop.localPosition, prop.localRotation);
                original.transform.localScale = prop.localScale;
                original.GetComponent<MeshRenderer>().sharedMaterials = prop.GetComponent<MeshRenderer>().sharedMaterials;
                while (prop.childCount > 0)
                    prop.GetChild(0).SetParent(original.transform, false);
                Object.DestroyImmediate(prop.gameObject);
                prop = original.transform;
            }

            Physics.SyncTransforms();
            Bounds bounds = prop.GetComponent<BoxCollider>().bounds;
            prop.position += Vector3.up * (workbench.bounds.max.y - bounds.min.y);
            if (!prop.TryGetComponent<T>(out var interactable)) interactable = prop.gameObject.AddComponent<T>();
            return interactable;
        }

        private static void PlaceBarrelRack(Transform shelf, Transform room)
        {
            Physics.SyncTransforms();
            var left = room.Find("Secret Room Doorway Jamb L").GetComponent<BoxCollider>().bounds;
            var right = room.Find("Secret Room Doorway Jamb R").GetComponent<BoxCollider>().bounds;
            var width = right.min.x - left.max.x;
            const float height = 2.12f;
            const float depth = .42f;
            shelf.SetPositionAndRotation(
                new Vector3((left.max.x + right.min.x) * .5f, left.min.y + height * .5f + .08f, left.min.z - depth * .5f),
                Quaternion.identity);
            shelf.localScale = Vector3.one;
            shelf.GetComponent<BoxCollider>().size = new Vector3(width, height, depth);
            shelf.GetComponent<MeshRenderer>().enabled = false;
            if (shelf.childCount > 0)
                return;

            var wood = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Oak Barrel.mat");
            var iron = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Barrel Iron Hoop.mat");
            AddShelfPart(shelf, PrimitiveType.Cube, "Rack Backing", Vector3.zero, new Vector3(width, height, .12f), wood);
            for (int row = 0; row < 2; row++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var center = new Vector3(side * width * .24f, -.5f + row, -.12f);
                    AddShelfPart(shelf, PrimitiveType.Cylinder, "Barrel", center, new Vector3(.72f, .44f, .47f), wood);
                    foreach (float offset in new[] { -.29f, .29f })
                        AddShelfPart(shelf, PrimitiveType.Cylinder, "Iron Hoop", center + Vector3.up * offset,
                            new Vector3(.74f, .027f, .49f), iron);
                }
            }
        }

        private static void AddShelfPart(Transform rack, PrimitiveType type, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(rack, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }
}
