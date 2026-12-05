// Editor-only fixture for a disposable project.
using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class LivingEnvironmentValidation
    {
        static string Layout()
        {
            var manifest = new StringBuilder();
            WorldRepairAudit.ForEachAct(act =>
            {
                var scene = SceneManager.GetActiveScene();
                var root = scene.GetRootGameObjects().Single(o => o.name == "Keeper Goods");
                var props = root.GetComponentsInChildren<MeshRenderer>();
                var material = AssetDatabase.LoadAssetAtPath<Material>(LivingEnvironmentAssets.DirectoryPath + "/Materials/KeeperGoods.mat");
                var goods = props.Where(r => r.sharedMaterial == material).OrderBy(r => r.name,StringComparer.Ordinal)
                    .ThenBy(r => r.transform.position.x).ToArray();
                Require(goods.Length == 19 && props.Length == 20, $"Act {act} renderers and material binding");
                Require(root.GetComponentsInChildren<MonoBehaviour>(true).Length == 0 &&
                    root.GetComponentsInChildren<Rigidbody>(true).Length == 0 &&
                    root.GetComponentsInChildren<Light>(true).Length == 0, $"Act {act} decorations and lighting");
                var collider = root.GetComponentsInChildren<Collider>().Single();
                Require(collider is BoxCollider && collider.name == "Chair", $"Act {act} collider budget");
                var bowl = root.transform.Find("VegetableStew").GetComponent<Renderer>().bounds;
                var table = GameObject.Find("Scarred Oak Tabletop").GetComponent<BoxCollider>().bounds;
                Require(Mathf.Abs(bowl.min.y-table.max.y)<.003f, $"Act {act} bowl rests on table");
                var meal = Object.FindAnyObjectByType<MealTable>();
                if (act == 1)
                    Require(meal && meal.GetComponent<BoxCollider>().bounds.Contains(bowl.center) && !meal.RequiresHold, "A1-B04 target contains the served bowl");
                var steam = GameObject.Find("Architecture Collision Overhaul").transform.Find("Meal Steam");
                Require(steam.gameObject.activeSelf==(act==1) && Vector2.Distance(new(steam.position.x,steam.position.z),new(bowl.center.x,bowl.center.z))<.012f, $"Act {act} steam and bowl alignment");
                var vapour = (Material)new SerializedObject(steam.GetComponent<SteamEmitter>()).FindProperty("steamMaterial").objectReferenceValue;
                Require(vapour && vapour.renderQueue == 3000 && vapour.GetTexture("_BaseMap") && vapour.GetFloat("_ZWrite") == 0f,
                    $"Act {act} steam uses the textured transparent production material");
                foreach (var r in goods)
                {
                    var filter = r.GetComponent<MeshFilter>();
                    Require(filter && filter.sharedMesh && r.enabled, $"Act {act} visible {r.name} mesh");
                    manifest.AppendLine($"{act} {r.name} {r.transform.position:F3} {r.transform.rotation:F3} {r.transform.lossyScale:F3} {filter.sharedMesh.GetIndexCount(0)}");
                }
                Debug.Log($"LIVING PASS {scene.name} {goods.Length} shared-material instances, one chair collider, {goods.Sum(r=> (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)} imported triangles; steam={steam.gameObject.activeSelf}");
            });
            return manifest.ToString();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        public static void Regenerate()
        {
            string authored = Layout();
            BuildFullGameScenes.Build();
            Require(authored == Layout(), "Complete scene builder changed the placement signature.");
            Debug.Log("LIVING PASS full campaign scene regeneration reproduces all authored prop transforms and meshes.");
            DesktopReleaseValidation.Run();
        }

        public static void Authored()
        {
            Layout();
            DesktopReleaseValidation.Run();
        }
    }
}
