using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class TowerIronBatches
    {
        // Keep each stretch of rail independently cullable, especially from inside the spiral.
        const float CellSize = 4f;

        internal static void Bake(List<MeshRenderer> iron)
        {
            int parts = 0, batches = 0;
            foreach (var group in iron.Distinct().Where(IsFixedSurface).GroupBy(r => (
                deck:IsDeck(r), finish:Finish(r), r.transform.parent, r.sharedMaterial, r.gameObject.layer, r.renderingLayerMask,
                r.shadowCastingMode, r.receiveShadows, r.lightProbeUsage, r.reflectionProbeUsage,
                cell: Vector3Int.FloorToInt(r.bounds.center /
                    (r.transform.parent && r.transform.parent.name=="Upper Tower Spiral" ? 5.4f : CellSize)))))
            {
                var members = group.ToArray();
                if (members.Length < 2) continue;

                var anchor = members[0];
                var toLocal = anchor.transform.worldToLocalMatrix;
                var pieces = new CombineInstance[members.Length];
                // Keep the exact per-plank grain offsets and bevel coordinate
                // when several boards share one object-to-world matrix.
                var boards=group.Key.deck ? new List<Vector4>() : null;
                uint indices = 0;
                for (int i = 0; i < members.Length; i++)
                {
                    var mesh = members[i].GetComponent<MeshFilter>().sharedMesh;
                    pieces[i] = new CombineInstance
                    {
                        mesh = mesh,
                        transform = toLocal * members[i].transform.localToWorldMatrix
                    };
                    if(boards!=null)
                    {
                        var pivot=members[i].transform.position;
                        foreach(var v in mesh.vertices)
                            boards.Add(new Vector4(pivot.x,pivot.y,pivot.z,2+Mathf.Abs(v.z)));
                    }
                    indices += mesh.GetIndexCount(0);
                }

                var combined = new Mesh { name = $"Stair iron {batches}" };
                combined.CombineMeshes(pieces);
                if(boards!=null)combined.SetUVs(3,boards);
                if (combined.GetIndexCount(0) != indices)
                    throw new BuildFailedException($"Incomplete stair batch at {anchor.name}");

                // Only the processed scene changes. Keep every original transform and collider.
                anchor.GetComponent<MeshFilter>().sharedMesh = combined;
                for (int i = 1; i < members.Length; i++) members[i].enabled = false;
                parts += members.Length;
                batches++;
            }
            Debug.Log($"Tower iron and masonry grouped {parts} fixed pieces into {batches} batches.");
        }

        internal static bool FixedMasonry(MeshRenderer r)
        {
            string name = r.name;
            return name is "Cellar Arch Voussoir" or "Masonry Door Reveal" or "Fixed Door Header" or
                    "Courtyard Approach Flagstone" or "East Approach Stone" ||
                name.StartsWith("Gallery Stanchion ") || name.StartsWith("Catwalk Rail Post ") ||
                name.StartsWith("Catwalk Corbel Bracket ") || name.StartsWith("Lantern Mullion ") ||
                name.StartsWith("Room ") && name.Contains(" Wall Arc ") ||
                name.StartsWith("Closed Masonry Sector ") || name.StartsWith("Outer Tower Stone Arc ") ||
                name is "Corridor Barrel Vault" or "Cellar Stone Tread";
        }

        static bool IsFixedSurface(MeshRenderer r)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.lightmapIndex >= 0 ||
                r.sharedMaterials.Length != 1 || r.GetComponentInParent<LODGroup>())
                return false;
            if (r.HasPropertyBlock() && (!IsDeck(r) || !Finish(r).HasValue)) return false;
            string name = r.name;
            bool fixedRail = r.transform.parent?.name switch
            {
                "Upper Tower Spiral" => name.Contains(" Stanchion "),
                "Architecture Collision Overhaul" => name.StartsWith("Stair Baluster ") || name.StartsWith("Visual Tread "),
                "Interior Ceilings and Handrails" => name.Contains(" Handrail "),
                "Floor 2 Wellhole Guard" or "Floor 3 Wellhole Guard" or "Lantern Deck Wellhole Guard"
                    => name.Contains(" Guard Post "),
                _ => false
            };
            // Only planar, world-mapped surfaces with no per-object tint can share
            // a transform. Preserve light probes, layers and tight culling cells.
            bool masonry = FixedMasonry(r) && r.sharedMaterial.HasProperty("_Mapping") &&
                r.sharedMaterial.GetFloat("_Mapping") == 1 && r.sharedMaterial.GetFloat("_Variation") == 0;
            return (fixedRail || masonry || IsDeck(r) && r.sharedMaterial.shader.name=="TheLightHouse/Maritime Lit") &&
                   r.TryGetComponent<MeshFilter>(out var filter) &&
                   filter.sharedMesh && filter.sharedMesh.subMeshCount == 1 && filter.sharedMesh.isReadable;
        }
        // The wet-look controller applies the same rain response to each
        // exposed board. Keep unlike finishes and any custom overrides separate.
        static float? Finish(MeshRenderer r)
        {
            if (!IsDeck(r) || !r.HasPropertyBlock()) return -1;
            var block=new MaterialPropertyBlock();
            r.GetPropertyBlock(block,0);
            if(!block.isEmpty)return null;
            r.GetPropertyBlock(block);
            int smooth=Shader.PropertyToID("_Smoothness");
            var shader=r.sharedMaterial.shader;
            for(int i=0;i<shader.GetPropertyCount();i++)
            {
                int id=shader.GetPropertyNameId(i);
                if(id!=smooth && block.HasProperty(id))return null;
            }
            return block.HasFloat(smooth) ? block.GetFloat(smooth) : -1;
        }

        internal static bool IsDeck(MeshRenderer r) =>
            r.name=="Dock Plank" && r.transform.parent?.name=="Dock Jetty" ||
            r.name.StartsWith("Boardwalk Plank ") && r.transform.parent?.name=="Raised Wooden Boardwalk Approach";
    }
}
