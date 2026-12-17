using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class FinalEnvironmentPass
    {
        const string Art = "Assets/_Project/Art/FinalEnvironment";
        const string RootName = "Final Environment Geometry";

        [MenuItem("TheLightHouse/Environment/Apply Final Environment to All Acts")]
        public static void ApplyAll()
        {
            var rawTimber = ModelMesh("BeveledTimber");
            var timber = BakeMesh("Beveled Timber Unit", "Beveled Timber Unit",
                new List<CombineInstance> { Shelf(rawTimber, Vector3.zero, Vector3.one, 0f) });
            var sharedBatches = new Dictionary<string, (CombineInstance[] parts, Mesh mesh)>();
            WorldRepairAudit.ForEachAct(_ =>
            {
                var scene = SceneManager.GetActiveScene();
                Apply(scene, timber, sharedBatches);
                ShorelineBake.Apply(scene.name == "Act1");
                IslandSurfaceBindings.Apply(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            });
            AssetDatabase.SaveAssets();
        }

        static void Apply(Scene scene, Mesh timber, Dictionary<string, (CombineInstance[] parts, Mesh mesh)> sharedBatches)
        {
            if (GameObject.Find(RootName) is GameObject previous && previous) Object.DestroyImmediate(previous);
            var root = new GameObject(RootName).transform;
            var renderers = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MeshRenderer>(true))
                .Where(r => r.gameObject.activeInHierarchy).ToArray();
            var rock = Material("PBR/PBR_CoastalRock");
            var iron = Material("PBR/PBR_RustedIron");
            var stone = Material("PBR/PBR_LighthouseStone");
            var brass = Material("Reference/Maritime Brass");
            var wet = new List<Renderer>();

            DressShore(scene.name, root, rock, sharedBatches);
            DressDock(root, renderers, timber, iron, wet);
            if (scene.name == "Act2") FitReserveLamp(root, iron, timber);
            FinishStonework(scene.name, root, renderers, timber, stone, iron, wet, sharedBatches);
            FinishWindows(root, renderers);
            if (scene.name == "Act3") FitDiesel(root, iron, brass, timber);
            if (scene.name == "Act5") FinishFlood(root);
            TunePracticalShadows(scene);

            foreach (var renderer in renderers)
            {
                if (!renderer.enabled) continue;
                if (renderer.name.StartsWith("Gallery Outer Rail", StringComparison.Ordinal) ||
                    renderer.name.StartsWith("Exterior Guard Rail", StringComparison.Ordinal) ||
                    renderer.name.StartsWith("Boardwalk Plank ", StringComparison.Ordinal) ||
                    renderer.name.StartsWith("Shore Boulder", StringComparison.Ordinal) ||
                    renderer.name is "Boat Shed Approach Ramp" or "Dock Shore Transition" or "Courtyard Boardwalk Ramp")
                    wet.Add(renderer);
            }

            var controller = Object.FindAnyObjectByType<WetLookController>();
            if (controller)
            {
                var binding = new SerializedObject(controller);
                var surfaces = binding.FindProperty("exposedSurfaces");
                var exposed = wet.Distinct().ToArray();
                surfaces.arraySize = exposed.Length;
                for (int i = 0; i < exposed.Length; i++)
                    surfaces.GetArrayElementAtIndex(i).objectReferenceValue = exposed[i];
                binding.ApplyModifiedPropertiesWithoutUndo();
            }

            var geometry = root.GetComponentsInChildren<MeshFilter>();
            long triangles = geometry.Sum(filter => Enumerable.Range(0, filter.sharedMesh.subMeshCount)
                .Sum(index => (long)filter.sharedMesh.GetIndexCount(index) / 3));
            Debug.Log($"Final environment {scene.name}: {geometry.Length} new renderers, {triangles} triangles including LODs, " +
                      $"{wet.Distinct().Count()} exposed surface bindings");
        }

        static void DressShore(string act, Transform root, Material rock,
            Dictionary<string, (CombineInstance[] parts, Mesh mesh)> sharedBatches)
        {
            var terrain = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            var settings = AssetDatabase.LoadAssetAtPath<IslandArrivalSettings>("Assets/_Project/Settings/IslandArrivalSettings.asset");
            var profiles = new[] { ModelMesh("StratifiedShelfA"), ModelMesh("StratifiedShelfB"), ModelMesh("StratifiedShelfC") };
            var random = new System.Random(187);
            Physics.SyncTransforms();

            var approach = new List<CombineInstance>();
            for (int i = 0; i < 23; i++)
            {
                float z = -27.5f + i * .53f;
                float x = Mathf.Lerp(-11.7f, -7.9f, i / 22f) + Range(random, -1.1f, .82f);
                if (!terrain.Raycast(new Ray(new Vector3(x, 6, z), Vector3.down), out var hit, 10f) ||
                    hit.point.y > settings.seaLevel + .38f) continue;

                var center = hit.point - Vector3.up * Range(random, .06f, .22f);
                float width = Range(random, .6f, 2.15f);
                approach.Add(Shelf(profiles[i % profiles.Length], center,
                    new(width, Range(random, .28f, .69f), width * .56f), Range(random, -36, 54)));
            }
            if (approach.Count > 0) SharedBatch(sharedBatches, act, "Cove Scree", "Eroded approach scree", root, approach, rock);

            const int sectors = 8;
            const int stations = 11;
            for (int sector = 0; sector < sectors; sector++)
            {
                var nearby = new List<CombineInstance>();
                var distant = new List<CombineInstance>();
                for (int i = 0; i < stations; i++)
                {
                    float angle = (sector * stations + i + Range(random, -.26f, .26f)) * Mathf.PI * 2f / (sectors * stations);
                    var direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    var center = new Vector3(0, 0, -6);
                    if (!FindTideEdge(terrain, center, direction, settings.seaLevel, out var tide)) continue;

                    float width = Range(random, 2.4f, 5.2f);
                    float height = Range(random, .55f, 1.6f);
                    Vector3 position = tide + direction * .53f + Vector3.down * .33f;
                    nearby.Add(Shelf(profiles[random.Next(profiles.Length)], position, new(width, height, width * .63f),
                        Mathf.Atan2(direction.z, -direction.x) * Mathf.Rad2Deg + Range(random, -28f, 28f)));
                    if ((i & 1) == 0)
                    {
                        distant.Add(Shelf(profiles[2], position, new(width * 1.4f, height, width * .73f), angle * Mathf.Rad2Deg));
                        nearby.Add(Shelf(profiles[1], position + direction * 1.3f,
                            new(width * .82f, height * .62f, width * .86f), angle * Mathf.Rad2Deg + 14f));
                    }
                }
                if (nearby.Count == 0 || distant.Count == 0) continue;
                var group = new GameObject($"Tidal rock sector {sector}").transform;
                group.SetParent(root, false);
                var near = SharedBatch(sharedBatches, act, $"Tide{sector}", "Fractured tidal shelves", group, nearby, rock);
                var far = SharedBatch(sharedBatches, act, $"Tide{sector}Far", "Distant tidal silhouettes", group, distant, rock);
                var lod = group.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.14f, new Renderer[] { near }), new LOD(.014f, new Renderer[] { far }) });
                lod.RecalculateBounds();
            }
        }

        static bool FindTideEdge(MeshCollider terrain, Vector3 center, Vector3 direction, float sea, out Vector3 tide)
        {
            for (float radius = 58f; radius >= 18f; radius -= .5f)
            {
                Vector3 origin = center + direction * radius + Vector3.up * 15f;
                if (!terrain.Raycast(new Ray(origin, Vector3.down), out var hit, 24f) || hit.point.y < sea + .11f) continue;
                tide = hit.point;
                if (tide.z < -20f && tide.x > -12.5f && tide.x < 5.8f) break;
                if (tide.y < sea + 1.45f) return true;
                break;
            }
            tide = default;
            return false;
        }

        static CombineInstance Shelf(Mesh mesh, Vector3 position, Vector3 size, float angle) => new()
        {
            mesh = mesh,
            transform = Matrix4x4.TRS(position, Quaternion.Euler(0, angle, 0),
                new Vector3(size.x / mesh.bounds.size.x, size.y / mesh.bounds.size.y, size.z / mesh.bounds.size.z))
        };

        static void DressDock(Transform root, MeshRenderer[] renderers, Mesh timber, Material iron, List<Renderer> wet)
        {
            var hardware = new List<CombineInstance>();
            var random = new System.Random(617);
            foreach (var part in renderers)
            {
                if (!part.enabled || part.name is not ("Dock Plank" or "Dock Mooring Pile" or "Dock Bearer")) continue;
                part.GetComponent<MeshFilter>().sharedMesh = timber;
                if (part.name != "Dock Plank") continue;

                Bounds board = part.bounds;
                for (int side = -1; side <= 1; side += 2)
                {
                    var head = new Vector3(board.center.x + side * board.extents.x * .73f, board.max.y + .004f,
                        board.center.z + Range(random, -.029f, .029f));
                    hardware.Add(Shelf(timber, head, new(.023f, .012f, .023f), Range(random, 0, 90)));
                }
            }
            if (hardware.Count > 0)
                wet.Add(Combined("Dock Fasteners", "Recessed dock fasteners", root, hardware, iron));
        }

        static void FinishStonework(string act, Transform root, MeshRenderer[] renderers, Mesh timber,
            Material stone, Material iron, List<Renderer> wet,
            Dictionary<string, (CombineInstance[] parts, Mesh mesh)> sharedBatches)
        {
            var courses = new List<CombineInstance>();
            foreach (var renderer in renderers)
            {
                if (renderer.name is "Courtyard Wall West" or "Courtyard Wall West North Section" or "Courtyard Wall East" &&
                    renderer.TryGetComponent<BoxCollider>(out var wall) && wall.enabled)
                {
                    renderer.enabled = false;
                    Bounds bounds = wall.bounds;
                    bool alongZ = bounds.size.z > bounds.size.x;
                    Vector3 run = alongZ ? Vector3.forward : Vector3.right;
                    float length = alongZ ? bounds.size.z : bounds.size.x;
                    float thickness = alongZ ? bounds.size.x : bounds.size.z;
                    Quaternion heading = Quaternion.LookRotation(run);
                    float courseHeight = bounds.size.y / 6;
                    for (int row = 0; row < 6; row++)
                    {
                        float cursor = 0;
                        while (cursor < length - .001f)
                        {
                            float blockLength = Mathf.Min(length - cursor, cursor == 0 && (row & 1) == 1 ? .4f : .84f);
                            Vector3 center = bounds.center + run * (cursor + blockLength * .5f - length * .5f);
                            center.y = bounds.min.y + (row + .5f) * courseHeight;
                            courses.Add(new CombineInstance
                            {
                                mesh = timber,
                                transform = Matrix4x4.TRS(center, heading,
                                    new Vector3(thickness + (row == 5 ? .06f : .012f), courseHeight - .012f, blockLength - .008f))
                            });
                            cursor += blockLength;
                        }
                    }
                }
                else if (renderer.enabled && renderer.name.StartsWith("Stair Riser", StringComparison.Ordinal))
                {
                    renderer.sharedMaterial = iron;
                }
                else if (renderer.enabled && renderer.name.StartsWith("Stair ", StringComparison.Ordinal) &&
                         renderer.name.Contains(" Handrail ", StringComparison.Ordinal))
                {
                    renderer.GetComponent<MeshFilter>().sharedMesh = timber;
                }
                else if (renderer.name.StartsWith("Gallery Rail", StringComparison.Ordinal) ||
                         renderer.name.StartsWith("Lantern Mullion ", StringComparison.Ordinal))
                {
                    wet.Add(renderer);
                }
            }
            DressExposedFoundation(timber, courses);
            if (courses.Count > 0)
                wet.Add(SharedBatch(sharedBatches, act, "Courtyard Masonry", "Jointed courtyard masonry", root, courses, stone));

            var entrance = GameObject.Find("Grand Entrance Threshold Sill");
            var trim = entrance ? entrance.GetComponent<MeshRenderer>() : null;
            if (trim) wet.Add(trim);
        }

        static void DressExposedFoundation(Mesh stoneProfile, List<CombineInstance> courses)
        {
            var courtyard = GameObject.Find("Courtyard");
            var terrain = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            if (!courtyard || !courtyard.TryGetComponent<BoxCollider>(out var platform) || !platform.enabled) return;
            Bounds bounds = platform.bounds;
            const float blockWidth = .88f;

            void Footing(Vector3 edge, Vector3 outward, Vector3 tangent, float length)
            {
                for (float run = 0; run < length - .01f; run += blockWidth)
                {
                    float width = Mathf.Min(blockWidth, length - run);
                    Vector3 sample = edge + tangent * (run + width * .5f) + outward * .065f;
                    if (!terrain.Raycast(new Ray(sample + Vector3.up * 2, Vector3.down), out var ground, 5f)) continue;
                    float height = bounds.min.y - ground.point.y;
                    if (height < .06f) continue;
                    Vector3 center = sample - outward * .16f;
                    center.y = bounds.min.y - height * .54f + .015f;
                    courses.Add(new CombineInstance
                    {
                        mesh = stoneProfile,
                        transform = Matrix4x4.TRS(center, Quaternion.LookRotation(tangent),
                            new Vector3(.46f, height * 1.12f, width + .012f))
                    });
                }
            }

            var corner = new Vector3(bounds.min.x, bounds.min.y, bounds.min.z);
            Footing(corner, Vector3.left, Vector3.forward, bounds.size.z);
            Footing(corner, Vector3.back, Vector3.right, bounds.size.x);
        }

        static void FitReserveLamp(Transform root, Material iron, Mesh bevel)
        {
            var storage = GameObject.Find("Reserve storage padlock");
            if (!storage) return;
            Vector3 point = storage.transform.position + Vector3.up * .96f;
            var fixture = Place("Reserve cabinet oil lamp shade", root, bevel, iron);
            fixture.transform.SetPositionAndRotation(point, storage.transform.rotation);
            fixture.transform.localScale = new Vector3(.24f, .055f, .19f);
            var glass = Place("Reserve cabinet oil lamp mantle", root, bevel, Material("Reference/Boat Lantern Glass"));
            glass.transform.SetPositionAndRotation(point - Vector3.up * .065f, storage.transform.rotation);
            glass.transform.localScale = new Vector3(.11f, .14f, .10f);
            var light = new GameObject("Reserve cabinet task light", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = point + storage.transform.forward * .29f - Vector3.up * .07f;
            light.color = new Color(1f, .73f, .46f);
            light.range = 1.85f;
            light.intensity = 1.05f;
            light.shadows = LightShadows.None;
        }

        static void TunePracticalShadows(Scene scene)
        {
            foreach (var light in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Light>()))
            {
                if (light.type != LightType.Point ||
                    !light.name.StartsWith("Stair Bulkhead Sconce ", StringComparison.Ordinal)) continue;
                light.shadows = LightShadows.None;
                light.range = 4.3f;
            }
        }

        static void FinishFlood(Transform root)
        {
            var former = GameObject.Find("Flooded Courtyard Water Surface")?.GetComponent<MeshRenderer>();
            if (!former) return;
            var shader = Shader.Find("TheLightHouse/Courtyard Flood");
            if (!shader) throw new InvalidOperationException("Courtyard Flood shader is missing.");
            former.enabled = false;
            foreach (var patch in former.transform.parent.GetComponentsInChildren<MeshRenderer>())
                if (patch.name.StartsWith("Churned Seafoam Patch ", StringComparison.Ordinal)) patch.enabled = false;

            var surface = Place("Shallow courtyard floodwater", root, Resources.GetBuiltinResource<Mesh>("Quad.fbx"),
                EnsureMaterial("Shallow Courtyard Flood", shader));
            surface.transform.SetPositionAndRotation(
                former.transform.position + Vector3.up * former.transform.lossyScale.y * .5f, Quaternion.Euler(90, 0, 0));
            surface.transform.localScale = new Vector3(former.transform.lossyScale.x, former.transform.lossyScale.z, 1f);
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        static void FinishWindows(Transform root, MeshRenderer[] renderers)
        {
            var shader = Shader.Find("TheLightHouse/Storm Window");
            if (!shader) throw new InvalidOperationException("Storm Window shader is missing.");
            var glass = EnsureMaterial("Storm Glass", shader);
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            int count = 0;
            foreach (var pane in renderers)
            {
                bool galleryPane = pane.name.StartsWith("Lantern Glass ", StringComparison.Ordinal) &&
                                   pane.transform.parent.name == "Lantern Deck & Catwalk Master";
                if (!galleryPane && pane.name != "Lantern Glazed Transom") continue;
                pane.enabled = false;
                var face = Place("Single-surface storm pane", root, quad, glass);
                face.transform.SetPositionAndRotation(pane.transform.position, pane.transform.rotation);
                face.transform.localScale = new Vector3(pane.transform.lossyScale.x, pane.transform.lossyScale.y, 1f);
                face.shadowCastingMode = ShadowCastingMode.Off;
                face.receiveShadows = false;
                count++;
            }
            if (count == 0) throw new InvalidOperationException("The active lantern chamber has no window panes.");
        }

        static void FitDiesel(Transform root, Material iron, Material brass, Mesh bevel)
        {
            var generator = Object.FindAnyObjectByType<Generator>();
            if (!generator) throw new InvalidOperationException("Act 3 diesel gameplay root is missing.");
            var placeholder = generator.GetComponent<MeshRenderer>();
            var bounds = generator.GetComponent<Collider>().bounds;
            var origin = new GameObject("Diesel generator assembly").transform;
            origin.SetParent(root, false);
            origin.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            placeholder.enabled = false;

            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/Models/DieselGenerator.fbx");
            var imported = Object.Instantiate(source);
            try
            {
                var steelPaint = EnsureMaterial("Weathered Generator Enamel", iron.shader, iron);
                steelPaint.SetColor("_BaseColor", new Color(.32f, .39f, .30f));
                steelPaint.SetFloat("_Metallic", .24f);
                steelPaint.SetFloat("_Smoothness", .34f);
                var rubber = EnsureMaterial("Starter Rubber", iron.shader);
                rubber.SetColor("_BaseColor", new Color(.095f, .086f, .073f));
                rubber.SetFloat("_Smoothness", .19f);
                var ceramic = EnsureMaterial("Meter Porcelain", iron.shader);
                ceramic.SetColor("_BaseColor", new Color(.75f, .68f, .52f));
                ceramic.SetFloat("_Smoothness", .36f);
                foreach (var material in new[] { steelPaint, rubber, ceramic }) EditorUtility.SetDirty(material);

                var batches = new Dictionary<string, List<CombineInstance>>(StringComparer.Ordinal);
                foreach (var part in imported.GetComponentsInChildren<MeshRenderer>())
                {
                    Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
                    for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    {
                        string name = part.sharedMaterials[submesh].name;
                        if (!batches.TryGetValue(name, out var batch)) batches[name] = batch = new();
                        batch.Add(new CombineInstance { mesh = mesh, subMeshIndex = submesh,
                            transform = imported.transform.worldToLocalMatrix * part.localToWorldMatrix });
                    }
                }
                if (batches.Count != 5) throw new InvalidOperationException("Diesel model requires five authored surfaces.");
                foreach (var (name, batch) in batches)
                {
                    var material = name switch
                    {
                        "Diesel Enamel" => steelPaint,
                        "Diesel Brass" => brass,
                        "Diesel Rubber" => rubber,
                        "Diesel Porcelain" => ceramic,
                        _ => iron
                    };
                    var renderer = Combined("Generator/" + name, name, origin, batch, material);
                    Debug.Log($"Final diesel {name}: {renderer.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3} triangles");
                }
            }
            finally { Object.DestroyImmediate(imported); }

            MeshRenderer Detail(string name, Vector3 center, Vector3 size, Material material)
            {
                var part = Place(name, origin, bevel, material);
                part.transform.localPosition = center;
                part.transform.localScale = size;
                return part;
            }

            Detail("Oil-dark foundation plate", new(0f, .013f, 0f), new(2.06f, .026f, 1.13f), iron);
            var timber = Material("PBR/PBR_WeatheredPlanks");
            for (int side = -1; side <= 1; side += 2)
            {
                Detail("Lean-to upright", new(side * .9f, 1.29f, .39f), new(.14f, 2.58f, .14f), timber);
                Detail("Roof support", new(side * .9f, 2.53f, -.48f), new(.12f, .14f, 2.18f), timber)
                    .transform.localRotation = Quaternion.Euler(-4f, 0, 0);
            }

            var roof = Detail("Folded sheet roof", new(0f, 2.64f, -.78f), new(2.84f, .13f, 3.12f), iron);
            roof.transform.localRotation = Quaternion.Euler(-4f, 0, 0);
            roof.gameObject.AddComponent<BoxCollider>().size = Vector3.one;
            Detail("Rear utility panel", new(.1f, 1.68f, .395f), new(1.72f, .71f, .07f), timber);
            Detail("Exhaust rise", new(-.91f, 1.98f, .13f), new(.12f, 1.15f, .11f), iron);
            Detail("Switched supply junction", new(.61f, 1.75f, .32f), new(.26f, .32f, .12f), iron);
            Detail("Starter feed conduit", new(.62f, 1.36f, .33f), new(.043f, .52f, .042f), brass);

            var light = new GameObject("Oil service lamp spill", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(origin, false);
            light.transform.localPosition = new Vector3(-.38f, 2.01f, -.75f);
            light.color = new Color(1f, .69f, .42f);
            light.intensity = 2.6f;
            light.range = 3.4f;
            light.shadows = LightShadows.None;
            Detail("Oil service lamp iron hanger", new(-.38f, 2.28f, -.67f), new(.034f, .59f, .036f), iron);
            Detail("Oil service lamp cage", new(-.38f, 2.01f, -.67f), new(.17f, .28f, .14f), brass);
            Detail("Oil service lamp mantle", new(-.38f, 2.01f, -.746f), new(.096f, .17f, .030f),
                Material("Reference/Boat Lantern Glass"));
        }

        static Material EnsureMaterial(string name, Shader shader, Material template = null)
        {
            string path = $"{Art}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = template ? new Material(template) : new Material(shader);
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static MeshRenderer SharedBatch(Dictionary<string, (CombineInstance[] parts, Mesh mesh)> sharedBatches,
            string act, string asset, string label, Transform root, List<CombineInstance> parts, Material material)
        {
            if (sharedBatches.TryGetValue(asset, out var batch))
            {
                if (parts.SequenceEqual(batch.parts)) return Place(label, root, batch.mesh, material);
                return Combined($"{act}/{asset}", label, root, parts, material);
            }

            var mesh = BakeMesh($"Shared/{asset}", label, parts);
            sharedBatches.Add(asset, (parts.ToArray(), mesh));
            return Place(label, root, mesh, material);
        }

        static MeshRenderer Combined(string asset, string label, Transform root, List<CombineInstance> parts, Material material) =>
            Place(label, root, BakeMesh(asset, label, parts), material);

        static Mesh BakeMesh(string asset, string label, List<CombineInstance> parts)
        {
            var mesh = new Mesh { name = label };
            if (parts.Sum(part => part.mesh.vertexCount) > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(parts.ToArray());
            string path = $"{Art}/Baked/{asset}.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return ArchitectureMeshBuilder.Persist(mesh, path);
        }

        static MeshRenderer Place(string name, Transform root, Mesh mesh, Material material)
        {
            if (!mesh || !material) throw new InvalidOperationException($"Missing render asset for {name}.");
            var result = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            result.transform.SetParent(root, false);
            result.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = result.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        static Mesh ModelMesh(string name) => AssetDatabase.LoadAllAssetsAtPath($"{Art}/Models/{name}.fbx").OfType<Mesh>().Single();
        static Material Material(string path) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{path}.mat");
        static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
