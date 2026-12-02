using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    public static class GameplayPropScenePass
    {
        const string CleanupPath = "Assets/_Project/Art/Props/Shared/SceneMeshes";
        const string VisualPrefix = "Production ";
        static readonly Quaternion FaceAisle = Quaternion.Euler(0, 180, 0);
        static readonly string[] BeaconProxies =
        {
            "Beacon Iron Pedestal", "Fresnel Brass Housing", "Beacon Concentric Glass Lens",
            "Beacon Cast-Iron Pedestal", "Fresnel Concentric Brass Collar",
            "Fresnel Prism Ring Assembly", "Fresnel Filament Bulb 2600K"
        };
        static readonly HashSet<string> CrankDetails = new()
            { "Crank Handle", "Crank Gearbox Housing", "Fresnel Spur Gear", "Iron Crank Crankshaft", "Turned Wooden Crank Knob" };
        static readonly HashSet<string> RadioProxies = new()
            { "Analogue Radio Case", "Radio Face", "Tuning Scale", "Radio Dial Tick", "Radio Knob" };
        static readonly HashSet<string> CrankProxies = new() { "Lamp Hand-Crank Stand", "Crank Wheel" };

        [MenuItem("TheLightHouse/Art/Apply Gameplay Props To Campaign")]
        public static void ApplyAll()
        {
            for (int act = 1; act <= 5; act++)
            {
                var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                Apply(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        static void Apply(Scene scene)
        {
            bool stormCrank = scene.name is "Act3" or "Act4" or "Act5";
            var lamp = UnityEngine.Object.FindAnyObjectByType<LampController>();
            var radio = UnityEngine.Object.FindAnyObjectByType<Radio>(FindObjectsInactive.Include);
            var state = UnityEngine.Object.FindAnyObjectByType<GameStateMachine>();
            if (lamp && Install("FresnelBeacon", lamp.transform,
                        OnLanternDeck(lamp.transform.position), FaceAisle) is { } beacon)
            {
                var binding = Binding(beacon);
                GameplayPropAssets.Set(binding, "lamp", lamp);
                GameplayPropAssets.Set(binding, "campaign", state);
                var earlierGlow = GameObject.Find("Beacon Chamber Radiant Light")?.GetComponent<Light>();
                var finalGlow = GameObject.Find("Beacon Chamber 2600K Glow")?.GetComponent<Light>();
                if (finalGlow && earlierGlow) earlierGlow.enabled = false;
                GameplayPropAssets.Set(binding, "chamberLight", finalGlow ? finalGlow : earlierGlow);
                GameplayPropAssets.Set(lamp.GetComponent<LanternInteract>(), "serviceAnchor", beacon.Anchor("ValveGrip"));
                HideRenderers(lamp.gameObject);
                HideRenderers(GameObject.Find("LampMechanism"), true);
                foreach (var name in BeaconProxies)
                    HideRenderers(GameObject.Find(name));

                if (scene.name == "Act1")
                {
                    var cabinet = GameObject.Find("Lantern Tool Cabinet");
                    var panel = GameObject.Find("Beacon Wall Knife Switch");
                    var boxParent = panel ? panel.transform : cabinet ? cabinet.transform : lamp.transform;
                    var origin = panel ? panel.transform.position + panel.transform.right * .46f - Vector3.up * .28f
                        : cabinet ? cabinet.transform.position + new Vector3(0f, -.45f, -.43f)
                        : OnLanternDeck(lamp.transform.position) + new Vector3(.78f, .22f, -.54f);
                    var old = GameObject.Find(VisualPrefix + "FuseBox");
                    if (old && old.transform.parent != boxParent) old.transform.SetParent(boxParent, true);
                    var box = Install("FuseBox", boxParent, origin, panel ? panel.transform.rotation : FaceAisle);
                    if (box && panel) MountFuseBox(panel.transform, box.transform);
                }
            }

            if (radio && Install("MaritimeRadio", radio.transform,
                    radio.transform.position + Vector3.down * .168f, radio.transform.rotation * FaceAisle) is { } set)
            {
                HideRenderers(radio.gameObject);
                var tracker = radio.GetComponent<RadioSignalTracker>();
                GameplayPropAssets.Set(Binding(set), "radio", tracker);
                GameplayPropAssets.Set(tracker, "tuningGrip", set.Anchor("TuningGrip"));
                GameplayPropAssets.Set(radio, "tuningGrip", set.Anchor("TuningGrip"));
                RemoveCombinedProxies(scene.name, GameObject.Find("RadioOffice"), RadioProxies);
            }

            if (scene.name is "Act1" or "Act2")
            {
                foreach (var fuel in UnityEngine.Object.FindObjectsByType<FuelCan>(
                             FindObjectsInactive.Include))
                {
                    if (Install("FuelJerrycan", fuel.transform, FuelBase(fuel.transform),
                            fuel.transform.rotation * FaceAisle) is not { } can) continue;
                    HideRenderers(fuel.gameObject);
                    GameplayPropAssets.Set(fuel, "carryGrip", can.Anchor("CarryGrip"));
                }
            }

            var crank = UnityEngine.Object.FindAnyObjectByType<CrankStation>();
            if (stormCrank && crank && Install("EmergencyDynamo", crank.transform,
                    OnLanternDeck(crank.transform.position), crank.transform.rotation * FaceAisle) is { } dynamo)
            {
                HideRenderers(crank.gameObject);
                foreach (var candidate in crank.GetComponentsInChildren<Renderer>(true))
                    if (CrankDetails.Contains(candidate.name)) candidate.enabled = false;
                var binding = Binding(dynamo);
                GameplayPropAssets.Set(binding, "crank", crank);
                GameplayPropAssets.Set(binding, "lamp", lamp);
                GameplayPropAssets.Set(crank, "rightGrip", dynamo.Anchor("CrankRightGrip"));
                GameplayPropAssets.Set(crank, "leftGrip", dynamo.Anchor("CrankLeftGrip"));
                var stand = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                    .FirstOrDefault(node => node.name == "Lamp Hand-Crank Stand");
                RemoveCombinedProxies(scene.name, stand && stand.parent ? stand.parent.gameObject : null, CrankProxies);
            }

            if (scene.name == "Act2") PlaceAxePickup();
            if (scene.name is "Act2" or "Act3") BindAxeEquipment();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void PlaceAxePickup()
        {
            var prefab = GameplayPropAssets.Load("FireAxePickup");
            if (!prefab) return;
            var reserve = UnityEngine.Object.FindObjectsByType<FuelCan>(
                FindObjectsInactive.Include).FirstOrDefault(item => item.name == "Reserve Fuel Can");
            if (!reserve) return;
            var existing = UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include)
                .FirstOrDefault(item => item.ItemId == CampaignAxeEquipment.ItemId);
            if (!existing)
            {
                var pickup = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                pickup.name = "Fire Axe Pickup";
                var pos = reserve.transform.position + new Vector3(.68f, -.49f, -.13f);
                Physics.SyncTransforms();
                if (Physics.Raycast(pos + Vector3.up * .85f, Vector3.down, out var floor, 1.4f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > .7f)
                    pos.y = floor.point.y + .03f;
                pickup.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, -12));
            }
        }

        static void BindAxeEquipment()
        {
            var held = GameplayPropAssets.Load("FireAxe");
            var player = GameObject.Find("Player");
            if (!held || !player) return;
            var combat = player.GetComponent<AxeCombat>() ?? player.AddComponent<AxeCombat>();
            combat.enabled = false;
            GameplayPropAssets.Set(combat, "equippedVisual", held);
            GameplayPropAssets.Set(combat, "cameraTransform", player.GetComponentInChildren<Camera>().transform);
            var config = new SerializedObject(combat);
            config.FindProperty("shoveKey").intValue = (int)Key.G;
            config.ApplyModifiedPropertiesWithoutUndo();

            var equipment = player.GetComponent<CampaignAxeEquipment>() ?? player.AddComponent<CampaignAxeEquipment>();
            GameplayPropAssets.Set(equipment, "inventory", player.GetComponent<Inventory>());
            GameplayPropAssets.Set(equipment, "combat", combat);
            GameplayPropAssets.Set(equipment, "player", player.GetComponent<FirstPersonController>());
        }

        static GameplayPropVisual Install(string name, Transform owner, Vector3 position, Quaternion rotation)
        {
            var prefab = GameplayPropAssets.Load(name);
            if (!prefab) return null;
            string label = VisualPrefix + name;
            if (owner.Find(label) is { } current)
            {
                current.SetPositionAndRotation(position, rotation);
                return current.GetComponent<GameplayPropVisual>();
            }
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            root.name = label;
            root.transform.SetPositionAndRotation(position, rotation);
            root.transform.SetParent(owner, true);
            return root.GetComponent<GameplayPropVisual>();
        }

        static Vector3 FuelBase(Transform owner)
        {
            var position = owner.position;
            Physics.SyncTransforms();
            var surface = Physics.RaycastAll(position + Vector3.up * .55f, Vector3.down, 1.45f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(hit => !hit.transform.IsChildOf(owner) && hit.normal.y > .7f && hit.point.y <= position.y + .18f)
                .OrderBy(hit => hit.distance).ToArray();
            position.y = surface.Length > 0 ? surface[0].point.y + .018f
                : owner.name == "Reserve Fuel Can" ? position.y + .018f : position.y - .49f;
            return position;
        }

        static void MountFuseBox(Transform panel, Transform box)
        {
            var material = GameObject.Find("Beacon Cast-Iron Pedestal")?.GetComponent<Renderer>()?.sharedMaterial;
            foreach (float height in new[] { .10f, .36f })
            {
                string name = height < .2f ? "Fuse mount lower rail" : "Fuse mount upper rail";
                var rail = panel.Find(name);
                if (!rail)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = name;
                    UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
                    if (material) cube.GetComponent<Renderer>().sharedMaterial = material;
                    rail = cube.transform;
                    rail.SetParent(panel, true);
                }
                var end = box.position + Vector3.up * height - box.forward * .16f;
                var start = panel.position + Vector3.up * (end.y - panel.position.y) - panel.forward * .03f;
                var span = end - start;
                rail.SetPositionAndRotation((start + end) * .5f, Quaternion.LookRotation(span));
                rail.localScale = new Vector3(.052f, .048f, span.magnitude + .10f);
            }
        }

        static Vector3 OnLanternDeck(Vector3 ownerPosition) =>
            new(ownerPosition.x, LighthouseLayoutSettings.LanternDeckHeight + .02f, ownerPosition.z);

        static PropRuntimeBinding Binding(GameplayPropVisual visual)
        {
            var binding = visual.GetComponent<PropRuntimeBinding>() ?? visual.gameObject.AddComponent<PropRuntimeBinding>();
            GameplayPropAssets.Set(binding, "visual", visual);
            return binding;
        }

        static void HideRenderers(GameObject root, bool descendants = false)
        {
            if (!root) return;
            var renderers = descendants ? root.GetComponentsInChildren<Renderer>(true) : root.GetComponents<Renderer>();
            foreach (var renderer in renderers) renderer.enabled = false;
        }

        // ReferenceVisualPass batches each room into shared meshes and retains the source transforms.
        static void RemoveCombinedProxies(string act, GameObject area, HashSet<string> names)
        {
            if (!area) return;
            var sources = area.GetComponentsInChildren<Transform>(true).Where(child => names.Contains(child.name)).ToArray();
            if (sources.Length == 0) return;
            var points = new HashSet<Vector3Int>();
            foreach (var source in sources)
            {
                var type = source.name is "Radio Knob" or "Crank Wheel" ? PrimitiveType.Cylinder : PrimitiveType.Cube;
                var sample = GameObject.CreatePrimitive(type);
                foreach (var vertex in sample.GetComponent<MeshFilter>().sharedMesh.vertices)
                    points.Add(PositionKey(source.TransformPoint(vertex)));
                UnityEngine.Object.DestroyImmediate(sample);
                HideRenderers(source.gameObject);
            }

            int removed = 0;
            foreach (var filter in area.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable || mesh.subMeshCount != 1) continue;
                bool[] marked = mesh.vertices.Select(v => points.Contains(PositionKey(filter.transform.TransformPoint(v)))).ToArray();
                int[] triangles = mesh.triangles;
                var keep = new List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    if (marked[a] && marked[b] && marked[c]) { removed++; continue; }
                    keep.Add(a);
                    keep.Add(b);
                    keep.Add(c);
                }
                if (keep.Count == triangles.Length) continue;
                var replacement = UnityEngine.Object.Instantiate(mesh);
                replacement.SetTriangles(keep, 0);
                Directory.CreateDirectory(CleanupPath);
                AssetDatabase.Refresh();
                string sourceId = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mesh));
                string path = $"{CleanupPath}/{act}_{area.name}_{sourceId}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing)
                {
                    EditorUtility.CopySerialized(replacement, existing);
                    UnityEngine.Object.DestroyImmediate(replacement);
                    replacement = existing;
                }
                else AssetDatabase.CreateAsset(replacement, path);
                filter.sharedMesh = replacement;
            }
            Debug.Log($"[{act}] Removed {removed} legacy {area.name} proxy triangles.");
        }

        static Vector3Int PositionKey(Vector3 value) => Vector3Int.RoundToInt(value * 10000f);
    }
}
