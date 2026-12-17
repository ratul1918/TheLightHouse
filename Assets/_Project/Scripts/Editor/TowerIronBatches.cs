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
            foreach (var group in iron.Where(IsFixedRail).GroupBy(r => (
                r.transform.parent, r.sharedMaterial, r.gameObject.layer, r.renderingLayerMask,
                r.shadowCastingMode, r.receiveShadows, r.lightProbeUsage, r.reflectionProbeUsage,
                cell: Vector3Int.FloorToInt(r.bounds.center / CellSize))))
            {
                var members = group.ToArray();
                if (members.Length < 2) continue;

                var anchor = members[0];
                var toLocal = anchor.transform.worldToLocalMatrix;
                var pieces = new CombineInstance[members.Length];
                uint indices = 0;
                for (int i = 0; i < members.Length; i++)
                {
                    var mesh = members[i].GetComponent<MeshFilter>().sharedMesh;
                    pieces[i] = new CombineInstance
                    {
                        mesh = mesh,
                        transform = toLocal * members[i].transform.localToWorldMatrix
                    };
                    indices += mesh.GetIndexCount(0);
                }

                var combined = new Mesh { name = $"Stair iron {batches}" };
                combined.CombineMeshes(pieces);
                if (combined.GetIndexCount(0) != indices)
                    throw new BuildFailedException($"Incomplete stair batch at {anchor.name}");

                // Only the processed scene changes. Keep every original transform and collider.
                anchor.GetComponent<MeshFilter>().sharedMesh = combined;
                for (int i = 1; i < members.Length; i++) members[i].enabled = false;
                parts += members.Length;
                batches++;
            }
            Debug.Log($"Tower iron grouped {parts} fixed pieces into {batches} batches.");
        }

        static bool IsFixedRail(MeshRenderer r)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.lightmapIndex >= 0 ||
                r.HasPropertyBlock() || r.sharedMaterials.Length != 1 || r.GetComponentInParent<LODGroup>())
                return false;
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
            return fixedRail && r.TryGetComponent<MeshFilter>(out var filter) &&
                   filter.sharedMesh && filter.sharedMesh.subMeshCount == 1;
        }
    }
}
