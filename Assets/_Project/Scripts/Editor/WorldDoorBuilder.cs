using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class WorldDoorBuilder
    {
        private const string ProfileDirectory = "Assets/_Project/Settings/Doors";

        internal static void ApplyCurrent(string act)
        {
            Directory.CreateDirectory(ProfileDirectory);
            Physics.SyncTransforms();
            ShareCraneDoor();
            WidenBalcony();
            WidenCottage();
            ClearCottageApproach();
            WidenTowerDoor();
            MakeBoatShedDoors();
            PairBoatShedDoors();
            Physics.SyncTransforms();

            foreach (var door in WorldRepairAudit.Find<Door>().Where(d => d.isActiveAndEnabled))
            {
                var serialized = new SerializedObject(door);
                if (door.DoorId == "cellar-door")
                {
                    serialized.FindProperty("locked").boolValue = act == "Act1" || act == "Act2" || act == "Act4";
                    serialized.FindProperty("unlockBeat").stringValue = act == "Act2" ? "A2-B01" : "";
                }
                if (door.DoorId == "tower-front-door")
                    serialized.FindProperty("blockDuringActTwo").boolValue = act == "Act2";

                BoxCollider leaf = FindLeaf(door);
                if (leaf)
                {
                    Vector3 size = Vector3.Scale(leaf.size, leaf.transform.lossyScale);
                    var profile = Profile(door, size);
                    serialized.FindProperty("leaf").objectReferenceValue = leaf;
                    serialized.FindProperty("config").objectReferenceValue = profile;
                    GameObjectUtility.SetStaticEditorFlags(door.gameObject, 0);
                    GameObjectUtility.SetStaticEditorFlags(leaf.gameObject, 0);
                    foreach (var child in leaf.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
                    if (!leaf.TryGetComponent<NavMeshModifier>(out var modifier))
                        modifier = leaf.gameObject.AddComponent<NavMeshModifier>();
                    modifier.ignoreFromBuild = true;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        internal static BoxCollider FindLeaf(Door door)
        {
            var serialized = new SerializedObject(door);
            var configured = serialized.FindProperty("leaf").objectReferenceValue as BoxCollider;
            if (configured && configured.enabled && configured.transform.IsChildOf(door.transform)) return configured;
            return door.GetComponentsInChildren<BoxCollider>()
                .Where(c => c.enabled && !c.isTrigger)
                .OrderByDescending(c => c.bounds.size.sqrMagnitude).FirstOrDefault();
        }

        private static DoorConfig Profile(Door door, Vector3 size)
        {
            string id = string.Concat(door.DoorId.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-'));
            string path = $"{ProfileDirectory}/{id}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<DoorConfig>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<DoorConfig>();
                var legacy = new SerializedObject(door);
                profile.openLoudness = profile.closeLoudness = legacy.FindProperty("loudness").floatValue;
                profile.slamLoudness = legacy.FindProperty("slamLoudness").floatValue;
                profile.lockedClip = legacy.FindProperty("rattle").objectReferenceValue as AudioClip;
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.width = size.x;
            profile.height = size.y;
            profile.hingeOnRight = door.name.EndsWith(" Right") || door.name.EndsWith("Right (Ajar)");
            if (door.name.StartsWith("Keeper House Front Door")) profile.swingAngle = 82f;
            if (door is LockedRoomDoor)
            {
                profile.keyId = "CraneRoomKey";
                profile.keyName = "Crane's room key";
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ShareCraneDoor()
        {
            var locked = WorldRepairAudit.Find<LockedRoomDoor>().FirstOrDefault();
            var ordinary = GameObject.Find("Floor 3 Door")?.GetComponent<Door>();
            if (!locked || !ordinary || !ordinary.enabled) return;
            var ordinaryLeaf = FindLeaf(ordinary);
            if (!ordinaryLeaf) return;
            foreach (var collider in locked.GetComponentsInChildren<Collider>()) collider.enabled = false;
            foreach (var renderer in locked.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            locked.transform.localScale = Vector3.one;
            locked.transform.SetPositionAndRotation(ordinary.transform.position, ordinary.transform.rotation);
            ordinaryLeaf.transform.SetParent(locked.transform, true);
            ordinary.enabled = false;
        }

        private static void WidenBalcony()
        {
            var door = GameObject.Find("Lantern Balcony Door")?.GetComponent<Door>();
            if (!door) return;
            var leaf = FindLeaf(door);
            if (!leaf) return;
            var oldSize = Vector3.Scale(leaf.size, leaf.transform.lossyScale);
            if (oldSize.x >= 1f && oldSize.y >= 2.1f) return;

            Vector3 center = leaf.bounds.center;
            var axis = door.transform.right;
            var pivot = door.transform.position;
            const float width = 1.04f, height = 2.13f;
            door.transform.position = new Vector3(center.x, pivot.y, center.z) - axis * (width * .5f);
            leaf.transform.localPosition = new Vector3(width * .5f, height * .5f + .01f, 0f);
            leaf.transform.localScale = new Vector3(width - .02f, height, oldSize.z);
            Resize("Balcony Door Jamb L", new Vector3(center.x, pivot.y + 1.085f, center.z) - axis * .57f, new(.10f, 2.17f, .18f));
            Resize("Balcony Door Jamb R", new Vector3(center.x, pivot.y + 1.085f, center.z) + axis * .57f, new(.10f, 2.17f, .18f));
            Resize("Balcony Door Lintel", new Vector3(center.x, pivot.y + 2.25f, center.z), new(1.24f, .16f, .18f));
        }

        private static void WidenCottage()
        {
            var door = GameObject.Find("Keeper House Front Door")?.GetComponent<Door>();
            if (!door) return;
            var existing = GameObject.Find("Keeper House Front Door Right");
            if (existing) return;
            var leaf = FindLeaf(door);
            if (!leaf) return;
            RestoreFacadeRendering();
            const float floor = .15f, x = -8.5f, z = -9.05f, width = 1.8f, height = 2.4f;
            var left = new Vector3(x - width / 2f, floor, z);
            var right = new Vector3(x + width / 2f, floor, z);
            door.transform.position = left;
            leaf.transform.localPosition = new Vector3(.45f, height * .5f, 0f);
            leaf.transform.localScale = new Vector3(.88f, height - .02f, .08f);
            var second = new GameObject("Keeper House Front Door Right", typeof(Door));
            second.transform.SetParent(door.transform.parent, true);
            second.transform.position = right;
            second.transform.rotation = door.transform.rotation;
            var secondLeaf = Object.Instantiate(leaf.gameObject, second.transform);
            secondLeaf.name = "Operable Leaf";
            secondLeaf.transform.localPosition = new Vector3(-.45f, height * .5f, 0f);
            SetId(second.GetComponent<Door>(), "keeper-house-front-door-right");
            var primary = new SerializedObject(door);
            primary.FindProperty("pairedDoor").objectReferenceValue = second.GetComponent<Door>();
            primary.ApplyModifiedPropertiesWithoutUndo();
            var secondary = new SerializedObject(second.GetComponent<Door>());
            secondary.FindProperty("pairedDoor").objectReferenceValue = door;
            secondary.ApplyModifiedPropertiesWithoutUndo();

            Resize("Front West", new(-10.95f, 1.5f, -9f), new(3.10f, 3f, .30f));
            Resize("Front East", new(-6.40f, 1.5f, -9f), new(2.40f, 3f, .30f));
            Resize("Front Lintel", new(x, 2.775f, -9f), new(width, .45f, .30f));
            foreach (var item in WorldRepairAudit.Find<Transform>().Where(t => Mathf.Abs(t.position.z - z) < .23f &&
                         Mathf.Abs(t.position.x - x) < 1.6f))
            {
                float side = Mathf.Sign(item.position.x - x);
                switch (item.name)
                {
                    case "Fixed Door Jamb":
                        item.position = new Vector3(x + side * .96f, floor + height * .5f, z);
                        item.localScale = new Vector3(.12f, height, .22f);
                        break;
                    case "Masonry Door Reveal":
                        item.position = new Vector3(x + side * 1.23f, floor + height * .5f, z + .15f);
                        item.localScale = new Vector3(.55f, height, .6f);
                        break;
                    case "Fixed Door Header":
                        item.position = new Vector3(x, floor + height + .06f, z);
                        item.localScale = new Vector3(2.04f, .12f, .22f);
                        break;
                    case "Door Threshold":
                        item.localScale = new Vector3(1.96f, .07f, .30f);
                        break;
                }
            }
        }

        private static void ClearCottageApproach()
        {
            const float center = -8.5f;
            foreach (var reveal in WorldRepairAudit.Find<Transform>().Where(item => item.name == "Masonry Door Reveal" &&
                Mathf.Abs(item.position.z + 9.05f) < .23f && Mathf.Abs(item.position.x - center) < 1.6f))
            {
                reveal.position = new Vector3(reveal.position.x, reveal.position.y, -9.03f);
                reveal.localScale = new Vector3(reveal.localScale.x, reveal.localScale.y, .32f);
            }
        }

        private static void WidenTowerDoor()
        {
            var door = GameObject.Find("Tower Door")?.GetComponent<Door>();
            if (!door) return;
            var leaf = FindLeaf(door);
            if (!leaf) return;
            door.transform.position = new Vector3(-.70f, .15f, -6.50f);
            leaf.transform.localPosition = new Vector3(.70f, 1.125f, 0f);
            leaf.transform.localScale = new Vector3(1.38f, 2.25f, .08f);
            Resize("Tower Door Left Jamb", new(-.79f, 1.25f, -6.58f), new(.18f, 2.20f, .28f));
            Resize("Tower Door Right Jamb", new(.79f, 1.25f, -6.58f), new(.18f, 2.20f, .28f));
            Resize("Tower Door Lintel", new(0, 2.44f, -6.58f), new(1.76f, .18f, .28f));
            foreach (var frame in WorldRepairAudit.Find<Transform>().Where(item => Mathf.Abs(item.position.z + 6.50f) < .22f &&
                Mathf.Abs(item.position.x) < 1.4f))
            {
                if (frame.name == "Fixed Door Jamb")
                    frame.position = new Vector3(Mathf.Sign(frame.position.x) * .76f, frame.position.y, frame.position.z);
                if (frame.name == "Masonry Door Reveal")
                    frame.position = new Vector3(Mathf.Sign(frame.position.x) * 1.04f, frame.position.y, frame.position.z);
                if (frame.name == "Fixed Door Header")
                    frame.localScale = new Vector3(1.64f, frame.localScale.y, frame.localScale.z);
            }
        }

        private static void RestoreFacadeRendering()
        {
            var walls = new[] { "Front West", "Front East", "Front Lintel" }.Select(GameObject.Find)
                .Where(wall => wall && !wall.GetComponent<Renderer>() && wall.GetComponent<BoxCollider>()).ToArray();
            if (walls.Length == 0 || !walls[0].transform.parent) return;
            var parent = walls[0].transform.parent;
            var boxes = walls.Select(wall =>
            {
                return wall.GetComponent<BoxCollider>().bounds;
            }).ToArray();
            foreach (var filter in parent.GetComponentsInChildren<MeshFilter>())
            {
                var source = filter.sharedMesh;
                if (!source || !source.isReadable || source.subMeshCount != 1 ||
                    !filter.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                Vector3[] vertices = source.vertices;
                int[] triangles = source.triangles;
                var kept = new System.Collections.Generic.List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = filter.transform.TransformPoint(vertices[triangles[i]]);
                    Vector3 b = filter.transform.TransformPoint(vertices[triangles[i + 1]]);
                    Vector3 c = filter.transform.TransformPoint(vertices[triangles[i + 2]]);
                    var minimum = Vector3.Min(a, Vector3.Min(b, c));
                    var maximum = Vector3.Max(a, Vector3.Max(b, c));
                    if (boxes.Any(box => IsWallFace(box, minimum, maximum))) continue;
                    kept.Add(triangles[i]);
                    kept.Add(triangles[i + 1]);
                    kept.Add(triangles[i + 2]);
                }
                if (triangles.Length - kept.Count < walls.Length * 36) continue;
                var rebuilt = Object.Instantiate(source);
                rebuilt.SetTriangles(kept, 0);
                string act = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                string name = string.Concat(filter.name.Select(c => char.IsLetterOrDigit(c) ? c : '-'));
                string folder = $"Assets/_Project/Art/ArchitectureRepair/{act}";
                Directory.CreateDirectory(folder);
                filter.sharedMesh = ArchitectureMeshBuilder.Persist(rebuilt, $"{folder}/CottageFacade-{name}.asset");
                var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var cube = primitive.GetComponent<MeshFilter>().sharedMesh;
                foreach (var wall in walls)
                {
                    wall.AddComponent<MeshFilter>().sharedMesh = cube;
                    wall.AddComponent<MeshRenderer>().sharedMaterial = renderer.sharedMaterial;
                }
                Object.DestroyImmediate(primitive);
                break;
            }
        }

        private static bool IsWallFace(Bounds wall, Vector3 min, Vector3 max)
        {
            const float epsilon = .003f;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(max[axis] - min[axis]) > epsilon) continue;
                if (Mathf.Min(Mathf.Abs(min[axis] - wall.min[axis]), Mathf.Abs(min[axis] - wall.max[axis])) > epsilon) continue;
                int sideA = (axis + 1) % 3, sideB = (axis + 2) % 3;
                if (Mathf.Abs(min[sideA] - wall.min[sideA]) < epsilon && Mathf.Abs(max[sideA] - wall.max[sideA]) < epsilon &&
                    Mathf.Abs(min[sideB] - wall.min[sideB]) < epsilon && Mathf.Abs(max[sideB] - wall.max[sideB]) < epsilon)
                    return true;
            }
            return false;
        }

        private static void MakeBoatShedDoors()
        {
            var shed = GameObject.Find("Weathered Coastal Boat Shed");
            if (!shed) return;
            foreach (bool south in new[] { false, true })
            {
                string name = south ? "Door Leaf Right (Ajar)" : "Door Leaf Left (Ajar)";
                var panel = shed.transform.Find(name);
                if (!panel) continue;
                string pivotName = south ? "Boat Shed Door Right" : "Boat Shed Door Left";
                if (shed.transform.Find(pivotName)) continue;
                var pivot = new GameObject(pivotName, typeof(Door));
                pivot.transform.SetParent(shed.transform, true);
                pivot.transform.SetPositionAndRotation(new Vector3(6.22f, .61f, south ? -15.35f : -12.65f),
                    Quaternion.Euler(0f, south ? -90f : 90f, 0f));
                panel.SetParent(pivot.transform, false);
                panel.localPosition = new Vector3(.675f, 1.075f, 0f);
                panel.localRotation = Quaternion.identity;
                panel.localScale = new Vector3(1.33f, 2.15f, .08f);
                SetId(pivot.GetComponent<Door>(), south ? "boat-shed-door-right" : "boat-shed-door-left");
            }
        }

        private static void PairBoatShedDoors()
        {
            var left = GameObject.Find("Boat Shed Door Left")?.GetComponent<Door>();
            var right = GameObject.Find("Boat Shed Door Right")?.GetComponent<Door>();
            if (!left || !right) return;
            foreach (var pair in new[] { (left, right), (right, left) })
            {
                var serialized = new SerializedObject(pair.Item1);
                serialized.FindProperty("pairedDoor").objectReferenceValue = pair.Item2;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetId(Door door, string id)
        {
            var serialized = new SerializedObject(door);
            serialized.FindProperty("doorId").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Resize(string name, Vector3 position, Vector3 size)
        {
            var value = GameObject.Find(name);
            if (!value) return;
            value.transform.position = position;
            value.transform.localScale = size;
        }
    }
}
