using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    internal static class WorldRoomsBuilder
    {
        private readonly struct Volume
        {
            public readonly string Id, Name;
            public readonly int Floor;
            public readonly Bounds Bounds;
            public Volume(string id, string name, int floor, Vector3 center, Vector3 size)
            {
                Id = id;
                Name = name;
                Floor = floor;
                Bounds = new Bounds(center, size);
            }
        }

        private static readonly Volume[] Rooms =
        {
            new("entry-hall", "Entry Hall", 0, new(-8.1f, 1.50f, -7.75f), new(1.4f, 2.7f, 2.4f)),
            new("keeper-room", "Keeper's Room", 0, new(-12.15f, 1.50f, -5.95f), new(6.1f, 2.7f, 5.85f)),
            new("kitchen-pantry", "Kitchen & Pantry", 0, new(-13.8f, 1.50f, -2.15f), new(2.8f, 2.7f, 1.75f)),
            new("storeroom", "Storeroom", 0, new(-8.05f, 1.50f, -5.7f), new(1.4f, 2.7f, 1.55f)),
            new("generator-room", "Generator Room", 0, new(-2.15f, 1.50f, -2.10f), new(1.60f, 2.7f, 1.40f)),
            new("vestibule", "Tower Vestibule", 0, new(0, 1.50f, -3.5f), new(1.65f, 2.7f, 2.1f)),
            new("arrival-hall", "Tower Arrival Hall", 0, new(.15f, 1.50f, -.55f), new(3.05f, 2.7f, 3f)),
            new("tower-landing", "Tower Study Landing", 1, new(3.75f, 4.55f, 0), new(1.40f, 2.4f, 1.75f)),
            new("upper-landing", "Upper Landing", 2, new(-1.90f, 7.75f, 3.25f), new(1.2f, 2.4f, 1.2f)),
            new("bedroom-library", "Keeper Study & Library", 1, new(0, 4.65f, 0), new(4.6f, 2.6f, 4.6f)),
            new("crane-room", "Keeper’s Quarters", 2, new(0, 7.90f, 0), new(4.6f, 2.7f, 4.6f)),
            new("cellar-stair", "Cellar Stair", -1, new(-8, -1.25f, -1.80f), new(1.35f, 5.8f, 6.2f)),
            new("cellar", "Cellar Corridor", -1, new(-8, -3.05f, 4.05f), new(3.1f, 2.6f, 5.1f)),
            new("hidden-room", "Hidden Room", -1, new(-8, -3.05f, 9.35f), new(3.9f, 2.6f, 5.1f)),
            new("lantern-room", "Lantern Room", 3, new(0, 11.05f, 0), new(4.6f, 2.6f, 4.6f)),
            new("gallery", "Lantern Gallery", 3, new(0, 10.9f, -3.97f), new(3.2f, 2.3f, 1.15f)),
            new("dock", "Dock", 0, new(-3.2f, 1.35f, -31.1f), new(2.7f, 2.3f, 10.4f)),
            new("cliff-path", "Cliff Path", 0, new(.7f, 1.35f, -21f), new(3.1f, 2.3f, 9.5f)),
            new("courtyard", "Courtyard", 0, new(0, 1.35f, -12.2f), new(8.5f, 2.3f, 6f)),
            new("boat-shed", "Boat Shed", 0, new(9.8f, 1.70f, -14f), new(6.7f, 2.2f, 5.6f)),
            new("shoreline", "Shoreline", 0, new(-4.1f, 1.3f, -23.15f), new(2.0f, 2.0f, 1.7f))
        };

        internal static void ApplyCurrent(int act)
        {
            var existing = WorldRepairAudit.Find<RoomTrigger>().ToLookup(room => room.RoomId);
            var parent = GameObject.Find("Room Triggers");
            if (!parent) parent = new GameObject("Room Triggers");
            foreach (var definition in Rooms)
            {
                var room = existing[definition.Id].FirstOrDefault();
                if (!room)
                {
                    var created = new GameObject(definition.Name + " Trigger", typeof(BoxCollider), typeof(RoomTrigger));
                    created.transform.SetParent(parent.transform, false);
                    room = created.GetComponent<RoomTrigger>();
                }
                bool active = act >= 4 || definition.Id != "hidden-room";
                room.gameObject.SetActive(active);
                room.transform.SetPositionAndRotation(definition.Bounds.center, Quaternion.identity);
                room.transform.localScale = Vector3.one;
                var box = room.GetComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = definition.Bounds.size;
                box.isTrigger = true;
                box.enabled = active;
                var serialized = new SerializedObject(room);
                serialized.FindProperty("roomId").stringValue = definition.Id;
                serialized.FindProperty("displayName").stringValue = definition.Name;
                serialized.FindProperty("floorLevel").intValue = definition.Floor;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (act == 2) PlaceActTwoFootprints();
            if (act >= 4) HiddenRoomLayoutRepair.ApplyCurrent(SceneManager.GetActiveScene());

            MoveHidingSpot("cellar-coal-bin", new(-9.1f, -3.55f, 3.15f));
            MoveHidingSpot("boat-shed-crate", new(11.55f, 1.36f, -15.7f));
            MoveHidingSpot("keeper-wardrobe", new(-11.80f, .90f, -8.15f));
            MoveHidingSpot("level2-desk", new(-1.85f, 4.10f, 1.15f));
            MoveHidingSpot("library-wardrobe", new(1.80f, 4.10f, -1.25f));
            MoveHidingSpot("upper-locker", new(-1.65f, 7.30f, -1.35f));
            MoveHidingSpot("pantry-cupboard", new(-11.62f, .9f, -1.90f));
            MoveHidingSpot("drain-alcove", new(-6.75f, -3.60f, 4.5f));
            MoveHidingSpot("Crate", new(12.0f, 1.11f, -13.05f));
            MoveHidingSpot("Wardrobe", new(-11.88f, .9f, -6.55f));
            var wardrobe = GameObject.Find("Wardrobe hiding spot");
            if (wardrobe)
            {
                Vector3 size = wardrobe.transform.localScale;
                size.x = .95f;
                wardrobe.transform.localScale = size;
            }
            MoveHidingSpot("Lamp Base Screen", new(1.8f, 10.25f, 1.45f));
            MoveHidingSpot("Lantern Cabinet", new(-1.8f, 10.25f, -1.35f));
            MoveHidingSpot("Stair Landing Cabinet", new(1.68f, 3.85f, 1.55f));

            foreach (var shelf in WorldRepairAudit.Find<HiddenCellarRoom>())
            {
                if (!shelf.TryGetComponent<NavMeshModifier>(out var modifier))
                    modifier = shelf.gameObject.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
            }

            Physics.SyncTransforms();
            CutFrontWindows();
            FitKeeperEntrance();
            ExpandKeeperRoom();
            if (act == 4)
            {
                var diary = GameObject.Find("Crane's final entry");
                if (!diary || !diary.TryGetComponent<LogbookPickup>(out var pickup) || !pickup.FitCraneFinalEntry())
                    throw new System.InvalidOperationException("Act 4 requires the final entry on Crane's nightstand.");
            }

            SealLantern();
            FixHidingPoses();
        }

        internal static void PlaceActTwoFootprints()
        {
            var trail = Object.FindAnyObjectByType<WetFootprints>();
            if (!trail) return;
            trail.transform.SetPositionAndRotation(new Vector3(-8f, -4.35f, 1.9f), Quaternion.identity);
            var serialized = new SerializedObject(trail);
            serialized.FindProperty("footprintMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/WetFootprintDecal.mat");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MoveHidingSpot(string id, Vector3 center)
        {
            var spot = WorldRepairAudit.Find<HidingSpot>().FirstOrDefault(item => item.Id == id && item.isActiveAndEnabled);
            if (!spot) return;
            var pose = spot.Pose;
            Vector3 offset = pose.position - spot.transform.position;
            spot.transform.position = center;
            if (pose == spot.transform) return;
            if (!pose.IsChildOf(spot.transform)) pose.position = center + offset;
            if (Vector3.Distance(pose.position, center) > 1.1f) pose.position = center - Vector3.up * .45f;
        }

        private static void FixHidingPoses()
        {
            foreach (var spot in WorldRepairAudit.Find<HidingSpot>())
            {
                if (!spot || !spot.isActiveAndEnabled || spot.Pose == spot.transform) continue;
                var pose = spot.Pose;
                Vector3 start = pose.position + Vector3.up * .35f;
                foreach (var hit in Physics.RaycastAll(start, Vector3.down, .65f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(hit => hit.distance))
                {
                    if (hit.transform.IsChildOf(spot.transform) || hit.normal.y < .7f) continue;
                    pose.position = new Vector3(pose.position.x, hit.point.y + .08f, pose.position.z);
                    break;
                }
            }
        }

        internal static void FitKeeperEntrance()
        {
            MoveHidingSpot("Under table", new(-10.12f, .48f, -6.8f));
            ClearDiningAisle();
            MoveRadioDeskToWall();
        }

        private static void ClearDiningAisle()
        {
            var tabletop = GameObject.Find("Scarred Oak Tabletop");
            if (!tabletop) return;
            var placeholderTable = GameObject.Find("Table");
            if (placeholderTable && !placeholderTable.GetComponents<MonoBehaviour>().Any(component => component is IInteractable))
                placeholderTable.SetActive(false);
            ClearDiningEntranceChairs();
            var tableGroup = tabletop.transform.parent;
            var groupPosition = tableGroup.localPosition;
            groupPosition.x = -.62f;
            tableGroup.localPosition = groupPosition;
            var meal = GameObject.Find("Hot Meal");
            if (meal)
            {
                Vector3 position = meal.transform.position;
                position.x = tabletop.transform.position.x;
                meal.transform.position = position;
            }
            if (meal && meal.TryGetComponent<BoxCollider>(out var mealCollider))
            {
                Vector3 size = mealCollider.size;
                float worldWidth = Mathf.Abs(mealCollider.transform.lossyScale.x);
                if (worldWidth > 0f) size.x = Mathf.Min(size.x, tabletop.transform.localScale.x / worldWidth);
                mealCollider.size = size;
            }
            var top = tabletop.transform;
            top.position = new Vector3(top.position.x, top.position.y, -7.16f);
            top.localScale = new Vector3(top.localScale.x, top.localScale.y, 1.46f);
            foreach (Transform leg in top.parent)
            {
                if (!leg.name.StartsWith("Table Leg")) continue;
                Vector3 position = leg.position;
                position.z = leg.name.EndsWith(",1)") ? -6.54f : -7.78f;
                leg.position = position;
            }
            var hidingSpot = WorldRepairAudit.Find<HidingSpot>().FirstOrDefault(spot =>
                spot.Id == "Under table" && spot.isActiveAndEnabled);
            if (hidingSpot)
            {
                if (!hidingSpot.TryGetComponent<BoxCollider>(out var interactionTarget))
                    interactionTarget = hidingSpot.gameObject.AddComponent<BoxCollider>();
                var surface = tabletop.transform;
                Vector3 scale = hidingSpot.transform.lossyScale;
                Vector3 size = new(surface.localScale.x, .28f, 1.45f);
                interactionTarget.center = hidingSpot.transform.InverseTransformPoint(surface.position - Vector3.up * .25f);
                interactionTarget.size = new(size.x / scale.x, size.y / scale.y, size.z / scale.z);
                interactionTarget.isTrigger = true;
                foreach (Transform leg in hidingSpot.transform)
                {
                    if (!leg.name.Equals("Table leg", System.StringComparison.OrdinalIgnoreCase)) continue;
                    if (leg.TryGetComponent<Collider>(out var collider)) collider.enabled = false;
                    if (leg.TryGetComponent<Renderer>(out var renderer)) renderer.enabled = false;
                }
            }

        }

        private static void ClearDiningEntranceChairs()
        {
            var seat = GameObject.Find("Chair 2 Seat");
            if (!seat) return;
            var group = seat.transform.parent;
            var parts = group.Cast<Transform>().Where(part => part.gameObject.activeSelf &&
                (part.name.StartsWith("Chair 1 ", System.StringComparison.Ordinal) ||
                 part.name.StartsWith("Chair 2 ", System.StringComparison.Ordinal))).ToArray();
            var batchedBounds = parts.Where(part => !part.TryGetComponent<Renderer>(out _))
                .Select(part => new Bounds(part.position, part.lossyScale)).ToArray();
            if (batchedBounds.Length > 0 &&
                !ArchitectureMeshBuilder.RemoveBatchedBoxes(group, "Keeper Dining Entrance Clearance", batchedBounds))
                throw new System.InvalidOperationException("Could not clear the chairs beside the entrance.");
            foreach (var part in parts) part.gameObject.SetActive(false);
        }

        private static void MoveRadioDeskToWall()
        {
            var office = GameObject.Find("/Reference Visuals/Lighthouse/AttachedCottage/RadioOffice").transform;
            var turn = Quaternion.Euler(0f, 90f, 0f);
            var originalDesk = new Vector3(-6.8f, 0f, -7f);
            var newDesk = new Vector3(-5.91f, 0f, -7.45f);
            office.SetPositionAndRotation(newDesk - turn * originalDesk, turn);
            var radio = GameObject.Find("Radio");
            if (radio)
            {
                radio.transform.SetPositionAndRotation(office.TransformPoint(new Vector3(-6.4f, 1.13f, -7f)), turn);
                if (radio.TryGetComponent<BoxCollider>(out var box))
                    box.size = new Vector3(.78f, .36f, .39f);
            }

            var lamp = GameObject.Find("Keeper Desk Lamp Light");
            if (lamp) lamp.transform.position = office.TransformPoint(new Vector3(-7.38f, 1.67f, -6.91f));
        }

        internal static void FitLanternControl()
        {
            var lamp = WorldRepairAudit.Find<LanternInteract>().First(item => item.isActiveAndEnabled);
            var crank = WorldRepairAudit.Find<CrankStation>().First(item => item.isActiveAndEnabled);
            if (!lamp.TryGetComponent<BoxCollider>(out var lampBox))
                lampBox = lamp.gameObject.AddComponent<BoxCollider>();
            if (!crank.TryGetComponent<BoxCollider>(out var crankBox))
                crankBox = crank.gameObject.AddComponent<BoxCollider>();
            if (lamp.TryGetComponent<CapsuleCollider>(out var lampPlaceholder))
                lampPlaceholder.enabled = false;
            if (crank.TryGetComponent<Renderer>(out var crankPlaceholder))
                crankPlaceholder.enabled = false;
            if (crank.transform.Find("Crank Handle") is Transform oldHandle && oldHandle &&
                oldHandle.TryGetComponent<Renderer>(out var handlePlaceholder))
                handlePlaceholder.enabled = false;

            lampBox.center = lamp.transform.InverseTransformPoint(lamp.transform.position + new Vector3(0f, .08f, -.17f));
            lampBox.size = new Vector3(.88f, .83f, 1.04f);
            crankBox.center = crank.transform.InverseTransformPoint(crank.transform.position + Vector3.up * .16f);
            crankBox.size = new Vector3(.38f, .53f, .42f);

            var enclosure = GameObject.Find("Lantern Deck & Catwalk Master").transform;
            var handle = enclosure.Find("Lamp ignition handle");
            if (!handle)
            {
                var brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/Maritime Brass.mat");
                var knob = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                knob.name = "Lamp ignition handle";
                knob.transform.SetParent(enclosure, false);
                knob.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                knob.transform.localScale = new Vector3(.16f, .12f, .16f);
                knob.GetComponent<Renderer>().sharedMaterial = brass;
                Object.DestroyImmediate(knob.GetComponent<Collider>());
                handle = knob.transform;
            }
            handle.position = lamp.transform.position + new Vector3(0f, .09f, -.53f);
        }

        private static void ExpandKeeperRoom()
        {
            const float partitionZ = -4.40f;
            OpenPartitionPart("Cottage Partition West",
                new(new(-11.55f, 1.50f, partitionZ), new(1.90f, 3f, .2f)),
                new(new(-11.15f, 1.50f, -5f), new(2.7f, 3f, .2f)));
            OpenPartitionPart("Cottage Partition Lintel",
                new(new(-8.6f, 2.75f, partitionZ), new(2.95f, .5f, .2f)),
                new(new(-8.5f, 2.75f, -5f), new(2.8f, .5f, .2f)));
            OpenPartitionPart("Cottage Partition East", new(new(-6f, 1.50f, partitionZ), new(2.4f, 3f, .2f)),
                new(new(-6f, 1.50f, -5f), new(2.4f, 3f, .2f)));
            var refrigerator = GameObject.Find("Vintage Enameled Refrigerator");
            var cabinet = refrigerator ? refrigerator.transform.Find("Fridge Cabinet") : null;
            if (cabinet) refrigerator.transform.position += new Vector3(-13.44f, 1.05f, -1.55f) - cabinet.position;
        }

        private static void OpenPartitionPart(string name, Bounds moved, Bounds original)
        {
            var part = GameObject.Find(name);
            if (!part) return;
            if (!part.TryGetComponent<Renderer>(out _) &&
                !ArchitectureMeshBuilder.UpdateBatchedBox(part.transform.parent, name, moved, null) &&
                !ArchitectureMeshBuilder.UpdateBatchedBox(part.transform.parent, name, original, null))
                throw new System.InvalidOperationException($"Could not locate the rendered faces of {name}.");
            part.SetActive(false);
        }

        private static void SealLantern()
        {
            var enclosure = GameObject.Find("Lantern Deck & Catwalk Master");
            if (!enclosure) return;
            foreach (var pane in enclosure.GetComponentsInChildren<Renderer>().Where(item => item.name.StartsWith("Lantern Glass ")))
            {
                pane.tag = "Window";
                if (!pane.TryGetComponent<BoxCollider>(out _)) pane.gameObject.AddComponent<BoxCollider>();
            }
            if (enclosure.transform.Find("Lantern Room Ceiling")) return;
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ceiling.name = "Lantern Room Ceiling";
            ceiling.transform.SetParent(enclosure.transform, true);
            ceiling.transform.position = new Vector3(0f, 12.52f, 0f);
            ceiling.transform.localScale = new Vector3(6.70f, .09f, 6.70f);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR/PBR_RustedIron.mat");
            if (material) ceiling.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(ceiling.GetComponent<Collider>());
            ceiling.AddComponent<MeshCollider>().sharedMesh = ceiling.GetComponent<MeshFilter>().sharedMesh;
            ceiling.isStatic = true;
        }

        private static void CutFrontWindows()
        {
            var west = GameObject.Find("Front West");
            var east = GameObject.Find("Front East");
            if (west) CutWindow(west, -10.50f, 1.15f, 1.45f);
            if (east) CutWindow(east, -6.50f, 1.15f, 1.45f);
        }

        private static void CutWindow(GameObject wall, float windowX, float width, float height)
        {
            var collider = wall.GetComponent<BoxCollider>();
            if (!collider || !collider.enabled) return;
            Bounds bounds = collider.bounds;
            float minX = windowX - width * .5f, maxX = windowX + width * .5f;
            float minY = 1.65f - height * .5f, maxY = 1.65f + height * .5f;
            if (minX <= bounds.min.x || maxX >= bounds.max.x) return;
            if (!wall.TryGetComponent<Renderer>(out var renderer)) return;
            var material = renderer.sharedMaterial;
            void Segment(string name, float left, float right, float bottom, float top)
            {
                var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                segment.name = wall.name + " " + name;
                segment.transform.SetParent(wall.transform.parent, true);
                segment.transform.position = new Vector3((left + right) * .5f, (bottom + top) * .5f, bounds.center.z);
                segment.transform.localScale = new Vector3(right - left, top - bottom, bounds.size.z);
                segment.GetComponent<Renderer>().sharedMaterial = material;
                segment.isStatic = true;
            }
            Segment("Window left pier", bounds.min.x, minX, bounds.min.y, bounds.max.y);
            Segment("Window right pier", maxX, bounds.max.x, bounds.min.y, bounds.max.y);
            Segment("Window sill", minX, maxX, bounds.min.y, minY);
            Segment("Window lintel", minX, maxX, maxY, bounds.max.y);
            var glass = WorldRepairAudit.Find<Transform>().FirstOrDefault(r => r.name == "Window Glass" &&
                Mathf.Abs(r.transform.position.x - windowX) < .1f && Mathf.Abs(r.transform.position.z - bounds.center.z) < .5f);
            if (glass) glass.tag = "Window";
            collider.enabled = false;
            renderer.enabled = false;
            foreach (var recess in WorldRepairAudit.Find<Renderer>().Where(r => r.name == "Window Recess" &&
                Mathf.Abs(r.transform.position.x - windowX) < .1f && Mathf.Abs(r.transform.position.z - bounds.center.z) < .5f))
                recess.enabled = false;
        }
    }
}
