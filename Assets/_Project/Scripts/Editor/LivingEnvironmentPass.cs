using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class LivingEnvironmentPass
    {
        const string RootName = "Keeper Goods";
        const string LegacyMeal = "Architecture Collision Overhaul/";

        [MenuItem("TheLightHouse/Environment/Dress Keeper Living Spaces")]
        public static void ApplyAll()
        {
            WorldRepairAudit.ForEachAct(act =>
            {
                var previous = GameObject.Find(RootName);
                if (previous) Object.DestroyImmediate(previous);
                var root = new GameObject(RootName).transform;
                DressMeal(root, act);
                DressRooms(root);
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            });
        }

        static void DressMeal(Transform root, int act)
        {
            var table = Required("Scarred Oak Tabletop");
            Vector3 surface = table.GetComponent<BoxCollider>().bounds.center;
            surface.y = table.GetComponent<BoxCollider>().bounds.max.y;
            var bowl = surface + new Vector3(.09f, 0f, .24f);
            Place(root, "VegetableStew", bowl, 21);
            Place(root, "BreadPlate", surface + new Vector3(-.21f, 0f, .10f), -24);
            Place(root, "EnamelMug", surface + new Vector3(.29f, 0f, -.015f), 125);
            Place(root, "Kettle", surface + new Vector3(-.25f, 0f, -.39f), 31);
            foreach (string name in new[] { "Breadboard", "Bread Loaf", "Ceramic Stew Bowl", "Stew Surface Lit", "Ceramic Cup", "Cup Tea" })
                Required(LegacyMeal + name).GetComponent<MeshRenderer>().enabled = false;

            // The spoon is two existing pieces. Keep their relative angle and rest both on the tabletop.
            Required(LegacyMeal + "Pewter Spoon Handle").transform.position = bowl + new Vector3(.153f,.006f,.07f);
            Required(LegacyMeal + "Pewter Spoon Head").transform.position = bowl + new Vector3(.093f,.007f,-.01f);
            var steam = Required("Architecture Collision Overhaul").transform.Find("Meal Steam");
            if (!steam) throw new InvalidOperationException("The authored meal steam is missing.");
            steam.position = bowl + Vector3.up * .091f;
            steam.rotation = Quaternion.Euler(-90, 0, 0);
            steam.gameObject.SetActive(act == 1);
            var vapour = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Level/Particle.mat");
            if (!vapour) throw new InvalidOperationException("Missing shared kitchen vapour material.");
            foreach (var emitter in Object.FindObjectsByType<SteamEmitter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var settings = new SerializedObject(emitter);
                settings.FindProperty("steamMaterial").objectReferenceValue = vapour;
                if (emitter.transform == steam)
                {
                    settings.FindProperty("startLifetime").floatValue = .95f;
                    settings.FindProperty("startSpeed").floatValue = .14f;
                    settings.FindProperty("startSize").floatValue = .055f;
                }
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            var chair = Place(root, "Chair", surface + new Vector3(-.87f,-surface.y,-.29f), 90);
            var seat = chair.AddComponent<BoxCollider>();
            seat.center = new Vector3(0,.235f,0);
            seat.size = new Vector3(.42f,.47f,.42f);
        }

        static void DressRooms(Transform root)
        {
            var stove = Required("Stove Cooktop").GetComponent<BoxCollider>().bounds;
            Place(root, "FryingPan", new Vector3(stove.center.x,stove.max.y + .03f,stove.center.z + .20f), 90);
            Place(root, "CookingPot", new Vector3(stove.center.x -.18f,stove.max.y + .03f,stove.center.z -.22f), 12);
            var pantry = Required("Pantry Shelf 2");
            Place(root, "PreserveJar", pantry.transform.TransformPoint(new Vector3(.245f,.5f,.17f)), 18);
            var mattress = Required("Bed Mattress").transform;
            var bed = Place(root, "Bed", mattress.position - Vector3.up * .38f, mattress.eulerAngles.y + 90);
            bed.transform.localScale = new Vector3(.96f, 1f, 1.25f);
            foreach (string part in new[] { "Bed Mattress", "Bed Pillow", "Bed Headboard", "Bed Footboard", "Patchwork Quilt" })
                mattress.parent.Find(part).GetComponent<MeshRenderer>().enabled = false;
            var chest = Required("Sea Chest");
            var top = chest.transform.TransformPoint(new Vector3(0,.5f,0));
            Place(root, "FoldedBlanket", top + chest.transform.right * .18f, chest.transform.eulerAngles.y);
            Place(root, "MedicineBottle", top - chest.transform.right * .36f, 40);
            Place(root, "BandageRoll", top - chest.transform.right * .24f, 76);

            var reserve = Required("cellar-coal-bin").GetComponent<Renderer>().bounds;
            Place(root, "BurlapSack", new Vector3(reserve.center.x,reserve.max.y,reserve.center.z), 28);
            var shedCrate = Required("Storage Crate 1");
            var size = shedCrate.transform.lossyScale;
            var basePoint = shedCrate.transform.TransformPoint(new Vector3(0,-.5f,0));
            var replacement = Place(root, "Crate", basePoint, shedCrate.transform.eulerAngles.y);
            replacement.transform.localScale = new Vector3(size.x/.63f,size.y/.48f,size.z/.49f);
            shedCrate.GetComponent<MeshRenderer>().enabled = false;
            Place(root, "CoiledRope", shedCrate.transform.TransformPoint(new Vector3(-.12f,.5f,0)), 32);

            // The service shelf sits on the east face of the utility tool board, above the walking surface.
            var board = Required("Wall Tool Board");
            var wood = Required("Sea Chest").GetComponent<MeshRenderer>().sharedMaterial;
            var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledge.name = "Tool board ledge";
            ledge.transform.SetParent(root, false);
            ledge.transform.position = board.transform.position + new Vector3(.19f,-.57f,0);
            ledge.transform.localScale = new Vector3(.32f,.045f,.92f);
            Object.DestroyImmediate(ledge.GetComponent<Collider>());
            ledge.GetComponent<MeshRenderer>().sharedMaterial = wood;
            GameObjectUtility.SetStaticEditorFlags(ledge, StaticEditorFlags.BatchingStatic);
            var shelf = ledge.transform.position + Vector3.up * .0225f;
            Place(root, "Toolbox", shelf + new Vector3(0,0,-.20f), 90);
            Place(root, "Wrench", shelf + new Vector3(.063f,0,.15f), 86);
            Place(root, "Gear", shelf + new Vector3(-.02f,0,.34f), -8);

            // Keep the established dock barrels and ferry landing. One coil sits on an existing barrel lid.
            var barrel = Required("Dock Maritime Barrel 1");
            var renderers = barrel.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var coil = Place(root, "CoiledRope", new Vector3(bounds.center.x,bounds.max.y,bounds.center.z), -27);
            coil.transform.localScale = Vector3.one * .72f;
        }

        static GameObject Required(string name) => GameObject.Find(name) ??
            throw new InvalidOperationException($"Living environment needs the authored {name}.");

        static GameObject Place(Transform root, string name, Vector3 position, float yaw)
        {
            string path = $"{LivingEnvironmentAssets.DirectoryPath}/Prefabs/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException($"Missing keeper goods prefab {path}.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            return instance;
        }
    }
}
