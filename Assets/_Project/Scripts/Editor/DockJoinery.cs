using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class DockJoinery
    {
        static CombineInstance Part(Mesh timber, Vector3 center, Vector3 size) => new()
        {
            mesh = timber, transform = Matrix4x4.TRS(center, Quaternion.identity, size)
        };

        static Mesh Assemble(params CombineInstance[] parts)
        {
            var mesh = new Mesh();
            mesh.CombineMeshes(parts);
            return mesh;
        }

        internal static Mesh Pile(Transform frame, Mesh timber, IslandArrivalSettings settings)
        {
            float bottom = (settings.seaLevel - settings.pileEmbedDepth - frame.position.y) / frame.lossyScale.y;
            return Assemble(Part(timber,new(0,(.5f+bottom)*.5f,0),new(1,.5f-bottom,1)));
        }

        internal static Mesh Stringer(Transform frame, Mesh timber, Bounds deck)
        {
            float length = (deck.size.z - .04f) / frame.lossyScale.z;
            float mid = (deck.center.z - frame.position.z) / frame.lossyScale.z;
            return Assemble(Part(timber,new(0,-.16f,mid),new(1,1,length)));
        }

        internal static Mesh Tie(Transform frame, Mesh timber, Bounds deck)
        {
            // Four old loose planks protruded through the deck. Keep their anchors and seat the wood below the beams.
            var tie = Part(timber,new(deck.center.x,deck.min.y-.315f,frame.position.z),new(deck.size.x-.04f,.13f,.19f));
            tie.transform = frame.worldToLocalMatrix * tie.transform;
            var parts = new List<CombineInstance> { tie };
            foreach (float side in new[]{-1f,1f})
            {
                var brace = Part(timber,Vector3.zero,Vector3.one);
                var anchor = new Vector3(deck.center.x + side * 1.1f,deck.min.y-.10f,frame.position.z);
                brace.transform = frame.worldToLocalMatrix * Matrix4x4.TRS(anchor, Quaternion.identity, new(.17f,.29f,.20f));
                parts.Add(brace);
            }
            return Assemble(parts.ToArray());
        }

        internal static Mesh Driftwood(Transform frame, Mesh timber, MeshCollider terrain)
        {
            var wood = Object.Instantiate(timber);
            var vertices = wood.vertices;
            Vector3 Settle(float z)
            {
                Vector3 p = frame.TransformPoint(new(0,-.5f,z));
                if (!terrain.Raycast(new Ray(p + Vector3.up * 5,Vector3.down),out var hit,12))
                    throw new System.InvalidOperationException("Missing beach under driftwood");
                return frame.InverseTransformVector(Vector3.up * (hit.point.y - p.y - .018f));
            }
            var a = Settle(-.5f);
            var b = Settle(.5f);
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] += Vector3.Lerp(a,b,vertices[i].z + .5f);
            wood.vertices = vertices;
            wood.RecalculateNormals();
            wood.RecalculateBounds();
            return wood;
        }

        internal static Mesh Landing(Transform frame, Mesh timber, Bounds deck, IslandArrivalSettings settings)
        {
            var parts = new List<CombineInstance>();
            int count = settings.landingBoards;
            float step = 1f / count;
            // The landing meets the pier obliquely. Shear the first courses to meet the last full deck board.
            float Start(float x) => (deck.max.z + .008f - frame.TransformPoint(new(x,.5f,0)).z) /
                frame.TransformVector(Vector3.forward).z;
            for (int i = 0; i < count; i++)
                parts.Add(Part(timber, new(0,.17f,(i+.5f)*step), new(1,.66f,step - .005f)));
            var deckBoards = Assemble(parts.ToArray());
            var vertices = deckBoards.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i].z = Mathf.Lerp(Start(vertices[i].x),.5f,vertices[i].z);
            deckBoards.vertices = vertices;
            deckBoards.RecalculateNormals();
            parts.Clear();
            parts.Add(Part(deckBoards,Vector3.zero,Vector3.one));
            var blocking = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            foreach (float x in new[]{-.39f,.39f})
            {
                float a = Start(x);
                parts.Add(Part(blocking,new(x,-.85f,(a+.5f)*.5f),new(.12f,1.42f,.5f-a)));
                foreach (float z in new[]{a+.07f,.12f,.44f})
                    parts.Add(Part(blocking,new(x,-3.6f,z),new(.135f,4.3f,.068f)));
            }
            parts.Add(Part(blocking, new(0,-1.35f,.474f), new(1.02f,2.42f,.054f)));
            var mesh = Assemble(parts.ToArray());
            Object.DestroyImmediate(deckBoards);
            return mesh;
        }
    }
}
