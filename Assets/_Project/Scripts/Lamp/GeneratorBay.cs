using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    // Reuse the generator's lean-to, conduit, switchgear and service lamp.
    [DisallowMultipleComponent]
    internal sealed class GeneratorBay : MonoBehaviour
    {
        [SerializeField] Vector3 basePoint=new(5.64f,.15f,-6.52f);
        [SerializeField] Vector3 entrance=new(5.1f,.15f,-9.55f);
        internal Vector3 Entrance=>entrance;
        internal bool Inside(Vector3 p)=>p.x>3.84f && p.x<7.5f && p.z>entrance.z && p.z<-5.38f && p.y<2.6f;

        void Awake()
        {
            var plant=GameObject.Find("Diesel generator assembly");
            if(!plant)return;
            var roof=plant.transform.Find("Folded sheet roof");
            var post=plant.transform.Find("Lean-to upright");
            if(!post || !roof)return;
            var delta=basePoint-plant.transform.position;
            plant.transform.position=basePoint;
            transform.position+=delta;
            var bulb=GameObject.Find("Generator electric light");
            if(bulb)bulb.transform.position+=delta;
            roof.position=new(5.67f,2.85f,-7.45f);
            roof.localScale=new(4.08f,.14f,4.65f);
            roof.rotation=Quaternion.identity;
            var wood=post.GetComponent<Renderer>().sharedMaterial;
            var steel=roof.GetComponent<Renderer>().sharedMaterial;
            var room=new GameObject("Generator room").transform;
            room.SetParent(plant.transform,true);
            void Panel(string label,Vector3 at,Vector3 size,Material surface,bool solid=true)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name=label;
                part.transform.SetParent(room,false);
                part.transform.position=at;
                part.transform.localScale=size;
                part.GetComponent<Renderer>().sharedMaterial=surface;
                part.GetComponent<BoxCollider>().enabled=solid;
                if(!solid)return;
                var wall=part.AddComponent<NavMeshObstacle>();
                wall.shape=NavMeshObstacleShape.Box;wall.size=Vector3.one;wall.carving=true;
            }
            foreach(float x in new[]{3.84f,7.5f})Panel("Plank return",new(x,1.45f,-7.47f),new(.13f,2.8f,4.28f),wood);
            Panel("Supply wall",new(5.67f,1.45f,-5.38f),new(3.66f,2.8f,.12f),wood);
            Panel("West jamb",new(4.05f,1.45f,-9.55f),new(.42f,2.8f,.14f),wood);
            Panel("East jamb",new(6.72f,1.45f,-9.55f),new(1.56f,2.8f,.14f),wood);
            Panel("Service lintel",new(5.1f,2.53f,-9.55f),new(1.68f,.52f,.15f),steel,false);
            Panel("Cable tray",new(6.85f,1.55f,-6.18f),new(1.24f,.07f,.09f),steel,false);
            var sign=new GameObject("Diesel service sign").AddComponent<TextMesh>();
            // Keep the lettering independent of the imported plant's reflected axes.
            sign.transform.SetParent(room,true);
            sign.transform.rotation=Quaternion.identity;
            sign.transform.position=new(5.1f,2.54f,-9.64f);
            sign.anchor=TextAnchor.MiddleCenter;sign.fontSize=76;sign.characterSize=.028f;
            sign.gameObject.AddComponent<EntranceLettering>();
            sign.text="GENERATOR";sign.color=new Color(.96f,.86f,.61f);
        }
    }
}
