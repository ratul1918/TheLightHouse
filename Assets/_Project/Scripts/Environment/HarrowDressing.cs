using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    // Bind after deserialization, so rebuilt chapters and older scenes use the same visual anchors.
    public sealed class HarrowDressing : MonoBehaviour
    {
        const string Bank = "HarrowDress/";
        readonly Dictionary<string, Material> variants = new();
        readonly Dictionary<string, Material[]> finishes = new();
        readonly Dictionary<string, Mesh> shapes = new();
        [SerializeField, Range(.02f,.3f)] float detailThreshold = .085f;
        [SerializeField, Range(.001f,.02f)] float cullThreshold = .005f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= Dress;
            SceneManager.sceneLoaded += Dress;
        }

        static void Dress(Scene scene, LoadSceneMode mode)
        {
            if (scene.name is not ("Act1" or "Act2" or "Act3" or "Act4" or "Act5")) return;
            var root = new GameObject("Harrow visual details");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<HarrowDressing>().Apply(scene);
        }

        Mesh lockerTrim, cabinetShell;

        void OnDestroy()
        {
            if (lockerTrim) Destroy(lockerTrim);
            if (cabinetShell) Destroy(cabinetShell);
            foreach (var m in variants.Values) Destroy(m);
        }

        Mesh Shape(string key)
        {
            if (!shapes.TryGetValue(key, out Mesh m)) shapes[key] = m = Resources.Load<Mesh>(Bank + key);
            return m;
        }

        Material[] Finish(string key)
        {
            if (!finishes.TryGetValue(key, out var set))
            {
                Material Mat(string id) => Resources.Load<Material>(Bank + id);
                set = key switch
                {
                    "pine_sapling_small" => new[] { Mat(key+"_bark"), Mat(key+"_twig") },
                    "Lantern_01" => new[] { Mat(key+"_brass") },
                    "vintage_cabinet_01" => new[] { Mat(key+"_a") },
                    _ => new[] { Mat(key) }
                };
                finishes[key]=set;
            }
            return set;
        }

        bool Place(string key, Transform parent, Vector3 center, Vector3 size, Quaternion orientation)
        {
            Mesh close = Shape(key), far = Shape(key+"_far");
            var materials = Finish(key);
            if (!close || !far || !materials[0]) return false;
            var node = new GameObject(key);
            var pivot=node.transform;
            pivot.SetParent(parent,false);
            pivot.localPosition=center;
            pivot.localRotation=orientation;
            var group=node.AddComponent<LODGroup>();
            var extent=close.bounds.size;
            var scale = new Vector3(size.x/extent.x,size.y/extent.y,size.z/extent.z);
            Renderer[] Part(Mesh mesh)
            {
                var piece=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                piece.transform.SetParent(pivot,false);
                piece.transform.localScale=scale;
                piece.transform.localPosition=-Vector3.Scale(close.bounds.center,scale);
                piece.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=piece.GetComponent<MeshRenderer>();
                r.sharedMaterials=materials;
                return new Renderer[] {r};
            }
            group.SetLODs(new[]{new LOD(detailThreshold,Part(close)),new LOD(cullThreshold,Part(far))});
            group.RecalculateBounds();
            return true;
        }

        bool Replace(MeshRenderer r,string key,Vector3 size,float yaw=0)
        {
            if(!Place(key,transform,r.bounds.center,size,Quaternion.Euler(0,r.transform.eulerAngles.y+yaw,0)))return false;
            r.enabled=false;
            return true;
        }

        void Apply(Scene scene)
        {
            var list=new List<MeshRenderer>();
            var all=new List<MeshRenderer>();
            foreach(var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(false,list);
                all.AddRange(list);
            }
            bool diningReplaced=false;
            foreach(var r in all)
            {
                if(!r || !r.enabled || !r.sharedMaterial)continue;
                Plant(r);
                if(r.name=="Scarred Oak Tabletop")
                    diningReplaced=ReplaceDiningTable(r);
                else Furnish(r);
                if(r.enabled)Surface(r);
            }
            // Legacy combined meshes include a second round table, wheel and an unlit pendant.
            if(diningReplaced)
                foreach(var r in all)
                    if(r.transform.parent && r.transform.parent?.name=="DiningArea" &&
                        r.name is "PBR_WeatheredPlanks" or "PBR_RustedIron")r.enabled=false;
            Shader.SetGlobalTexture("_HarrowSkyDensity", Resources.Load<Texture2D>(Bank+"SkyDensity"));
        }

        void Plant(MeshRenderer r)
        {
            var b=r.bounds;
            int seed=Mathf.Abs(Mathf.RoundToInt(b.center.x*73+b.center.z*31));
            if(r.name=="Pine needle crown" && r.transform.parent)
            {
                string species=(seed%3) switch {0=>"pine_tree_01",1=>"fir_tree_01",_=>"pine_sapling_medium"};
                var original=r.GetComponent<MeshFilter>().sharedMesh.bounds;
                if(Place(species,r.transform,original.center,original.size,Quaternion.Euler(0,seed%360,0)))
                {
                    r.enabled=false;
                    if(r.transform.parent.TryGetComponent<MeshRenderer>(out var trunk))
                        Cover(trunk,species+"_bark");
                }
                if(seed%2==0 && r.transform.parent.TryGetComponent<MeshRenderer>(out var tree))
                {
                    var basePoint=tree.bounds.center-Vector3.up*tree.bounds.extents.y;
                    var offset=Quaternion.Euler(0,seed%360,0)*Vector3.forward*1.35f;
                    var (key,size)=(seed%10) switch
                    {
                        0=>("tree_stump_01",new Vector3(1.04f,.54f,1.1f)),
                        2=>("dry_branches_medium_01",new Vector3(.8f,.22f,.65f)),
                        4=>("dead_tree_trunk",new Vector3(2.1f,.26f,.24f)),
                        6=>("pine_sapling_small",new Vector3(1,1.7f,1)),
                        _=>("fern_02",new Vector3(.85f,.52f,.85f))
                    };
                    var at=basePoint+offset;
                    if(Physics.Raycast(at+Vector3.up*2,Vector3.down,out var hit,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        && hit.normal.y>.72f && hit.point.y>0 && hit.collider.name.Contains("Island"))
                        Place(key,transform,hit.point+Vector3.up*size.y*.4f,size,Quaternion.Euler(0,seed%360,0));
                }
            }
            else if(r.name=="Blade Quad 0" && r.transform.parent && r.transform.parent.name.StartsWith("Marram Grass Clump"))
            {
                if(Replace(r,seed%5==0?"fern_02":"grass_medium_01",new(.58f,.57f,.55f),seed%180))
                {
                    var other=r.transform.parent.Find("Blade Quad 1");
                    if(other && other.TryGetComponent<MeshRenderer>(out var blade))blade.enabled=false;
                }
            }
            else if(r.name=="Dock Shore Rock" || r.name=="Salt-worn cairn stone")
                Replace(r,seed%2==0?"rock_moss_set_01":"rock_moss_set_02",b.size);
            else if(r.name=="Eroded headland outcrop" && seed%4==0)
                Replace(r,"coast_rocks_01",b.size);
        }

        bool ReplaceDiningTable(MeshRenderer r)
        {
            if(!Place("painted_wooden_table",transform,r.bounds.center-Vector3.up*.39f,
                new(1.39f,.85f,1.48f),Quaternion.identity))return false;
            r.enabled=false;
            foreach(Transform child in r.transform.parent)
                if(child.name.StartsWith("Table Leg (") && child.TryGetComponent<MeshRenderer>(out var leg))leg.enabled=false;
            return true;
        }

        void Furnish(MeshRenderer r)
        {
            if (r.transform.parent?.name == "Hiding Spots" &&
                r.name is "generator-locker" or "lantern-cabinet" or "upper-locker" or
                    "keeper-wardrobe" or "pantry-cupboard" or "library-wardrobe" &&
                r.TryGetComponent<HidingSpot>(out var spot))
            {
                if (!lockerTrim) lockerTrim = HarrowLockerTrim.Build();
                if (!lockerTrim) return;
                var trim = new GameObject("Locker fittings").AddComponent<HarrowLockerTrim>();
                trim.transform.SetParent(transform, false);
                float facing = r.name switch
                {
                    "generator-locker" => 180,
                    "library-wardrobe" => -90,
                    "lantern-cabinet" => 0,
                    _ => 90
                };
                trim.transform.SetPositionAndRotation(r.bounds.center, Quaternion.Euler(0,facing,0));
                trim.Fit(spot, lockerTrim, Finish("Metal063")[0]);
                return;
            }
            switch(r.name)
            {
                case "Fridge Cabinet" when r.transform.parent?.name=="Vintage Enameled Refrigerator":
                    if (!cabinetShell) cabinetShell = HarrowEnamel.Cabinet();
                    var cabinet = new GameObject("Icebox", typeof(MeshFilter), typeof(MeshRenderer));
                    cabinet.transform.SetParent(transform,false);
                    cabinet.transform.position = r.bounds.center;
                    cabinet.GetComponent<MeshFilter>().sharedMesh = cabinetShell;
                    cabinet.GetComponent<MeshRenderer>().sharedMaterials = new[] { r.sharedMaterial, Finish("Metal063")[0] };
                    r.enabled = false;
                    break;
                case "Chair" when r.transform.parent?.name=="Keeper Goods":
                    Replace(r,"painted_wooden_chair_02",new(.47f,.9f,.47f));break;
                case "Keeper Wardrobe": Replace(r,"vintage_cabinet_01",new(1.18f,2.3f,.73f));break;
                case "Nightstand Body": Replace(r,"painted_wooden_cabinet",new(.54f,.70f,.5f));break;
                case "Cellar Storage Crate 1":case "Sea Chest":Replace(r,"wooden_crate_01",r.bounds.size);break;
                case "Cellar Storage Crate 2":case "Crate" when r.transform.parent?.name=="Keeper Goods":
                    Replace(r,"wooden_crate_02",r.bounds.size);break;
                case "Diesel Iron" when r.transform.parent?.name=="Diesel generator assembly":
                    Cover(r,"Metal063");break;
                case "CrankShaft" when r.transform.parent?.name=="EmergencyDynamo":
                    r.sharedMaterial=Finish("Metal063")[0];break;
                case "Lantern Glass" when r.transform.parent?.name=="Boat Shed Porch Hurricane Lantern":
                    Place("Lantern_01",transform,r.bounds.center,new(.24f,.56f,.21f),Quaternion.identity);break;
            }
        }

        void Cover(Material target,string key)
        {
            var source=Finish(key)[0];
            foreach(string prop in new[]{"_BaseMap","_BumpMap","_Mask"})
                if(target.HasProperty(prop)&&source.GetTexture(prop))target.SetTexture(prop,source.GetTexture(prop));
        }

        void Cover(MeshRenderer r,string key)
        {
            var old=r.sharedMaterial;
            if(!old.HasProperty("_BaseMap"))return;
            string id=key+old.GetEntityId().ToString();
            if(!variants.TryGetValue(id,out var mat))
            {
                mat=new Material(old){name=old.name,enableInstancing=true};
                Cover(mat,key);
                if(key=="Metal063" && mat.HasProperty("_Mapping"))mat.SetFloat("_Mapping",1);
                variants[id]=mat;
            }
            r.sharedMaterial=mat;
        }

        void Surface(MeshRenderer r)
        {
            string key=r.sharedMaterial.name switch
            {
                "Stone" when r.transform.parent?.name=="Tower"=>"rustic_stone_wall",
                "Walls" when !r.name.Contains("Corbel")=>"stone_wall",
                "Vault" when r.name.Contains("Cellar")||r.name.Contains("Corridor")=>"mossy_stone_wall",
                "Steps" when r.name.Contains("Treads") || r.name.Contains("Landing") || r.name.Contains("Floor")=>"old_wood_floor",
                "Steps"=>"Metal063",
                "Slate"=>"grey_roof_tiles",
                "Walkway" or "Pier"=>"wood_planks_grey",
                "Joinery"=>"wood_peeling_paint_weathered",
                "Posts" or "Beams"=>"weathered_brown_planks",
                "Metal" or "SaltIron"=>"Metal063",
                _=>null
            };
            if(key!=null) Cover(r,key);
            if(r.sharedMaterial.name!="Island" || !r.sharedMaterial.HasProperty("_Soil"))return;
            if(!variants.TryGetValue("Island",out var mat))
            {
                mat=new Material(r.sharedMaterial){name="Island"};
                variants["Island"]=mat;
                void Layer(string slot,string id)
                {
                    var src=Finish(id)[0];
                    mat.SetTexture(slot,src.GetTexture("_BaseMap"));
                    mat.SetTexture(slot+"N",src.GetTexture("_BumpMap"));
                    mat.SetTexture(slot+"M",src.GetTexture("_Mask"));
                }
                Layer("_Soil","rocky_trail");Layer("_Litter","forest_ground_04");
            }
            r.sharedMaterial=mat;
        }
    }
}
