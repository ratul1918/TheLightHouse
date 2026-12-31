using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse.Editor
{
    /// <summary>Puts the keeper's page about the callers in Act II, with the reader it needs, and writes the table of calls.</summary>
    public static class NishiPlacement
    {
        const string Act2 = "Assets/_Project/Scenes/Act2.unity", Table = "Assets/_Project/Resources/NishiCalls.asset", Voice = "Assets/_Project/Resources/Audio/NISHI_CALL.wav";

        [MenuItem("TheLightHouse/Story/Place the Caller's Page")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var page = BuildAct4Scene.Page("the-caller", "Those Who Call",
                "They have my name now. They stand off in the dark and say it once, then once more, in whatever voice I miss the most. " +
                "Then nothing. They cannot say it a third time. I have counted it every winter.\n\n" +
                "Do not answer the first. Do not answer the second. Only the living call three times.", "", false);
            var calls = AssetDatabase.LoadAssetAtPath<NishiSettings>(Table);
            if (!calls)
            {
                calls = ScriptableObject.CreateInstance<NishiSettings>();
                AssetDatabase.CreateAsset(calls, Table);
                calls.calls = new NishiSettings.Entry[]
                {
                    new() { act = 2, afterBeat = "A2-B03", delay = 14 },
                    new() { act = 3, afterBeat = "A3-B03", delay = 5 },
                    new() { act = 3, afterBeat = "A3-B04", afterTurns = 2, delay = 1, realPerson = true },
                    new() { act = 4, afterBeat = "A4-B03", delay = 12 },
                    new() { act = 5, afterBeat = "A5-B01", delay = 9 },
                    new() { act = 5, afterBeat = "A5-B03", delay = 4 }
                };
            }
            calls.falseVoice = AssetDatabase.LoadAssetAtPath<AudioClip>(Voice);
            EditorUtility.SetDirty(calls);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(Act2);
            if (Object.FindAnyObjectByType<LogbookJournal>(FindObjectsInactive.Include)) { Debug.Log("The page is already placed."); return; }
            var player = GameObject.Find("Player");
            var canvas = GameObject.Find("Debug Canvas").transform;
            var panel = BuildAct4Scene.Panel("Logbook Reader", canvas, new(.15f, .12f), new(.85f, .88f));
            var title = BuildAct4Scene.Text("Reader Title", panel.transform, new(.08f, .82f), new(.92f, .96f), 32, TextAnchor.MiddleCenter);
            var body = BuildAct4Scene.Text("Reader Body", panel.transform, new(.08f, .1f), new(.92f, .82f), 24, TextAnchor.UpperLeft);
            var reader = canvas.gameObject.AddComponent<LogbookReaderUI>();
            BuildAct4Scene.Set(reader, "panel", panel);
            BuildAct4Scene.Set(reader, "titleLabel", title);
            BuildAct4Scene.Set(reader, "bodyLabel", body);
            BuildAct4Scene.Set(reader, "inputActions", AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Resources/InputSystem_Actions.inputactions"));
            BuildAct4Scene.Set(reader, "player", player.GetComponent<FirstPersonController>());
            BuildAct4Scene.Set(reader, "health", player.GetComponent<PlayerHealthState>());
            BuildAct4Scene.Set(reader, "interactor", player.GetComponent<Interactor>());
            BuildAct4Scene.Set(reader, "settings", AssetDatabase.LoadAssetAtPath<ActFourSettings>("Assets/_Project/Settings/ActFourSettings.asset"));
            panel.SetActive(false);
            var journal = player.AddComponent<LogbookJournal>();
            BuildAct4Scene.Set(journal, "reader", reader);
            BuildAct4Scene.SetArray(journal, "allPages", new[] { page });
            var table = GameObject.Find("Scarred Oak Tabletop").GetComponent<Renderer>().bounds;
            BuildAct4Scene.PlacePage("The caller's page", new(table.center.x, table.max.y + .05f, table.center.z), page, journal);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
