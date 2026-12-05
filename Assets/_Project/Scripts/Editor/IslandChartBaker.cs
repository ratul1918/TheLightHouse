using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    public static class IslandChartBaker
    {
        const string DirectoryName = "Assets/_Project/Resources/Charts";
        const int Pixels = 512;

        [MenuItem("TheLightHouse/Environment/Bake navigation charts")]
        public static void Bake()
        {
            string path = "Assets/_Project/Scenes/Act1.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            var previous = SceneManager.GetActiveScene();
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                var transforms = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var collider = transforms.First(t => t.name == "Harrow Rock Island").GetComponent<MeshCollider>();
                Physics.SyncTransforms();
                var rooms = roots.SelectMany(r => r.GetComponentsInChildren<RoomTrigger>(true)).Select(r =>
                {
                    var so = new SerializedObject(r);
                    int floor = so.FindProperty("floorLevel").intValue;
                    int layer = r.RoomId is "dock" or "shoreline" or "courtyard" or "cliff-path" ? 0 : floor + 2;
                    var box = r.GetComponent<BoxCollider>();
                    return new ChartRoom {id=r.RoomId, title=so.FindProperty("displayName").stringValue, layer=layer, bounds=box.bounds};
                }).ToArray();
                var layers = new ChartLayer[8];
                var nav = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/_Project/Scenes/Act1/NavMesh-Navigation.asset");
                var handle = NavMesh.AddNavMeshData(nav);
                NavMeshTriangulation mesh;
                try { mesh=NavMesh.CalculateTriangulation(); } finally { handle.Remove(); }
                if (mesh.indices.Length == 0) throw new InvalidDataException("Missing campaign navigation triangles");
                string[] titles = {"Harrow Rock","Cellar","Ground floor","Keeper study","Upper landing","Lantern room","Lower spiral","Upper spiral"};
                string[] roomKeys = {"dock","cellar","arrival-hall","bedroom-library","upper-landing","lantern-room","upper-landing","upper-landing"};
                Directory.CreateDirectory(DirectoryName);
                for (int i=0;i<layers.Length;i++)
                {
                    var anchor = rooms.First(r=>r.id==roomKeys[i]).bounds;
                    var bounds = i==0 ? collider.bounds : anchor;
                    foreach (var r in rooms.Where(r=>r.layer==i)) bounds.Encapsulate(r.bounds);
                    if (i>=2) bounds.Encapsulate(new Bounds(new Vector3(0,anchor.center.y,0),new Vector3(13,1,13)));
                    float width=Mathf.Max(bounds.size.x,bounds.size.z)*1.09f;
                    Vector2 origin=new Vector2(bounds.center.x,bounds.center.z)-Vector2.one*width*.5f;
                    var stair = transforms.FirstOrDefault(t=>t.name==(i==1?"Cellar Stair Ramp Collider":$"Floor {Mathf.Clamp(i-1,1,3)} Stair Landing Platform"));
                    float elevation=anchor.min.y;
                    if(i>=6)
                    {
                        var post=transforms.First(t=>t.name=="Upper Spiral Inner Stanchion "+(i==6?25:50));
                        elevation=post.position.y-.52f;
                        stair=post;
                    }
                    var layer=new ChartLayer {title=titles[i], origin=origin,width=width,elevation=elevation,stair=stair?stair.position:anchor.center};
                    layers[i]=layer;
                    Draw(i,layer,rooms,collider,mesh,transforms,false);
                    if(i==1)Draw(i,layer,rooms,collider,mesh,transforms,true);
                    Debug.Log($"CHART {i} {titles[i]} origin={origin} span={width} floor={layer.elevation}");
                }
                File.WriteAllText(DirectoryName+"/atlas.json", JsonUtility.ToJson(new IslandChartData{layers=layers,rooms=rooms},true));
                AssetDatabase.Refresh();
                foreach(var filename in System.IO.Directory.GetFiles(DirectoryName,"*.png"))
                {
                    var importer=(TextureImporter)AssetImporter.GetAtPath(filename);
                    importer.mipmapEnabled=false; importer.wrapMode=TextureWrapMode.Clamp;
                    importer.textureCompression=TextureImporterCompression.Compressed;
                    importer.SaveAndReimport();
                }
            }
            finally { SceneManager.SetActiveScene(previous); if(opened) EditorSceneManager.CloseScene(scene,true); }
        }

        static void Draw(int index, ChartLayer layer,ChartRoom[] rooms,MeshCollider island, NavMeshTriangulation mesh,Transform[] objects,bool revealCellar)
        {
            var relief=new sbyte[Pixels*Pixels];
            var category=new byte[Pixels*Pixels];
            var secret=rooms.First(r=>r.id=="hidden-room").bounds;
            Vector2 Pixel(Vector3 p)=>layer.Project(p)*Pixels;
            Vector3 World(int x,int y)=>new(layer.origin.x+(x+.5f)*layer.width/Pixels,layer.elevation,layer.origin.y+(y+.5f)*layer.width/Pixels);
            if(index==0)
                for(int y=0;y<Pixels;y++) for(int x=0;x<Pixels;x++)
                {
                    var p=World(x,y); p.y=island.bounds.max.y+1;
                    if(island.Raycast(new Ray(p,Vector3.down),out var hit,100f) )
                    {
                        var k=y*Pixels+x;
                        if(hit.point.y>=-.55f) category[k]=1;
                        relief[k]=(sbyte)Mathf.Clamp(Mathf.RoundToInt(hit.point.y*5f+hit.normal.x*12-hit.normal.z*12),-8,14);
                    }
                }
            for(int k=0;k<mesh.indices.Length;k+=3)
            {
                Vector3 a=mesh.vertices[mesh.indices[k]], b=mesh.vertices[mesh.indices[k+1]], c=mesh.vertices[mesh.indices[k+2]];
                Vector2 p=Pixel(a), q=Pixel(b), r=Pixel(c);
                float cross=Cross(q-p,r-p);
                if(Mathf.Abs(cross)<.0001f) continue;
                for(int y=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(p.y,q.y,r.y)));y<=Mathf.Min(Pixels-1,Mathf.CeilToInt(Mathf.Max(p.y,q.y,r.y)));y++)
                for(int x=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(p.x,q.x,r.x)));x<=Mathf.Min(Pixels-1,Mathf.CeilToInt(Mathf.Max(p.x,q.x,r.x)));x++)
                {
                    var v=new Vector2(x+.5f,y+.5f)-p;
                    float u=Cross(v,r-p)/cross,w=Cross(q-p,v)/cross;
                    if(u<0||w<0||u+w>1)continue;
                    float h=a.y+u*(b.y-a.y)+w*(c.y-a.y);
                    if(index==0 ? h<-.35f||h>1.6f : Mathf.Abs(h-layer.elevation)>1.65f) continue;
                    var pos=World(x,y);
                    if(index==1 && !revealCellar && pos.x>=secret.min.x-.5f && pos.x<=secret.max.x+.5f && pos.z>=secret.min.z-.5f && pos.z<=secret.max.z+.5f)continue;
                    if(index!=0 && !(index>=2 && pos.x*pos.x+pos.z*pos.z<48) &&
                        !rooms.Any(room=>room.layer==index && (revealCellar||room.id!="hidden-room") && room.bounds.SqrDistance(new Vector3(pos.x,room.bounds.center.y,pos.z))<.18f))continue;
                    category[y*Pixels+x]=2;
                }
            }
            if(index==0)
                foreach(var t in objects.Where(t=>t.name.Contains("Foundation")||t.name=="Floor 1 Ground Flagstone Slab"||t.name=="Continuous Dock Deck"))
                    if(t.TryGetComponent<Collider>(out var solid) && solid.enabled && !solid.isTrigger)
                    {
                        var box=solid.bounds; var min=Pixel(box.min); var max=Pixel(box.max);
                        for(int y=Mathf.Max(0,(int)min.y);y<Mathf.Min(Pixels,max.y);y++)
                        for(int x=Mathf.Max(0,(int)min.x);x<Mathf.Min(Pixels,max.x);x++)
                        {
                            var pos=World(x,y); pos.y=box.max.y+1;
                            if(solid.Raycast(new Ray(pos,Vector3.down),out _,box.size.y+2))category[y*Pixels+x]=3;
                        }
                    }
            // Trace only the permanent structure. Movable actors, pickups and triggers never enter the bake.
            foreach(var t in objects)
            {
                if(!t.gameObject.activeInHierarchy || !t.TryGetComponent<Collider>(out var solid) || solid.isTrigger || !solid.enabled)continue;
                string n=t.name;
                bool door=t.GetComponent<Door>();
                bool tread=n.Contains("Tread")||n.Contains("Landing Platform");
                bool wall=n.Contains("Wall") || n.Contains("Foundation");
                bool path=n.Contains("Flagstone")||n.Contains("Boardwalk")||n.Contains("Dock Plank");
                if(index==0 ? !path : !(door||wall||tread))continue;
                var b=solid.bounds;
                float h=layer.elevation+(wall?.85f:0);
                if(index!=0 && (b.min.y>h+(tread?1.5f:.4f)||b.max.y<h-(tread?1.5f:.4f)))continue;
                if(index==1 && !revealCellar && b.Intersects(secret))continue;
                Vector2 l=Pixel(b.min),u=Pixel(b.max);
                for(int y=Mathf.Max(0,(int)l.y);y<Mathf.Min(Pixels,Mathf.CeilToInt(u.y));y++)
                for(int x=Mathf.Max(0,(int)l.x);x<Mathf.Min(Pixels,Mathf.CeilToInt(u.x));x++)
                {
                    var pos=World(x,y);pos.y=b.max.y+.2f;
                    if(solid.Raycast(new Ray(pos,Vector3.down),out _,b.size.y+.4f))
                        category[y*Pixels+x]=(byte)(door?5:tread?6:path?4:3);
                }
            }
            Color32[] colors={new(25,40,47,255),new(91,96,85,255),new(141,134,108,255),new(72,69,55,255),new(166,150,118,255),new(188,162,112,255),new(115,103,77,255)};
            var pixels=new Color32[category.Length];
            for(int k=0;k<pixels.Length;k++)
            {
                int x=k%Pixels,y=k/Pixels; byte id=category[k];
                var ink=colors[id];
                int grain=((x*73^y*57^x*y*3)&7)-3 + relief[k];
                if(index==0 && x>0 && relief[k]/3!=relief[k-1]/3)grain-=8;
                if(x>0&&category[k-1]!=id||y>0&&category[k-Pixels]!=id)grain+=23;
                if(id==0 && (x%64==0||y%64==0))grain+=7;
                pixels[k]=new Color32((byte)(ink.r+grain),(byte)(ink.g+grain),(byte)(ink.b+grain),255);
            }
            var tex=new Texture2D(Pixels,Pixels,TextureFormat.RGB24,false);
            tex.SetPixels32(pixels);tex.Apply();string sheet=revealCellar?"cellar-explored":"floor"+index;
            File.WriteAllBytes($"{DirectoryName}/{sheet}.png",tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    }
}
