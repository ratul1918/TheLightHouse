using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class KeeperRoomExtension
    {
        private const string RootName = "Keeper's Room West Wing";
        private const float Floor = .15f;
        private const float West = -15.25f;
        private const float East = -12.35f;
        private const float South = -6.23f;
        private const float North = -.92f;

        internal static void ApplyCurrent()
        {
            var cottage = GameObject.Find("/Reference Visuals/Lighthouse/AttachedCottage").transform;
            var kitchen = cottage.Find("Kitchen");
            kitchen.localPosition = Vector3.left * 2.68f;
            var kettle = GameObject.Find("Tarnished Copper Kettle");
            if (kettle) kettle.transform.localPosition = Vector3.left * 2.68f;
            var previous = cottage.Find(RootName);
            if (previous) Object.DestroyImmediate(previous.gameObject);

            var wing = new GameObject(RootName).transform;
            wing.SetParent(cottage, false);
            var stone = LoadMaterial("PBR/PBR_LighthouseStone");
            var timber = LoadMaterial("PBR/PBR_WeatheredPlanks");
            var slate = LoadMaterial("Reference/Slate");
            var iron = LoadMaterial("PBR/PBR_RustedIron");
            var glass = LoadMaterial("Reference/VacuumTubeGlass");
            float centerX = (West + East) * .5f;
            float centerZ = (South + North) * .5f;
            float depth = North - South;

            var oldWall = cottage.Find("Architecture/West Wall");
            var oldCollider = oldWall.GetComponent<BoxCollider>();
            if (oldWall.gameObject.activeSelf && !oldWall.TryGetComponent<Renderer>(out _) &&
                !ArchitectureMeshBuilder.UpdateBatchedBox(oldWall.parent, "Keeper Wing Opening", oldCollider.bounds, null))
                throw new InvalidOperationException("Could not open the keeper room's west wall.");
            oldWall.gameObject.SetActive(false);

            Box(wing, "Keeper wing plank floor", new Vector3(centerX, Floor - .16f, centerZ),
                new Vector3(East - West, .32f, depth), timber, true);
            Floorboards(wing, West, East, South, North, timber);
            Floorboards(wing, -12.5f, -5.2f, -9f, -5.03f, timber);
            Floorboards(wing, -12.5f, -8.84f, -5.03f, -1.04f, timber);
            Floorboards(wing, -7.05f, -5.23f, -5.03f, -1.06f, timber);
            Box(wing, "Original south wall return", new(-12.50f, 1.50f, (-9f + South) * .5f),
                new(.30f, 3f, South + 9f), stone, true);
            foreach (float z in new[] { South, North })
                Box(wing, "Keeper wing stone end wall", new(centerX, 1.50f, z),
                    new(East - West + .15f, 3f, .24f), stone, true);

            const float windowZ = -5.02f;
            const float windowWidth = 1.20f;
            float left = windowZ - windowWidth * .5f;
            float right = windowZ + windowWidth * .5f;
            Box(wing, "West wall window south pier", new(West, 1.50f, (South + left) * .5f),
                new(.24f, 3f, left - South), stone, true);
            Box(wing, "West wall window north pier", new(West, 1.50f, (right + North) * .5f),
                new(.24f, 3f, North - right), stone, true);
            Box(wing, "West wall window sill", new(West, .54f, windowZ), new(.24f, 1.08f, windowWidth), stone, true);
            Box(wing, "West wall window lintel", new(West, 2.60f, windowZ), new(.24f, .80f, windowWidth), stone, true);
            var window = Box(wing, "Headland-facing window", new(West, 1.64f, windowZ),
                new(.05f, 1.12f, windowWidth), glass, true);
            window.tag = "Window";
            Box(wing, "West window mullion", new(West + .05f, 1.64f, windowZ),
                new(.09f, 1.12f, .09f), timber, false);
            Box(wing, "West window crossbar", new(West + .05f, 1.64f, windowZ),
                new(.09f, .075f, windowWidth), timber, false);

            Box(wing, "Keeper wing timber ceiling", new(centerX, 2.97f, centerZ),
                new(East - West + .13f, .14f, depth + .16f), timber, true);
            var roof = Box(wing, "Keeper wing pitched slate roof", new(centerX, 3.53f, centerZ),
                new(3.39f, .19f, depth + .40f), slate, false);
            roof.transform.rotation = Quaternion.Euler(0f, 0f, 16f);
            Box(wing, "Keeper wing roof fascia", new(West - .11f, 3.05f, centerZ),
                new(.16f, .32f, depth + .37f), timber, false);

            Box(wing, "Window bench seat", new(West + .46f, .60f, -5.30f), new(.53f, .15f, 1.45f), timber, true);
            for (int side = -1; side <= 1; side += 2)
                Box(wing, "Window bench trestle", new(West + .46f, .36f, -5.30f + .51f * side),
                    new(.48f, .42f, .14f), timber, false);
            var light = new GameObject("Keeper wing oil light").AddComponent<Light>();
            light.transform.SetParent(wing, false);
            light.transform.position = new Vector3(-13.65f, 2.65f, -4.6f);
            light.type = LightType.Point;
            light.color = new Color(1f, .72f, .45f);
            light.range = 7.5f;
            light.intensity = 3.8f;

            AddGate(wing, timber, iron);
            OpenStairSideAtPassage();
        }

        private static void AddGate(Transform parent, Material timber, Material iron)
        {
            const float x = -5.30f;
            const float z = -3.25f;
            const float width = 1.30f;
            const float height = 2.26f;
            var pivot = new GameObject("Keeper Room Tower Gate", typeof(Door));
            pivot.transform.SetParent(parent, false);
            pivot.transform.SetPositionAndRotation(new Vector3(x, Floor, z + width * .5f),
                Quaternion.Euler(0f, 90f, 0f));
            var door = new SerializedObject(pivot.GetComponent<Door>());
            door.FindProperty("doorId").stringValue = "keeper-tower-gate";

            var leaf = Box(pivot.transform, "Keeper tower gate leaf",
                pivot.transform.TransformPoint(new Vector3(width * .5f, height * .5f + .015f, 0f)),
                new Vector3(width - .04f, height, .075f), timber, true);
            leaf.transform.localRotation = Quaternion.identity;
            door.FindProperty("leaf").objectReferenceValue = leaf.GetComponent<BoxCollider>();
            door.ApplyModifiedPropertiesWithoutUndo();

            foreach (float y in new[] { .45f, 1.82f })
            {
                var strap = Box(pivot.transform, "Iron hinge strap",
                    pivot.transform.TransformPoint(new Vector3(.42f, y, -.055f)),
                    new Vector3(.82f, .09f, .045f), iron, false);
                strap.transform.localRotation = Quaternion.identity;
            }
            var latch = Box(pivot.transform, "Gate latch",
                pivot.transform.TransformPoint(new Vector3(width - .16f, 1.08f, -.075f)),
                new Vector3(.16f, .08f, .10f), iron, false);
            latch.transform.localRotation = Quaternion.identity;
            foreach (int side in new[] { -1, 1 })
                Box(parent, "Keeper passage jamb", new Vector3(x, Floor + 1.14f, z + side * .82f),
                    new Vector3(.23f, 2.28f, .12f), timber, true);
            Box(parent, "Keeper passage lintel", new Vector3(x, 2.54f, z),
                new Vector3(.26f, .19f, 1.76f), timber, true);
        }

        private static void OpenStairSideAtPassage()
        {
            var guard = GameObject.Find("/Architecture Collision Overhaul/Solid Stair Envelope/Stair 0 Outer Guard");
            var filter = guard.GetComponent<MeshFilter>();
            const string name = "Keeper Gate Stair Guard";
            if (filter.sharedMesh.name == name) return;

            var layout = AssetDatabase.LoadAssetAtPath<ArchitectureRepairSettings>(
                "Assets/_Project/Settings/ArchitectureRepairSettings.asset");
            const float firstAngle = 225f;
            const float gateSideEnd = 249f;
            const float lastAngle = 435f;
            float railHeight = layout.stairGuardHeight;
            float lower = ArchitectureCollisionOverhaul.Levels[0];
            float upper = ArchitectureCollisionOverhaul.Levels[1];
            float firstGuardHeight = Mathf.Lerp(lower, upper, Mathf.InverseLerp(firstAngle, lastAngle, gateSideEnd)) + railHeight;
            var mesh = ArchitectureMeshBuilder.Strip(name, layout.stairOuterRadius,
                layout.stairOuterRadius + layout.handrailThickness, gateSideEnd, lastAngle, firstGuardHeight,
                upper + railHeight, railHeight, Mathf.CeilToInt((lastAngle - gateSideEnd) / layout.stairMeshAngle));
            var collider = guard.GetComponent<MeshCollider>();
            collider.sharedMesh = null;
            filter.sharedMesh = ArchitectureMeshBuilder.Persist(mesh, $"Assets/_Project/Art/ArchitectureRepair/{name}.asset");
            collider.sharedMesh = filter.sharedMesh;
        }

        private static void Floorboards(Transform parent, float west, float east, float south, float north, Material timber)
        {
            Box(parent, "Keeper room floorboard finish",
                new Vector3((west + east) * .5f, Floor + .014f, (south + north) * .5f),
                new Vector3(east - west, .018f, north - south), timber, false);
        }

        private static Material LoadMaterial(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{name}.mat");

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, bool solid)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.position = position;
            piece.transform.localScale = size;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.isStatic = true;
            return piece;
        }
    }
}
