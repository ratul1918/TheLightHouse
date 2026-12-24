using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class HarrowRockHeadlands
    {
        internal const string RootName = "Harrow Rock Headlands";
        private const string AssetFolder = "Assets/_Project/Art/Headlands";
        private static readonly Vector2[] Trail = {
            new(-10.4f, -10.65f), new(-14f, -10.5f), new(-16.3f, -7.5f), new(-18f, -1.5f),
            new(-21f, 7f), new(-24f, 16f), new(-23f, 24f), new(-17f, 30f),
            new(-7f, 34f), new(5f, 34f), new(16f, 31f), new(25f, 26f),
            new(32f, 19f), new(34f, 11f), new(31f, 7f), new(24f, 8.5f),
            new(16f, 7.2f), new(11f, -1.2f), new(7f, .25f)
        };

        internal static void ApplyCurrent()
        {
            var settings = AssetDatabase.LoadAssetAtPath<IslandArrivalSettings>("Assets/_Project/Settings/IslandArrivalSettings.asset");
            var island = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            IslandArrivalPass.UpdateHeadlandTerrain(island, settings);
            Physics.SyncTransforms();
            ExtendWorldBounds(island.bounds);
            OpenWestTrailPassage();

            var old = GameObject.Find(RootName);
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            Directory.CreateDirectory(AssetFolder);
            var route = SampleRoute(island);
            DrawFootpath(root, island, route, settings.headlandTrailWidth);
            BuildLandmarks(root, island);
            DressSlopes(root, island, route, settings);
        }

        private static void ExtendWorldBounds(Bounds land)
        {
            var exterior = GameObject.Find("/Lighthouse Layout/Exterior").transform;
            const float margin = 1.5f;
            float south = Mathf.Min(-42f, land.min.z - margin);
            float north = land.max.z + margin;
            float west = land.min.x - margin;
            float east = land.max.x + margin;
            foreach (Transform child in exterior)
            {
                if (child.name != "Invisible Bounds" || !child.TryGetComponent<BoxCollider>(out var wall)) continue;
                Vector3 p = child.position;
                bool parallelToCoast = wall.size.x > wall.size.z;
                child.position = parallelToCoast
                    ? new Vector3((west + east) * .5f, p.y, p.z > 0f ? north : south)
                    : new Vector3(p.x > 0f ? east : west, p.y, (south + north) * .5f);
                wall.size = parallelToCoast
                    ? new Vector3(east - west + 1f, wall.size.y, 1f)
                    : new Vector3(1f, wall.size.y, north - south + 1f);
            }
        }

        private static void OpenWestTrailPassage()
        {
            var wall = GameObject.Find("Courtyard Wall West").GetComponent<BoxCollider>();
            Transform parent = wall.transform.parent;
            const string northSectionName = "Courtyard Wall West North Section";
            if (parent.Find(northSectionName)) return;

            Bounds original = wall.bounds;
            const float openingCenter = -10.64f;
            const float halfWidth = 1.30f;
            var north = Object.Instantiate(wall.gameObject, parent);
            north.name = northSectionName;
            Resize(wall.transform, original.min.z, openingCenter - halfWidth);
            Resize(north.transform, openingCenter + halfWidth, original.max.z);

            void Resize(Transform part, float from, float to)
            {
                Vector3 p = part.position;
                part.position = new Vector3(p.x, p.y, (from + to) * .5f);
                Vector3 scale = part.localScale;
                scale.z *= (to - from) / original.size.z;
                part.localScale = scale;
            }
        }

        internal static Vector3[] SampleRoute(MeshCollider terrain)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < Trail.Length - 1; i++)
            {
                var a = Trail[Mathf.Max(0, i - 1)];
                var b = Trail[i];
                var c = Trail[i + 1];
                var d = Trail[Mathf.Min(i + 2, Trail.Length - 1)];
                int count = Mathf.CeilToInt(Vector2.Distance(b, c) / .65f);
                for (int step = 0; step < count; step++)
                {
                    float t = step / (float)count;
                    Vector2 point = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t)
                        + (-a + 3 * b - 3 * c + d) * (t * t * t));
                    points.Add(Surface(terrain, point));
                }
            }
            points.Add(Surface(terrain, Trail[^1]));
            return points.ToArray();
        }

        private static Vector3 Surface(MeshCollider terrain, Vector2 point)
        {
            if (!TrySurface(terrain, point, out var ground))
                throw new InvalidOperationException($"Headland terrain has no surface at {point}. Bounds: {terrain.bounds}.");
            return ground;
        }

        private static bool TrySurface(MeshCollider terrain, Vector2 point, out Vector3 ground)
        {
            bool supported = terrain.Raycast(new Ray(new Vector3(point.x, 20f, point.y), Vector3.down), out var hit, 30f);
            ground = hit.point;
            return supported;
        }

        internal static void DrawFootpath(Transform root, MeshCollider terrain, Vector3[] route, float width)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            float distance = 0f;
            for (int i = 0; i < route.Length; i++)
            {
                if (i > 0) distance += Vector3.Distance(route[i - 1], route[i]);
                Vector3 forward = route[Mathf.Min(i + 1, route.Length - 1)] - route[Mathf.Max(i - 1, 0)];
                Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
                float halfWidth = width * .5f + .18f * Mathf.Sin(distance * 1.7f);
                for (int j = 0; j <= 4; j++)
                {
                    var p = route[i] + side * Mathf.Lerp(-halfWidth, halfWidth, j / 4f);
                    var ground = Surface(terrain, new Vector2(p.x, p.z));
                    float lift = j == 0 || j == 4 ? -.015f : .047f;
                    vertices.Add(ground + Vector3.up * lift);
                    uvs.Add(new Vector2(j * .4f, distance * .55f));
                    if (i == 0 || j == 0) continue;
                    int next = i * 5 + j;
                    faces.AddRange(new[] { next - 6, next - 1, next - 5, next - 5, next - 1, next });
                }
            }
            var mesh = new Mesh { name = "Harrow Rock Headland Trail" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(faces, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            PlaceMesh(mesh.name, root, ArchitectureMeshBuilder.Persist(mesh, $"{AssetFolder}/Headland Trail.asset"),
                GravelMaterial(), Vector3.zero, Quaternion.identity, Vector3.one);
        }

        private static Material GravelMaterial()
        {
            string path = $"{AssetFolder}/Headland Gravel.mat";
            var gravel = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!gravel)
            {
                gravel = new Material(LoadMaterial("PBR/PBR_CoastalRock")) { name = "Headland Gravel" };
                AssetDatabase.CreateAsset(gravel, path);
            }
            gravel.SetColor("_BaseColor", new Color(.38f, .32f, .24f));
            gravel.SetFloat("_Smoothness", .12f);
            gravel.SetFloat("_SpecularHighlights", 0f);
            gravel.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            gravel.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            gravel.SetColor("_EmissionColor", new Color(.022f, .024f, .027f));
            gravel.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(gravel);
            return gravel;
        }

        private static void BuildLandmarks(Transform root, MeshCollider terrain)
        {
            var timber = LoadMaterial("PBR/PBR_WeatheredPlanks");
            var iron = LoadMaterial("PBR/PBR_RustedIron");
            var lamp = LoadMaterial("Reference/Boat Lantern Glass");

            Transform Anchor(string name, Vector2 location)
            {
                var anchor = new GameObject(name).transform;
                anchor.SetParent(root, false);
                anchor.position = Surface(terrain, location);
                return anchor;
            }

            var coastalRocks = LoadRockMesh();
            var wetRock = LoadRockMaterial();
            var cairn = Anchor("Wreckers' Cairn", new(-18.8f, 33.3f));
            for (int i = 0; i < 6; i++)
            {
                float width = Mathf.Lerp(1.65f, .55f, i / 5f);
                var rock = PlaceMesh("Salt-worn cairn stone", cairn, coastalRocks, wetRock, cairn.position,
                    Quaternion.identity, Vector3.one);
                rock.transform.localScale = new Vector3(width / coastalRocks.bounds.size.x, .24f / coastalRocks.bounds.size.y,
                    width * .77f / coastalRocks.bounds.size.z);
                rock.transform.localRotation = Quaternion.Euler(6f * (i % 2), i * 39f, 5f);
                Vector3 center = rock.transform.localRotation * Vector3.Scale(coastalRocks.bounds.center, rock.transform.localScale);
                rock.transform.localPosition = new Vector3(.10f * Mathf.Sin(i * 3f), .08f + .18f * i, .07f * Mathf.Cos(i)) - center;
            }
            Piece(cairn, "Tallow offering", PrimitiveType.Cylinder, new Vector3(.27f, .97f, -.27f),
                new Vector3(.095f, .1f, .095f), Quaternion.identity, lamp);
            AddLight(cairn, "Cairn candle", new Vector3(.32f, 1.23f, -.34f), new Color(1f, .58f, .31f), 4.6f, 2.4f);
            var wreck = Anchor("Broken wreck timbers", new(-15.3f, 33.2f));
            for (int i = 0; i < 5; i++)
                Piece(wreck, "Splintered hull plank", PrimitiveType.Cube,
                    new Vector3(i * .34f, .13f + .05f * i, i * .17f),
                    new Vector3(.22f, .15f, 1.85f - i * .15f), Quaternion.Euler(i * 3f, -30f + i * 13f, -9f), timber);

            var lookout = Anchor("Abandoned East Signal Lookout", new(36.7f, 12.8f));
            for (int side = -1; side <= 1; side += 2)
                Piece(lookout, "Signal frame post", PrimitiveType.Cube,
                    new Vector3(0f, 1.35f, side * .86f), new Vector3(.17f, 2.9f, .17f),
                    Quaternion.Euler(side * 2f, 0f, 3f), timber, true);
            Piece(lookout, "Weathered signal crossbeam", PrimitiveType.Cube,
                new Vector3(.06f, 2.67f, 0f), new Vector3(.20f, .20f, 2.14f), Quaternion.identity, timber);
            Piece(lookout, "Signal lantern iron cage", PrimitiveType.Cube,
                new Vector3(.06f, 2.32f, 0f), new Vector3(.22f, .32f, .22f), Quaternion.identity, iron);
            Piece(lookout, "Amber signal lantern", PrimitiveType.Cube,
                new Vector3(-.065f, 2.32f, 0f), new Vector3(.065f, .19f, .16f), Quaternion.identity, lamp);
            AddLight(lookout, "Signal lantern glow", new Vector3(-.24f, 2.30f, 0f), new Color(1f, .67f, .38f), 7f, 4.8f);
            for (int i = -1; i <= 1; i++)
            {
                var rail = Anchor("Broken clifftop fence post", new Vector2(37.45f - .25f * Mathf.Abs(i), 12.8f + 1.48f * i));
                Piece(rail, "Sea-worn fence post", PrimitiveType.Cube, Vector3.up * .38f,
                    new Vector3(.13f, .91f, .13f), Quaternion.Euler(6f * i, 0f, -4f), timber);
                if (i != 0)
                    Piece(rail, "Split clifftop rail", PrimitiveType.Cube, new Vector3(-.06f, .49f, -.52f * i),
                        new Vector3(.10f, .11f, 1.19f), Quaternion.Euler(8f * i, -7f, 1f), timber);
            }

            foreach (Vector2 point in new Vector2[] { new(-21f, 4f), new(-18f, 31f), new(9f, 28f), new(33f, 13f) })
            {
                var position = Surface(terrain, point) + Vector3.up * 4.4f;
                AddLight(root, "Cool headland sky spill", position, new Color(.44f, .57f, .80f), 17f, 16f);
            }

            foreach (Vector2 position in new Vector2[] { new(-14.7f,-9.15f), new(-21.2f,25.1f), new(30.4f,20.5f), new(9f,-2.5f) })
            {
                var post = Anchor("Old coastal trail marker", position);
                Piece(post, "Trail marker stake", PrimitiveType.Cube, Vector3.up * .52f, new Vector3(.14f, 1.15f, .14f),
                    Quaternion.Euler(3f, 0f, -5f), timber);
                Piece(post, "Split waymarker board", PrimitiveType.Cube, new Vector3(.04f, .86f, 0f), new Vector3(.55f, .16f, .11f),
                    Quaternion.Euler(2f, 17f, 5f), timber);
            }
        }

        private static void DressSlopes(Transform root, MeshCollider terrain, Vector3[] route, IslandArrivalSettings settings)
        {
            var bark = LoadMaterial("Reference/Pine Bark");
            var foliage = LoadMaterial("Reference/Pine Needles");
            var grass = LoadMaterial("Reference/CoastalMarramGrass");
            var rock = LoadRockMaterial();
            var rockMesh = LoadRockMesh();

            var trees = new CoastalPineMesh[3];
            for (int i = 0; i < trees.Length; i++) trees[i] = CoastalPineMesh.Create(AssetFolder, i, settings);
            var rng = new System.Random(271);
            float Roll(float low, float high) => Mathf.Lerp(low, high, (float)rng.NextDouble());
            float DistanceToTrail(Vector3 p) => route.Min(point => Vector2.Distance(new Vector2(point.x, point.z), new Vector2(p.x, p.z)));

            var stands = new[] { new Vector2(-26f, 9f), new Vector2(-12f, 28f), new Vector2(9f, 27f),
                new Vector2(25f, 15f), new Vector2(27f, 3f), new Vector2(17f, 4f) };
            var planted = new List<Vector3>();
            foreach (var stand in stands)
            {
                int count = 0;
                for (int i = 0; i < 30 && count < 6; i++)
                {
                    var spot = stand + new Vector2(Roll(-6f, 6f), Roll(-5f, 5f));
                    if (!TrySurface(terrain, spot, out var p)) continue;
                    if (p.y < settings.seaLevel + .55f || DistanceToTrail(p) < 2.5f ||
                        planted.Any(previous => Vector3.Distance(previous, p) < 2.9f)) continue;
                    var pine = trees[(planted.Count + count) % trees.Length];
                    float size = Roll(.66f, 1.22f);
                    var tree = PlaceMesh("Wind-bent coastal pine", root, pine.Wood, bark, p - Vector3.up * .05f,
                        Quaternion.Euler(0f, Roll(-37f, 29f), 0f), Vector3.one * size);
                    var crown = PlaceMesh("Pine needle crown", tree.transform, pine.Needles, foliage, Vector3.zero,
                        Quaternion.identity, Vector3.one);
                    crown.transform.localPosition = Vector3.zero;
                    crown.transform.localRotation = Quaternion.identity;
                    var trunk = tree.AddComponent<CapsuleCollider>();
                    trunk.radius = .19f;
                    trunk.height = 2.8f;
                    trunk.center = new Vector3(.06f, 1.35f, 0f);
                    tree.tag = "Wood";
                    planted.Add(p);
                    count++;
                }
            }

            var tufts = new List<CombineInstance>();
            var tuft = CoastalPineMesh.CreateGrass();
            for (int i = 0; i < route.Length; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = route[i] + Vector3.right * side * Roll(1.8f, 3.8f) + Vector3.forward * Roll(-2.2f, 2.2f);
                    if (DistanceToTrail(p) < 1.4f) continue;
                    if (!TrySurface(terrain, new Vector2(p.x, p.z), out p)) continue;
                    tufts.Add(new CombineInstance { mesh = tuft, transform = Matrix4x4.TRS(p,
                        Quaternion.Euler(0f, Roll(0f, 360f), 0f), Vector3.one * Roll(.55f, 1.25f)) });
                    if (i % 9 == 0 && DistanceToTrail(p) > 2.2f)
                        PlaceMesh("Eroded headland outcrop", root, rockMesh, rock, p - Vector3.up * Roll(.08f, .38f),
                            Quaternion.Euler(Roll(-16f, 16f), Roll(0f, 360f), Roll(-15f, 15f)), Vector3.one * Roll(.13f, .35f));
                }
            }
            var meadow = new Mesh { name = "Headland Marram" };
            meadow.CombineMeshes(tufts.ToArray());
            Object.DestroyImmediate(tuft);
            PlaceMesh(meadow.name, root, ArchitectureMeshBuilder.Persist(meadow, $"{AssetFolder}/Headland Marram.asset"), grass,
                Vector3.zero, Quaternion.identity, Vector3.one);
        }

        private static Material LoadRockMaterial() => AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Project/Art/Models/CoastalRock_01/M_CoastalRock_01.mat");

        private static Mesh LoadRockMesh() =>
            AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Models/CoastalRock_01/CoastalRock_01.fbx")
                .OfType<Mesh>().First(mesh => mesh.name == "coast_rocks_01_LOD2");

        private static void AddLight(Transform parent, string name, Vector3 localPosition, Color color, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = localPosition;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
        }

        private static Material LoadMaterial(string suffix) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{suffix}.mat");

        private static GameObject PlaceMesh(string name, Transform parent, Mesh mesh, Material material,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(parent, false);
            piece.transform.SetPositionAndRotation(position, rotation);
            piece.transform.localScale = scale;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            piece.isStatic = true;
            return piece;
        }

        private static void Piece(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 size,
            Quaternion rotation, Material material, bool solid = false)
        {
            var piece = GameObject.CreatePrimitive(shape);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localRotation = rotation;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.isStatic = true;
        }
    }
}
