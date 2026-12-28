using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    internal sealed class TidalBank : MonoBehaviour
    {
        readonly List<Mesh> batches = new();
        Light lantern;
        static readonly int Lamp = Shader.PropertyToID("_ShoreLantern");
        [SerializeField, Min(0)] int stones = 72;
        [SerializeField, Min(0)] int weeds = 34;

        internal void Build(TidalFooting tide)
        {
            var volume = new GameObject("Tidal contact", typeof(BoxCollider));
            volume.transform.SetParent(transform,false);
            volume.layer = LayerMask.NameToLayer("Ignore Raycast");
            var box = volume.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.transform.position = new Vector3(23,tide.Level-.38f,-2);
            box.size = new Vector3(14,.76f,16);
            var cove = Instantiate(volume,transform);
            cove.transform.position = new Vector3(-6,tide.Level-.38f,-31);
            cove.GetComponent<BoxCollider>().size = new Vector3(12,.76f,12);
            var lightObject = GameObject.Find("Dock Lantern Light");
            if (lightObject) lantern = lightObject.GetComponent<Light>();

            var fog=FindAnyObjectByType<FogCards>();
            if(fog)
            {
                fog.SeaMist(new Vector3(22,tide.Level+.22f,-2));
                fog.SeaMist(new Vector3(-6,tide.Level+.22f,-31));
            }

            var headland = GameObject.Find("Harrow Rock Headlands");
            if (headland)
                foreach (Transform tree in headland.transform)
                    if (tree.name is "Wind-bent coastal pine" or "Eroded headland outcrop")
                        Seat(tree,tide,tree.name.StartsWith("Wind"));
            var arrival = GameObject.Find("Island Arrival");
            if (arrival)
                foreach (Transform rock in arrival.transform)
                    if (rock.name=="Shore Boulder") Seat(rock,tide,false);

            // Boards 0–5 are part of the baked wreck. Seat the loose boards
            // once against the same tidal floor used for wading.
            for (int i=6;i<=9;i++)
            {
                var board=GameObject.Find("Driftwood Plank "+i);
                if (!board) continue;
                var plank=board.transform;
                var half=Vector3.ProjectOnPlane(plank.forward, Vector3.up).normalized * (.5f*plank.lossyScale.z);
                var p=plank.position;
                if (half.sqrMagnitude<.001f || !tide.Floor(p-half,out var rear) ||
                    !tide.Floor(p+half,out var front) || !tide.Floor(p,out var middle)) continue;
                var centre=(front+rear)*.5f;
                centre.y=Mathf.Min(centre.y,middle.y)-Mathf.Min(.022f,plank.lossyScale.y*.21f);
                plank.SetPositionAndRotation(centre,Quaternion.LookRotation(front-rear,Vector3.up));
            }

            var seed = new System.Random(481);
            float Roll(float low,float high) => Mathf.Lerp(low,high,(float)seed.NextDouble());
            void Scatter(string label,int count,Vector3 size)
            {
                var go = GameObject.Find(label);
                if (!go || !go.TryGetComponent<MeshFilter>(out var source) || !source.sharedMesh ||
                    !source.sharedMesh.isReadable || !go.TryGetComponent<MeshRenderer>(out var surface)) return;
                var parts = new List<CombineInstance>();
                var bounds = source.sharedMesh.bounds;
                bool sill=label=="Shore Boulder";
                // Tuck small broken stones into the south apron. Keep the top
                // below a boot sole and the original scatter seed independent.
                if(sill)
                {
                    var edge=new System.Random(87);
                    float Unit() => (float)edge.NextDouble();
                    for(int n=0;n<58;n++)
                    {
                        float x=-10+Unit()*13;
                        var point=new Vector3(x,0,-18.9f+.34f*Mathf.Sin(x*1.3f)-Unit()*1.4f);
                        if(!tide.Floor(point,out var bed)) continue;
                        var scale=new Vector3((.09f+Unit()*.35f)/Mathf.Max(.01f,bounds.size.x),
                            .062f/Mathf.Max(.01f,bounds.size.y),(.06f+Unit()*.17f)/Mathf.Max(.01f,bounds.size.z));
                        parts.Add(new CombineInstance { mesh=source.sharedMesh,
                            transform=Matrix4x4.TRS(bed-Vector3.up*.009f,Quaternion.Euler(0,Unit()*360,0),scale)
                            *Matrix4x4.Translate(-bounds.center) });
                    }
                }
                for (int i=0;i<count+(sill ? 29 : 0);i++)
                {
                    Vector3 p = i%5==0 ? new(Roll(-9,-2),0,Roll(-35,-26)) : new(Roll(15,28),0,Roll(-9,6));
                    if (i>=count) p=i-count<16 ? new(Roll(31.5f,33.3f),0,Roll(-8,-2)) : new(Roll(-10,-2),0,Roll(-36.5f,-36.1f));
                    if (!tide.Floor(p,out p) || i<count && (p.y>tide.Level+.28f || p.y<tide.Level-.59f)) continue;
                    var s = size*Roll(.42f,1.32f);
                    if (i>=count) s=new Vector3(Roll(.65f,1.6f),Roll(.48f,1.13f),Roll(.68f,1.54f));
                    var scale = new Vector3(s.x/Mathf.Max(.01f,bounds.size.x),s.y/Mathf.Max(.01f,bounds.size.y),s.z/Mathf.Max(.01f,bounds.size.z));
                    p.y += s.y*(label=="Coastal Grass" ? .42f : .08f);
                    parts.Add(new CombineInstance { mesh=source.sharedMesh,
                        transform=Matrix4x4.TRS(p,Quaternion.Euler(Roll(-8,8),Roll(0,360),Roll(-7,7)),scale)
                            * Matrix4x4.Translate(-bounds.center) });
                }
                if(parts.Count==0) return;
                var mesh = new Mesh { name="Wrack line "+label, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(parts.ToArray());
                batches.Add(mesh);
                var item=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                item.transform.SetParent(transform,true);
                item.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=item.GetComponent<MeshRenderer>();
                r.sharedMaterial=surface.sharedMaterial;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Scatter("Shore Boulder",stones,new(.38f,.14f,.28f));
            Scatter("Coastal Grass",weeds,new(.31f,.29f,.26f));
            Scatter("Driftwood Plank 0",8,new(.16f,.09f,1.12f));
        }

        static void Seat(Transform item,TidalFooting tide,bool tree)
        {
            var p=item.position;
            if (p.x<13 || p.x>34 || p.z < -14 || p.z>13 || !tide.Floor(p,out var floor)) return;
            if (tree && floor.y < tide.Level+.35f)
            {
                p.z=7.4f+Mathf.Repeat(p.x*1.71f,3);
                if (!tide.Floor(p,out floor)) return;
            }
            if (item.name=="Shore Boulder" && item.TryGetComponent<Renderer>(out var r))
                item.position+=Vector3.up*(floor.y-r.bounds.center.y);
            else item.position=floor-Vector3.up*(tree ? .06f : .14f);
        }

        void LateUpdate()
        {
            Vector4 light=Vector4.zero;
            if (lantern && lantern.isActiveAndEnabled)
            {
                light=lantern.transform.position;
                light.w=Mathf.Clamp01(lantern.intensity);
            }
            Shader.SetGlobalVector(Lamp,light);
        }
        void OnDestroy()
        {
            Shader.SetGlobalVector(Lamp,Vector4.zero);
            foreach(var mesh in batches) Destroy(mesh);
        }
    }
}
