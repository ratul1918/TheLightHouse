using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    internal static class GameplayTowerHeight
    {
        internal const float UpperStairStart = 345f;
        internal const float UpperStairEnd = UpperStairStart + 900f;
        internal const float Rise = LighthouseLayoutSettings.LanternDeckHeight - LighthouseLayoutSettings.PreviousLanternDeckHeight;
        private const float InnerStairRadius = 3.25f;
        private const float OuterStairRadius = 4.65f;
        private const string GeometryFolder = "Assets/_Project/Art/ArchitectureRepair";
        private const string SpiralName = "Upper Tower Spiral";

        internal static void ApplyCurrent()
        {
            var tower = GameObject.Find("Architecture Collision Overhaul").transform;
            var layoutTower = GameObject.Find("/Lighthouse Layout/Tower").transform;
            var joints = tower.Find("Interior Ceilings and Handrails");
            var envelope = tower.Find("Solid Stair Envelope");
            var lantern = tower.Find("Lantern Deck & Catwalk Master");
            var transforms = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

            foreach (Transform child in layoutTower)
                if (child.name.StartsWith("Lantern Ring wall") || child.name == "Gallery Floor" || child.name == "Lantern Cap")
                    child.gameObject.SetActive(false);

            foreach (Transform child in tower)
                if (child.name.StartsWith("Visual Tread 3-") || child.name.StartsWith("Stair Baluster 3_") ||
                    child.name == "Smooth Stair Ramp 3")
                    child.gameObject.SetActive(false);
            foreach (Transform child in joints)
                if (child.name.StartsWith("Stair 3 Handrail "))
                    child.gameObject.SetActive(false);
            envelope.Find("Stair 2 Outer Guard").gameObject.SetActive(false);

            foreach (var name in new[] { "Repaired Floor 4 Central", "Repaired Landing 4", "Lantern Balcony Catwalk",
                "Catwalk Outer Safety Collider", "Lantern Deck Wellhole Guard", lantern.name })
                RaiseDeckPart(tower.Find(name));

            foreach (Transform child in joints)
            {
                if (child.name.StartsWith("Lantern Deck Wellhole Guard Handrail "))
                    RaiseIfLegacy(child);
                else if (child.name == "Repaired Floor 4 Central Ceiling" || child.name == "Repaired Landing 4 Ceiling" ||
                    child.name == "Lantern Balcony Catwalk Ceiling")
                    RaiseDeckPart(child);
            }
            if (lantern.Find("Lantern Room Ceiling") is Transform ceiling && ceiling)
                RaiseIfLegacy(ceiling);

            foreach (var part in transforms)
            {
                string name = part.name;
                if (part.gameObject.activeInHierarchy && (name == "Lamp" || name == "Crank Station" || name == "Lamp Beam Visual" ||
                    name == "Player" || name == "Lantern Room Trigger" || name == "Lantern Gallery Trigger" ||
                    name == "lantern-cabinet" || name == "Lantern Cabinet" || name == "Lamp Base Screen" ||
                    name == "Landing 3 Light" || name == "Beacon Chamber Radiant Light" || name == "Crane's Desk" ||
                    name == "Floor 3 Occlusion Area" || name.StartsWith("Floor 3 Waypoint ")))
                    RaiseIfLegacy(part);

                if (part.parent && part.parent.name == "Lantern Room & Beacon Deck Master" &&
                    (name == "Copper Lantern Dome" || name == "Copper Dome Cap"))
                    part.gameObject.SetActive(false);
            }

            var old = tower.Find(SpiralName);
            if (old) Object.DestroyImmediate(old.gameObject);
            BuildSpiral(tower);
        }

        private static void RaiseDeckPart(Transform part)
        {
            if (part) part.localPosition = new Vector3(part.localPosition.x, Rise, part.localPosition.z);
        }

        private static void RaiseIfLegacy(Transform part)
        {
            float height = part.position.y;
            if (height >= LighthouseLayoutSettings.PreviousLanternDeckHeight - .2f && height < 15f)
                part.position += Vector3.up * Rise;
        }

        private static void BuildSpiral(Transform tower)
        {
            var group = new GameObject(SpiralName).transform;
            group.SetParent(tower, false);
            float bottom = ArchitectureCollisionOverhaul.Levels[2];
            const float top = LighthouseLayoutSettings.LanternDeckHeight;
            const int segments = 300;
            var iron = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/Oxidised Iron.mat");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR/PBR_LighthouseStone.mat");

            void Strip(string name, float inner, float outer, float start, float end,
                float low, float high, float depth, int samples, Material material, bool solid = true)
            {
                var mesh = ArchitectureMeshBuilder.Strip(name, inner, outer, start, end, low, high, depth, samples);
                AddMesh(group, name, mesh, material, solid);
            }

            Strip("Smooth Stair Ramp 3", InnerStairRadius, OuterStairRadius, UpperStairStart, UpperStairEnd,
                bottom, top, .08f, segments, null);
            void Guard(string side, float radius)
            {
                Strip($"Upper Spiral {side} Guard", radius, radius + .045f, UpperStairStart, UpperStairEnd,
                    bottom + 1.05f, top + 1.05f, 1.05f, segments, null);
                Strip($"Upper Spiral {side} Handrail", radius, radius + .045f, UpperStairStart, UpperStairEnd,
                    bottom + 1.06f, top + 1.06f, .065f, segments, iron, false);
                Strip($"Upper Spiral {side} Midrail", radius, radius + .045f, UpperStairStart, UpperStairEnd,
                    bottom + .55f, top + .55f, .045f, segments, iron, false);
                const int posts = 75;
                for (int i = 0; i <= posts; i++)
                {
                    float t = i / (float)posts;
                    float angle = Mathf.Lerp(UpperStairStart, UpperStairEnd, t);
                    float y = Mathf.Lerp(bottom, top, t);
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.name = $"Upper Spiral {side} Stanchion {i}";
                    post.transform.SetParent(group, false);
                    post.transform.localPosition = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (radius + .02f)
                        + Vector3.up * (y + .52f);
                    post.transform.localScale = new Vector3(.05f, .52f, .05f);
                    post.GetComponent<Renderer>().sharedMaterial = iron;
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                    post.isStatic = true;
                }
            }

            Guard("Inner", 3.18f);
            Guard("Outer", OuterStairRadius);
            const float linerBase = LighthouseLayoutSettings.PreviousLanternDeckHeight;
            Strip("Upper Tower Masonry Liner", 5f, 5.08f, 0f, 360f, top, top, top - linerBase, 96, stone);

            for (float y = 11f; y < top; y += 6f)
            {
                var light = new GameObject("Upper stair bulkhead light").AddComponent<Light>();
                light.transform.SetParent(group, false);
                light.transform.localPosition = new Vector3(0f, y, 0f);
                light.type = LightType.Point;
                light.color = new Color(.94f, .81f, .65f);
                light.range = 7.5f;
                light.intensity = 2.5f;
            }

            const int treadCount = 111;
            var pieces = new List<CombineInstance>(treadCount);
            float riser = (top - bottom) / treadCount;
            for (int step = 0; step < treadCount; step++)
            {
                float begin = step / (float)treadCount;
                float finish = (step + 1) / (float)treadCount;
                float startAngle = Mathf.Lerp(UpperStairStart, UpperStairEnd, begin);
                float endAngle = Mathf.Lerp(UpperStairStart, UpperStairEnd, finish);
                float surface = Mathf.Lerp(bottom, top, finish);
                var tread = ArchitectureMeshBuilder.Strip("Upper stair tread", InnerStairRadius, OuterStairRadius,
                    startAngle, endAngle, surface, surface, riser + .08f, 3);
                pieces.Add(new CombineInstance { mesh = tread, transform = Matrix4x4.identity });
            }
            var treads = new Mesh { name = "Upper Spiral Treads" };
            treads.CombineMeshes(pieces.ToArray());
            foreach (var piece in pieces) Object.DestroyImmediate(piece.mesh);
            AddMesh(group, treads.name, treads, iron, false);
        }

        internal static GameObject AddMesh(Transform parent, string name, Mesh mesh, Material material, bool solid = false)
        {
            mesh = ArchitectureMeshBuilder.Persist(mesh, $"{GeometryFolder}/{name}.asset");
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            if (material)
            {
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            if (solid)
                part.AddComponent<MeshCollider>().sharedMesh = mesh;
            part.isStatic = true;
            return part;
        }
    }
}
