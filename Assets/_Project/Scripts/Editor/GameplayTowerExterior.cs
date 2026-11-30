using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class GameplayTowerExterior
    {
        private const float BaseRadius = 6.50f;
        private const float DeckRadius = 5.18f;
        private const float GalleryRadius = 5.9f;
        private const float ChamberHeight = 4.35f;
        private const string HeadName = "Gameplay Lantern Head";
        private const string MeshFolder = "Assets/_Project/Art/ArchitectureRepair";

        internal static void ApplyCurrent()
        {
            const float deck = LighthouseLayoutSettings.LanternDeckHeight;
            var legacyHead = GameObject.Find("Lighthouse Tower Head");
            if (legacyHead) legacyHead.SetActive(false);
            var exterior = GameObject.Find("/Reference Visuals/Lighthouse/Exterior").transform;
            var shaft = exterior.GetComponentInChildren<MeshRenderer>();
            var shaftFilter = shaft.GetComponent<MeshFilter>();
            shaftFilter.sharedMesh = ArchitectureMeshBuilder.Persist(BuildShaft(deck), $"{MeshFolder}/Gameplay Tower Shaft.asset");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR/PBR_LighthouseStone.mat");
            shaft.sharedMaterial = stone;

            var dressing = GameObject.Find("35m Weathered Tower Dressing").transform;
            foreach (Transform child in dressing)
                if (child.name.StartsWith("Tower Rivet Ring ") || child.name == "Top Lantern Sweeping Spotlight")
                    child.gameObject.SetActive(false);

            var old = dressing.Find(HeadName);
            if (old) Object.DestroyImmediate(old.gameObject);
            var head = new GameObject(HeadName).transform;
            head.SetParent(dressing, false);
            var iron = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR/PBR_RustedIron.mat");
            var copper = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/TarnishedCopperKettle.mat");
            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/VacuumTubeGlass.mat");

            void Ring(string name, float inner, float outer, float y, float depth, Material material, bool solid = false)
            {
                var mesh = ArchitectureMeshBuilder.Strip(name, inner, outer, 0f, 360f, y, y, depth, 96);
                GameplayTowerHeight.AddMesh(head, name, mesh, material, solid);
            }

            void Primitive(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material,
                Quaternion rotation)
            {
                var part = GameObject.CreatePrimitive(shape);
                part.name = name;
                part.transform.SetParent(head, false);
                part.transform.SetPositionAndRotation(position, rotation);
                part.transform.localScale = scale;
                part.GetComponent<Renderer>().sharedMaterial = material;
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.isStatic = true;
            }

            foreach (float height in new[] { 7f, 13.5f, 20f, 25.5f })
            {
                float radius = RadiusAt(height, deck);
                Ring($"Gameplay Tower Band {height:F1}m", radius - .04f, radius + .07f, height, .20f, iron);
            }

            foreach (float height in new[] { 9.5f, 16.5f, 23f })
            {
                foreach (int angle in new[] { 190, 340 })
                {
                    Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                    Vector3 face = rotation * Vector3.forward;
                    float radius = RadiusAt(height, deck);
                    Primitive($"Slit Window Surround {angle} at {height:F1}m", PrimitiveType.Cube,
                        face * radius + Vector3.up * height, new Vector3(.63f, 1.53f, .20f), iron, rotation);
                    Primitive($"Dark Slit Window {angle} at {height:F1}m", PrimitiveType.Cube,
                        face * (radius + .105f) + Vector3.up * height, new Vector3(.42f, 1.35f, .03f), glass, rotation);
                }
            }

            const string capitalName = "Gameplay Gallery Corbel";
            var corbel = BuildSurface(capitalName, deck - 1.15f, deck, RadiusAt(deck - 1.15f, deck), GalleryRadius, false);
            GameplayTowerHeight.AddMesh(head, capitalName, corbel, stone);
            Ring("Gameplay Gallery Floor Ring", 4.85f, GalleryRadius, deck, .26f, stone, true);
            Ring("Gameplay Gallery Iron Curb", GalleryRadius - .15f, GalleryRadius + .02f, deck + .10f, .31f, iron);
            Ring("Gameplay Gallery Handrail", GalleryRadius - .15f, GalleryRadius - .07f, deck + 1.10f, .08f, iron);
            Ring("Gameplay Gallery Guard Collider", GalleryRadius - .13f, GalleryRadius - .07f, deck + 1.06f, 1.06f, null, true);
            for (int i = 0; i < 24; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                Primitive($"Gallery Stanchion {i}", PrimitiveType.Cylinder,
                    direction * (GalleryRadius - .11f) + Vector3.up * (deck + .54f),
                    new Vector3(.075f, .54f, .075f), iron, Quaternion.identity);
            }

            var chamber = GameObject.Find("Lantern Deck & Catwalk Master").transform;
            foreach (Transform child in chamber)
            {
                if (child.name.StartsWith("Catwalk Rail Post ")) child.gameObject.SetActive(false);
                bool pane = child.name.StartsWith("Lantern Glass ");
                if (!pane && !child.name.StartsWith("Lantern Mullion ")) continue;
                Vector3 position = child.localPosition;
                position.y = LighthouseLayoutSettings.PreviousLanternDeckHeight + ChamberHeight * .5f;
                child.localPosition = position;
                Vector3 size = child.localScale;
                size.y = pane ? ChamberHeight - .04f : ChamberHeight;
                child.localScale = size;
                child.GetComponent<Renderer>().sharedMaterial = pane ? glass : iron;
            }
            var ceiling = chamber.Find("Lantern Room Ceiling");
            ceiling.localPosition = Vector3.up * (LighthouseLayoutSettings.PreviousLanternDeckHeight + ChamberHeight);
            const float doorHeader = 2.23f;
            Primitive("Lantern Glazed Transom", PrimitiveType.Cube,
                new Vector3(0f, deck + (doorHeader + ChamberHeight) * .5f, -3.35f),
                new Vector3(1.08f, ChamberHeight - doorHeader, .035f), glass, Quaternion.identity);
            GameObject.Find("Catwalk Outer Safety Collider")?.SetActive(false);

            var domeMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/LighthouseHead/Meshes/Lighthouse_CurvedCopperDome.asset");
            var dome = new GameObject("Copper Lantern Dome", typeof(MeshFilter), typeof(MeshRenderer));
            dome.transform.SetParent(head, false);
            dome.transform.localPosition = Vector3.up * (deck + ChamberHeight - .04f);
            dome.transform.localScale = new Vector3(.87f, .65f, .87f);
            dome.GetComponent<MeshFilter>().sharedMesh = domeMesh;
            dome.GetComponent<MeshRenderer>().sharedMaterial = copper;
            float apex = dome.transform.localPosition.y + domeMesh.bounds.max.y * dome.transform.localScale.y;
            Primitive("Lightning Rod Spire", PrimitiveType.Cylinder,
                Vector3.up * (apex + .9f), new Vector3(.085f, 1f, .085f), iron, Quaternion.identity);
        }

        private static float RadiusAt(float height, float deck) => Mathf.Lerp(BaseRadius, DeckRadius, height / deck);

        private static Mesh BuildShaft(float deck) =>
            BuildSurface("Gameplay Tower Shaft", 0f, deck, BaseRadius, DeckRadius, true);

        private static Mesh BuildSurface(string name, float fromY, float toY, float lowerRadius, float upperRadius, bool doors)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            const int segments = 64;
            float[] heights = doors ? new[] { fromY, 2.6f, toY } : new[] { fromY, toY };

            Vector3 Position(float angle, float height) =>
                new(Mathf.Sin(angle) * Radius(height), height, Mathf.Cos(angle) * Radius(height));

            float Radius(float height) => Mathf.Lerp(lowerRadius, upperRadius, (height - fromY) / (toY - fromY));

            Vector3 Normal(float angle) =>
                new Vector3(Mathf.Sin(angle), (lowerRadius - upperRadius) / (toY - fromY), Mathf.Cos(angle)).normalized;

            for (int i = 0; i < segments; i++)
            {
                float start = i * 360f / segments;
                float end = (i + 1) * 360f / segments;
                float center = (start + end) * .5f;
                bool doorway = doors && (Mathf.Abs(Mathf.DeltaAngle(center, 180f)) < 11f ||
                    Mathf.Abs(Mathf.DeltaAngle(center, 240f)) < 11f ||
                    Mathf.Abs(Mathf.DeltaAngle(center, 90f)) < 11f);
                float a = start * Mathf.Deg2Rad, b = end * Mathf.Deg2Rad;

                for (int row = doorway ? 1 : 0; row < heights.Length - 1; row++)
                {
                    float bottom = heights[row], top = heights[row + 1];
                    int first = vertices.Count;
                    vertices.AddRange(new[] { Position(a, bottom), Position(a, top), Position(b, top), Position(b, bottom) });
                    normals.AddRange(new[] { Normal(a), Normal(a), Normal(b), Normal(b) });
                    uvs.AddRange(new[] { new Vector2(a * 2f, bottom * .5f), new(a * 2f, top * .5f),
                        new(b * 2f, top * .5f), new(b * 2f, bottom * .5f) });
                    triangles.AddRange(new[] { first + 2, first + 1, first, first + 3, first + 2, first });
                }
            }

            var shaft = new Mesh { name = name };
            shaft.SetVertices(vertices);
            shaft.SetNormals(normals);
            shaft.SetUVs(0, uvs);
            shaft.SetTriangles(triangles, 0);
            shaft.RecalculateTangents();
            return shaft;
        }
    }
}
