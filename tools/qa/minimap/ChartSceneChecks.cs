// Editor-only fixture for a disposable QA project.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse.Editor
{
    public static class ChartSceneChecks
    {
        static void Check(bool condition,string label)
        {
            if(!condition)throw new InvalidOperationException(label);
            Debug.Log("CHART EDIT PASS "+label);
        }
        public static void Run()
        {
            if(!PlayerSettings.productName.Contains("QA"))throw new InvalidOperationException("Use an isolated project and profile");
            var atlas=JsonUtility.FromJson<IslandChartData>(Resources.Load<TextAsset>("Charts/atlas").text);
            var secret=atlas.rooms.Single(r=>r.id=="hidden-room");
            var masked=System.IO.File.ReadAllBytes("Assets/_Project/Resources/Charts/floor1.png");
            var explored=System.IO.File.ReadAllBytes("Assets/_Project/Resources/Charts/cellar-explored.png");
            Check(!masked.SequenceEqual(explored) && atlas.layers[1].Project(secret.bounds.center).y<=1,"discovery changes the concealed cellar artwork inside chart bounds");
            Check(atlas.layers[6].elevation>atlas.layers[4].elevation && atlas.layers[7].elevation<atlas.layers[5].elevation,"spiral sheets follow physical heights");
            for(int i=1;i<=5;i++)
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{i}.unity");
                var player=UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
                var input=(InputActionAsset)new SerializedObject(player).FindProperty("inputActions").objectReferenceValue;
                Check(input.FindAction("Player/Map").bindings[0].effectivePath=="<Keyboard>/m" &&
                    UnityEngine.Object.FindAnyObjectByType<HudRoot>() && UnityEngine.Object.FindAnyObjectByType<StoryDirector>(), $"Act {i} gameplay HUD, input and objective authority");
                foreach(var room in UnityEngine.Object.FindObjectsByType<RoomTrigger>())
                {
                    var r=atlas.rooms.FirstOrDefault(x=>x.id==room.RoomId); if(r==null)continue;
                    var b=room.GetComponent<BoxCollider>().bounds;
                    Check((r.bounds.center-b.center).sqrMagnitude<.1f,$"Act {i} {r.id} chart surveyed at real room");
                }
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act1.unity");
            LighthouseLayoutBuilder.RebuildHudInCurrentScene();
            Check(UnityEngine.Object.FindObjectsByType<HudRoot>().Length==1,"rebuilt Act 1 HUD retains a single chart owner");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var saves=SaveSystemHardeningTest.RunAllTests();
            Check(saves.AllPassed,"existing save hardening suite");
            System.IO.Directory.CreateDirectory(WorldRepairAudit.ReportDirectory);
            RoomCheck.RunReport("minimap-room-routes.md",false);
            MovementCheck.RunReport("minimap-movement.md");
            Debug.Log("CHART EDIT SUITES COMPLETE");
        }
    }
}
