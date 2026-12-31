using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    // Bind after deserialization, so rebuilt chapters and older scenes use the same visual anchors.
    public sealed partial class HarrowDressing : MonoBehaviour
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
            int act = scene.name is "Act1" or "Act2" or "Act3" or "Act4" or "Act5" ? scene.name[3] - '0' : 0;
            Shader.SetGlobalFloat("_HouseDecay", act switch { 1 => .14f, 2 => .32f, 3 => .49f, 4 => .74f, 5 => 1, _ => 0 });
            if (act == 0) return;
            var root = new GameObject("Harrow visual details");
            SceneManager.MoveGameObjectToScene(root, scene);
            var dressing = root.AddComponent<HarrowDressing>();
            dressing.Apply(scene);
            dressing.Inhabit(act);
            dressing.Haunt(act);
            dressing.Climb(act);
            dressing.Refit(act);
            dressing.Landscape(scene);
            dressing.Rise(act);
            NishiNight.Begin(root, act);
            LensShard.Begin(root, act);
            KeeperChoice.Begin(root, act);
        }

        Mesh lockerTrim, cabinetShell;
        readonly Dictionary<string, Mesh> built = new();

        Mesh Build(string id, System.Func<Mesh> make)
        {
            if (!built.TryGetValue(id, out var mesh)) built[id] = mesh = make();
            return mesh;
        }

        Material Tinted(string id, Material source, Color color, float smoothness, float metallic = 0)
        {
            if (variants.TryGetValue(id, out var mat)) return mat;
            mat = new Material(source) { name = id, enableInstancing = true };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            return variants[id] = mat;
        }

        static readonly Color[] Bindings =
        {
            new(.27f,.12f,.07f), new(.10f,.19f,.13f), new(.09f,.14f,.25f), new(.46f,.35f,.18f),
            new(.30f,.07f,.06f), new(.13f,.11f,.10f), new(.40f,.31f,.22f)
        };
        static readonly Color[] Labels =
        {
            new(.62f,.55f,.40f), new(.42f,.17f,.12f), new(.24f,.31f,.27f), new(.55f,.42f,.20f), new(.30f,.33f,.40f)
        };

        // Two editor passes each furnished the study. Hide the plainer copy that sits inside the finished one.
        static bool Duplicate(MeshRenderer r) => r.transform.parent?.name == "Study Open Chamber Furnishings" &&
            r.name is "Persian Study Rug" or "Mahogany Desk Top" or "Desk Pedestal Left" or "Desk Pedestal Right" or
                "Globe Base" or "Globe Sphere" or "Logbook Cover" or "Logbook Pages Left" or "Logbook Pages Right" or
                "Study Desk Lamp Base" or "Study Desk Lamp Chimney" or "Armchair Seat" or "Armchair Back";

        Material leather, paper;
        void Finer(MeshRenderer r)
        {
            if (!r.TryGetComponent<MeshFilter>(out var shape) || r.isPartOfStaticBatch || !shape.sharedMesh) return;
            string parent = r.transform.parent ? r.transform.parent.name : "";
            if (r.sharedMaterial.name == "Joinery" && shape.sharedMesh.name.StartsWith("Cube"))
            {
                var scale = r.transform.lossyScale;
                shape.sharedMesh = Build("door" + scale.ToString("F2"), () => HarrowJoinery.PlankDoor(scale));
                Cover(r, "weathered_brown_planks");
                r.sharedMaterial.SetFloat("_Mapping", 0);
                r.sharedMaterial.SetTextureScale("_BaseMap", Vector2.one);
            }
            else if (r.name.StartsWith("Provisions Can ") && shape.sharedMesh.name.StartsWith("Cylinder"))
            {
                var part = r.name[15..].Split('_');
                int n = int.Parse(part[0]) * 7 + int.Parse(part[1]) * 3;
                var size = r.bounds.size;
                float foot = r.bounds.min.y, tall = size.y * (.62f + .11f * (n % 4)), wide = size.x * (.86f + .09f * (n % 3));
                shape.sharedMesh = Build("tin", HarrowJoinery.Tin);
                var t = r.transform;
                var own = t.lossyScale;
                t.localScale = Vector3.Scale(t.localScale, new(wide / own.x, tall / own.y, wide / own.z));
                t.SetPositionAndRotation(new(t.position.x + ((n * 5) % 7 - 3) * .018f, foot + tall * .5f, t.position.z + ((n * 3) % 5 - 2) * .03f),
                    Quaternion.Euler(0, n * 47, 0));
                r.sharedMaterials = new[]
                {
                    Tinted("Tin plate", r.sharedMaterial, new(.42f,.41f,.38f), .46f, .7f),
                    Tinted("Tin label " + n % Labels.Length, Paper(r.sharedMaterial), Labels[n % Labels.Length], .16f)
                };
            }
            else if (r.name == "Courtyard slam door panel") Gate(r, shape);
            else if (r.name.StartsWith("Cottage Ground Foundation"))
                // Level with the plank floor above it, so the two surfaces flickered.
                r.transform.position += Vector3.down * .008f;
            else if (r.name == "crane-bed" && parent == "Hiding Spots")
                // Its lower metre hung through the study ceiling. The interaction collider is unchanged.
                shape.sharedMesh = Build("chest", HarrowJoinery.UpperHalf);
            else if (r.name == "Station Wall Clock" && shape.sharedMesh.name.StartsWith("Cylinder"))
            {
                shape.sharedMesh = Build("clock", HarrowJoinery.Clock);
                r.sharedMaterials = new[]
                {
                    Tinted("Clock dial", Paper(r.sharedMaterial), new(.80f,.76f,.66f), .4f),
                    Tinted("Clock ink", Paper(r.sharedMaterial), new(.07f,.065f,.06f), .45f)
                };
            }
            else if (r.sharedMaterial.name == "PolishedMahogany")
            {
                var mahogany = Tinted("Waxed mahogany", r.sharedMaterial, new(.62f,.40f,.29f), .42f);
                mahogany.SetTexture("_BaseMap", Finish("weathered_brown_planks")[0].GetTexture("_BaseMap"));
                r.sharedMaterial = mahogany;
            }
            else if (r.sharedMaterial.name == "Persian Carpet")
                r.sharedMaterial = Tinted("Worn Persian carpet", r.sharedMaterial, new(.42f,.38f,.36f), .06f);
            else if (r.name.StartsWith("Book S2_") && parent == "Floor 2 Interior Study Furnishings") Shelve(r, shape);
        }

        // Crane slams this leaf in the finale. It stood in the yard as a bare slab, so hang it in a gateway.
        void Gate(MeshRenderer r, MeshFilter shape)
        {
            var scale = r.transform.lossyScale;
            var box = r.bounds;
            shape.sharedMesh = Build("gate", () => HarrowJoinery.PlankDoor(scale));
            Cover(r, "weathered_brown_planks");
            r.sharedMaterial.SetFloat("_Mapping", 0);
            r.sharedMaterial.SetTextureScale("_BaseMap", Vector2.one);
            var frame = new GameObject("Yard gateway") { layer = r.gameObject.layer };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(frame, r.gameObject.scene);
            frame.transform.position = new(box.center.x, box.min.y, box.center.z);
            frame.AddComponent<MeshFilter>().sharedMesh = Build("gateway", () => HarrowJoinery.Gateway(scale.x, scale.y));
            frame.AddComponent<MeshRenderer>().sharedMaterial = r.sharedMaterial;
            for (int side = -1; side <= 1; side += 2)
            {
                var post = frame.AddComponent<BoxCollider>();
                post.center = new(side * (scale.x * .5f + .11f), scale.y * .5f, 0);
                post.size = new(.18f, scale.y, .22f);
            }
        }

        Material Paper(Material fallback)
        {
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (!paper && m.name == "Aged Parchment") paper = m;
            return paper ? paper : fallback;
        }

        float shelfEnd = float.NaN;
        void Shelve(MeshRenderer r, MeshFilter shape)
        {
            if (!leather)
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    if (m.name == "Weathered Leather") leather = m;
            int n = int.Parse(r.name[8..]);
            var box = r.bounds;
            if (float.IsNaN(shelfEnd)) shelfEnd = box.min.x;
            float thick = .038f + .013f * ((n * 7) % 5), tall = .215f + .021f * ((n * 11) % 5), deep = .17f + .012f * ((n * 3) % 4);
            if (n % 8 == 7) shelfEnd += .11f; // a gap where a volume was taken
            shape.sharedMesh = Build("book", HarrowJoinery.Book);
            var t = r.transform;
            var own = t.lossyScale;
            t.localScale = Vector3.Scale(t.localScale, new(thick / own.x, tall / own.y, deep / own.z));
            float lean = n % 8 == 6 ? -9 : ((n * 5) % 3 - 1) * .6f;
            if (lean < -5) shelfEnd += .018f;
            t.SetPositionAndRotation(new(shelfEnd + thick * .5f, box.min.y + tall * .5f, box.min.z + deep * .5f + ((n * 3) % 4) * .006f),
                Quaternion.Euler(0, 0, lean));
            shelfEnd += thick + .003f + (lean < -5 ? .02f : 0);
            var skin = leather ? leather : r.sharedMaterial;
            r.sharedMaterials = new[]
            {
                Tinted("Binding " + n % Bindings.Length, skin, Bindings[n % Bindings.Length] * 1.35f, .34f),
                Tinted("Page block", Paper(r.sharedMaterial), new(.72f,.66f,.52f), .1f)
            };
        }

        void OnDestroy()
        {
            if (lockerTrim) Destroy(lockerTrim);
            if (cabinetShell) Destroy(cabinetShell);
            foreach (var m in variants.Values) Destroy(m);
            foreach (var m in built.Values) Destroy(m);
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
                if(Duplicate(r)){r.enabled=false;continue;}
                Finer(r);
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

        Material Needles(string species, string spray)
        {
            if (variants.TryGetValue(spray, out var mat)) return mat;
            var source = Finish(species)[0];
            var picture = Resources.Load<Texture2D>(Bank + spray);
            if (!picture) return source;
            mat = new Material(source) { name = spray, enableInstancing = true };
            mat.SetTexture("_BaseMap", picture);
            mat.SetFloat("_Cutoff", .42f);
            mat.SetColor("_BaseColor", new Color(.80f, .74f, .84f));
            return variants[spray] = mat;
        }

        void Plant(MeshRenderer r)
        {
            var b=r.bounds;
            int seed=Mathf.Abs(Mathf.RoundToInt(b.center.x*73+b.center.z*31));
            if(r.name=="Pine needle crown" && r.transform.parent)
            {
                int kind=seed%3;
                string species=kind switch {0=>"pine_tree_01",1=>"fir_tree_01",_=>"pine_sapling_medium"};
                if(r.transform.parent.TryGetComponent<MeshFilter>(out var trunk) && Finish(species)[0])
                {
                    // Same trunk height as the tree the collider was made for.
                    var wood=Build("pine"+kind,()=>HarrowJoinery.Pine(kind,true,true));
                    float fit=trunk.sharedMesh.bounds.size.y/wood.bounds.size.y;
                    var skin=trunk.GetComponent<MeshRenderer>();
                    Cover(skin,species+"_bark");
                    var stem=new GameObject("Shore pine",typeof(MeshFilter),typeof(MeshRenderer));
                    stem.transform.SetParent(trunk.transform,false);
                    stem.transform.localScale=Vector3.one*fit;
                    stem.GetComponent<MeshFilter>().sharedMesh=wood;
                    stem.GetComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
                    skin.enabled=false;
                    var group=r.gameObject.AddComponent<LODGroup>();
                    Renderer[] Crown(bool near)
                    {
                        var part=new GameObject(near?"Crown":"Crown far",typeof(MeshFilter),typeof(MeshRenderer));
                        part.transform.SetParent(r.transform,false);
                        part.transform.localScale=Vector3.one*fit;
                        part.GetComponent<MeshFilter>().sharedMesh=Build("crown"+kind+near,()=>HarrowJoinery.Pine(kind,false,near));
                        var leaf=part.GetComponent<MeshRenderer>();
                        leaf.sharedMaterial=Needles(species,kind==1?"FirSpray":"PineSpray");
                        return new Renderer[]{leaf};
                    }
                    group.SetLODs(new[]{new LOD(.22f,Crown(true)),new LOD(cullThreshold,Crown(false))});
                    group.RecalculateBounds();
                    r.enabled=false;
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
                "Steps" when r.name.Contains("Tread") || r.name.Contains("Landing") || r.name.Contains("Floor")=>"old_wood_floor",
                "Steps"=>"Metal063",
                "Slate"=>"grey_roof_tiles",
                "Walkway" or "Pier"=>"wood_planks_grey",
                // Sawn end grain read as stacked bricks on anything upright. Grey driftwood runs with the post.
                "Posts" when r.bounds.size.y>Mathf.Max(r.bounds.size.x,r.bounds.size.z)=>"wood_planks_grey",
                "Posts" or "Beams"=>"weathered_brown_planks",
                "Metal" or "SaltIron"=>"Metal063",
                _=>null
            };
            if(key!=null) Cover(r,key);
            // Bare metal mirrored the open sky inside the closed tower. Painted iron does not.
            if(key=="Metal063" && r.sharedMaterial.name=="Steps" && r.sharedMaterial.HasProperty("_Mask"))
                r.sharedMaterial.SetTexture("_Mask",Finish("old_wood_floor")[0].GetTexture("_Mask"));
            if(r.sharedMaterial.name=="Court" && r.sharedMaterial.HasProperty("_BaseColor"))
            {
                // Pale slabs read as snow under the moon. Trodden gravel over the same mapping does not.
                Cover(r,"rocky_trail");
                r.sharedMaterial.SetColor("_BaseColor",new(.46f,.425f,.31f));
                r.sharedMaterial.SetTextureScale("_BaseMap",Vector2.one*.55f);
                return;
            }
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
