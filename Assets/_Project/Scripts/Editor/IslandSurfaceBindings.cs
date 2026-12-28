using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    public sealed class IslandSurfaceBindings : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (scene.path is "Assets/_Project/Scenes/Act1.unity" or "Assets/_Project/Scenes/Act2.unity"
                or "Assets/_Project/Scenes/Act3.unity" or "Assets/_Project/Scenes/Act4.unity"
                or "Assets/_Project/Scenes/Act5.unity") Apply(scene, batchIron: true);
        }

        internal static void Apply(Scene scene, bool batchIron = false)
        {
            var library = new Dictionary<string, Material>();
            var renderers = new List<MeshRenderer>();
            // Authoring also calls Apply and saves the scene. Only batch the transient processing copy.
            var steps = batchIron ? AssetDatabase.LoadAssetAtPath<Material>(
                $"{IslandSurfaceLibrary.Root}/Materials/Metal/Steps.mat") : null;
            var fixedSurfaces = new List<MeshRenderer>();
            int changed = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, renderers);
                foreach (var renderer in renderers)
                {
                    if (renderer.name == "Pine needle crown")
                    {
                        var obj = renderer.gameObject;
                        var flags = GameObjectUtility.GetStaticEditorFlags(obj);
                        GameObjectUtility.SetStaticEditorFlags(obj, flags & ~(StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic));
                    }
                    var source = renderer.sharedMaterial;
                    if (!source) continue;
                    if (batchIron && (TowerIronBatches.FixedMasonry(renderer) || TowerIronBatches.IsDeck(renderer))) fixedSurfaces.Add(renderer);
                    if (source == steps)
                    {
                        fixedSurfaces.Add(renderer);
                        continue;
                    }
                    string role = Role(source.name, renderer.name, renderer.transform.parent);
                    if (role == null) continue;
                    if (!library.TryGetValue(role, out var material))
                    {
                        var path = $"{IslandSurfaceLibrary.Root}/Materials/{role}.mat";
                        material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!material || !material.shader || ShaderUtil.ShaderHasError(material.shader))
                            throw new BuildFailedException($"Invalid island material at {path}");
                        library.Add(role, material);
                    }
                    renderer.sharedMaterial = material;
                    if (material == steps) fixedSurfaces.Add(renderer);
                    changed++;
                }
            }
            if (batchIron) TowerIronBatches.Bake(fixedSurfaces);
            Debug.Log($"Island surfaces {scene.name}: {changed} bindings, {library.Count} shared finishes.");
        }

        static string Role(string source, string name, Transform parent)
        {
            string group = parent ? parent.name : "";
            switch (source)
            {
                case "Headland Gravel":
                case "CoastalIsland" when name is "Harrow Rock Island" or "Coastal Road Track":
                    return "Terrain/Island";
                case "CoastalIsland": return name == "Masonry Door Reveal" ? "Stone/Walls" : "Stone/Court";
                case "M_CoastalRock_01": return CoastalRockMeshes.IsAnchor(name) ? "Coastal/Tidal" : "Coastal/Boulders";
                case "PBR_CoastalRock": return name == "Courtyard" ? "Stone/Court" : "Coastal/Tidal";
                case "Pine Bark": return "Vegetation/Trunk";
                case "Pine Needles": return "Vegetation/Needles";
                case "Slate" when name == "Keeper wing pitched slate roof" || group == "Architecture":
                case "BoatShedSlateRoof": return "Architecture/Roof";
                case "BoatShedWeatheredPlanks":
                    if (name.StartsWith("Wall ")) return "Wood/Cladding";
                    if (name.StartsWith("Door Leaf")) return "Wood/Joinery";
                    return "Wood/Walkway";
                case "PBR_LighthouseStone":
                    if (name == "Switch Slate Base") return null;
                    if (name == source && group == "Exterior") return "Stone/Tower";
                    if (name.Contains("Foundation") || name.Contains("Approach") || name.Contains("Seam Connector"))
                        return "Stone/Court";
                    if (name.Contains("Floor") || name.Contains("Tread")) return "Stone/Slab";
                    if (group is "Architecture Collision Overhaul" or "Secret Recorded Radio Room" or "Solid Stair Envelope"
                        or "Upper Tower Spiral" || name.StartsWith("Cellar")) return "Stone/Vault";
                    return "Stone/Walls";
                case "PBR_WeatheredPlaster":
                    if (name.StartsWith("Rock ") || name.StartsWith("Cliff ")) return "Coastal/Tidal";
                    if (name == "Tower Door Step") return "Stone/Court";
                    return name.Contains("Floor") ? "Stone/Slab" : "Architecture/Limewash";
                case "PBR_WeatheredPlanks":
                    if (name == "Dock Plank") return "Wood/Pier";
                    if (name.StartsWith("Rail ") || name is "Horizontal Crossarm" or "Fixed Door Header" or "Tower Door Lintel") return "Wood/Pier";
                    if (name is "Dock Shore Transition" or "Dock Bearer" or "Driftwood Plank" ||
                        name.Contains(" Rail ") || name == "Boat Cradle Beam L" || name == "Boat Cradle Beam R") return "Wood/Walkway";
                    if (name is "Operable Leaf" or "Cellar Hinged Door" or "Keeper tower gate leaf" ||
                        name.Contains("Door_Panel")) return "Wood/Joinery";
                    if (name.Contains("Jamb") || name.Contains("Lintel") ||
                        name.Contains("mullion") || name.Contains("crossbar") || name.Contains("Support") ||
                        group == "Architecture") return "Wood/Beams";
                    if (name.Contains("Floor") || name.Contains("floor") || name.Contains("ceiling") ||
                        name.Contains("Stair") || name.Contains("Storage Crate") || group == "Hiding Spots") return "Wood/Interior";
                    if (group is "Dock Jetty" or "Rustic Fences" or "Gallows Lamp Post" or "Raised Wooden Boardwalk Approach"
                        or "Weathered Coastal Boat Shed" or "Diesel generator assembly" or "Old coastal trail marker"
                        or "Broken clifftop fence post" or "Broken wreck timbers" or "Abandoned East Signal Lookout")
                        return "Wood/Posts";
                    return null;
                case "Weathered Generator Enamel": return "Metal/Diesel";
                case "Oxidised Iron": return name.Contains("Balcony") ? "Metal/SaltIron" : "Metal/Steps";
                case "Study Book Gold" when name == "Coiled Wall Rope":
                case "Ferry Weathered Hemp": return "Coastal/Hawser";
                case "PBR_RustedIron":
                    if (name == "Mooring Line") return "Coastal/Hawser";
                    if (name.StartsWith("Gameplay Tower Band ")) return "Metal/Bands";
                    if (name == "Folded sheet roof") return "Metal/Canopy";
                    if (name == "Switched supply junction") return "Metal/Diesel";
                    if (name == "Generator Plinth") return "Stone/Slab";
                    if (name.Contains("Pipe") || name.Contains("Stovepipe") || name.Contains("Conduit")) return "Metal/Steps";
                    if (group is "Dock Jetty" or "Diesel generator assembly" or "Gameplay Lantern Head" or "Gallows Lamp Post"
                        or "Lantern Deck & Catwalk Master" or "Operable Leaf" or "Architecture" || name.Contains("hinge")
                        || name is "Recessed dock fasteners" or "Roof Ridge Cap" or "Gate latch")
                        return "Metal/SaltIron";
                    return null;
                default: return null;
            }
        }
    }
}
