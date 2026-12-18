using System.IO;
using Unity.AI.Navigation;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    public static class WorldRepairBuilder
    {
        [MenuItem("TheLightHouse/Environment/Apply World Repair to All Acts")]
        public static void ApplyAll()
        {
            ConfigureMovement();
            WorldRepairAudit.ForEachAct(act =>
            {
                var scene = SceneManager.GetActiveScene();
                ApplyMovement();
                KeeperRoomExtension.ApplyCurrent();
                WorldDoorBuilder.ApplyCurrent(scene.name);
                WorldRoomsBuilder.ApplyCurrent(act);
                WorldExteriorBuilder.ApplyCurrent();
                HarrowRockHeadlands.ApplyCurrent();
                ClearTowerStairApproach();
                LighthouseInteriorJointRepair.ApplyStairFinish();
                RelocateLegacyLanternSpawn(act);
                GameplayTowerHeight.ApplyCurrent();
                WorldRoomsBuilder.FitLanternControl();
                GameplayTowerExterior.ApplyCurrent();
                IslandPassages.Apply(scene);
                WorldCollisionLayers.ApplyCurrent();
                BakeNavigation(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            });
            AssetDatabase.SaveAssets();
        }

        public static void ApplyMovementAll()
        {
            ConfigureMovement();
            WorldRepairAudit.ForEachAct(_ =>
            {
                ApplyMovement();
                var scene = SceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            });
            AssetDatabase.SaveAssets();
        }

        private static void ClearTowerStairApproach()
        {
            foreach (string name in new[]
            {
                "Floor 1 Door", "Vestibule Supply Crate 1", "Vestibule Supply Crate 2",
                "Boot Stool Bench", "Keeper Boot L", "Keeper Boot R", "Tower Vestibule Barrel",
                "Vestibule Coat Rack", "Coat Peg 0", "Coat Peg 1", "Coat Peg 2", "Coat Peg 3",
                "Yellow Slicker Torso", "Yellow Slicker Hood", "Navy Coat Torso", "Keeper Cap Crown",
                "Utility Barrel 1", "Utility Barrel 2", "Maritime Supply Crate 1", "Maritime Supply Crate 2",
                "Cellar Arch Jamb Left", "Cellar Arch Jamb Right", "Cellar Arch Lintel Beam",
                "Vestibule Photo Frame 1", "Vestibule Photo Canvas 1",
                "Vestibule Photo Frame 2", "Vestibule Photo Canvas 2"
            })
            {
                var prop = GameObject.Find(name);
                if (prop) prop.SetActive(false);
            }
        }

        private static void RelocateLegacyLanternSpawn(int act)
        {
            if (act < 2) return;
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            if (!player) return;
            Vector3 spawn = player.transform.position;
            if ((spawn - new Vector3(0f, 8.8f, -1.5f)).sqrMagnitude > .01f) return;
            player.transform.position = new Vector3(0f, ArchitectureCollisionOverhaul.Levels[3] + .08f, -2.6f);
        }

        private static void BakeNavigation(Scene scene)
        {
            string folder = $"{WorldRepairAudit.SceneDirectory}/{scene.name}";
            Directory.CreateDirectory(folder);
            foreach (var surface in WorldRepairAudit.Find<NavMeshSurface>())
            {
                if (!surface.isActiveAndEnabled) continue;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.overrideVoxelSize = true;
                surface.voxelSize = .08f;
                surface.minRegionArea = .5f;
                surface.layerMask = ~LayerMask.GetMask("Player", "Props", "Triggers", "Viewmodel", "Stalker", "Drowned", "Water");
                var previous = surface.navMeshData;
                string path = previous ? AssetDatabase.GetAssetPath(previous) : "";
                if (string.IsNullOrEmpty(path) || !path.StartsWith(folder + "/"))
                    path = $"{folder}/NavMesh-{surface.name}.asset";
                surface.BuildNavMesh();
                var baked = surface.navMeshData;
                if (!baked || baked == previous) continue;
                var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
                baked.name = Path.GetFileNameWithoutExtension(path);
                if (!saved)
                {
                    AssetDatabase.CreateAsset(baked, path);
                    continue;
                }
                surface.RemoveData();
                EditorUtility.CopySerialized(baked, saved);
                Object.DestroyImmediate(baked);
                surface.navMeshData = saved;
                surface.AddData();
                EditorUtility.SetDirty(saved);
            }
        }

        private static void ConfigureMovement()
        {
            WorldCollisionLayers.ConfigureProject();
            var settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            settings.standingHeight = 1.8f;
            settings.capsuleRadius = .4f;
            settings.skinWidth = .08f;
            settings.slopeLimit = 45f;
            settings.stepOffset = .3f;
            settings.standingCameraHeight = 1.62f;
            EditorUtility.SetDirty(settings);
        }

        private static void ApplyMovement()
        {
            var settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            var actions = Resources.Load<InputActionAsset>("InputSystem_Actions");
            foreach (var behaviour in WorldRepairAudit.Find<MonoBehaviour>())
            {
                var serialized = new SerializedObject(behaviour);
                var input = serialized.FindProperty("inputActions");
                if (input == null || input.propertyType != SerializedPropertyType.ObjectReference ||
                    input.objectReferenceValue || input.type != "PPtr<$InputActionAsset>") continue;
                input.objectReferenceValue = actions;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (var player in WorldRepairAudit.Find<FirstPersonController>())
            {
                if (!player.TryGetComponent<PlayerHealthState>(out var health))
                    health = player.gameObject.AddComponent<PlayerHealthState>();
                foreach (var spot in WorldRepairAudit.Find<HidingSpot>())
                {
                    var properties = new SerializedObject(spot);
                    var reference = properties.FindProperty("player");
                    if (reference.objectReferenceValue) continue;
                    reference.objectReferenceValue = health;
                    properties.ApplyModifiedPropertiesWithoutUndo();
                }
                var capsule = player.GetComponent<CharacterController>();
                capsule.height = settings.standingHeight;
                capsule.radius = settings.capsuleRadius;
                capsule.center = Vector3.up * capsule.height * .5f;
                capsule.stepOffset = settings.stepOffset;
                capsule.slopeLimit = settings.slopeLimit;
                capsule.skinWidth = settings.skinWidth;
                capsule.minMoveDistance = 0f;
            }

            WorldCollisionLayers.ApplyCurrent();
            foreach (var menu in WorldRepairAudit.Find<PauseMenu>())
                LighthouseLayoutBuilder.AddUnstuckButton(menu);
        }
    }
}
