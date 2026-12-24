#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    // Batch-only edit-mode fixture. No Play Mode events, rewards or disk saves.
    public static class WatchCourseValidation
    {
        public static void Run()
        {
            if (!Application.isBatchMode || Application.isPlaying)
                throw new InvalidOperationException("Use an isolated Editor batch session.");
            Require(GameOptionsData.Parse("{}").guidanceLevel == 0, "legacy settings default");
            for (int level=0; level<3; level++)
            {
                var options = new GameOptionsData { guidanceLevel = level };
                Require(GameOptionsData.Parse(JsonUtility.ToJson(options)).guidanceLevel == level, "settings round trip");
            }
            var input = Object.Instantiate(Resources.Load<InputActionAsset>("InputSystem_Actions"));
            try
            {
                var hint = input.FindAction("Player/ShowHint", true);
                Require(InputRebindManager.GetRebindEntries(input).Exists(row => row.actionName == hint.name),
                    "Show hint listed in Controls");
                hint.ApplyBindingOverride(0, "<Keyboard>/b");
                Require(hint.bindings[0].effectivePath == "<Keyboard>/b", "hint override");
            }
            finally { Object.DestroyImmediate(input); }

            int checkedBeats = 0;
            for (int act=1; act<=5; act++)
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                var story = Object.FindAnyObjectByType<StoryDirector>();
                var player = Object.FindAnyObjectByType<FirstPersonController>();
                Require(story && player, "campaign anchors");
                // Edit Mode skips Awake, where the controller normally resolves its movement profile.
                if (!player.Settings)
                {
                    var serialized = new UnityEditor.SerializedObject(player);
                    serialized.FindProperty("settings").objectReferenceValue =
                        Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                Require(player.Settings, "movement profile");
                var watch = new WatchCourse(player);
                var flags = new HashSet<string>();
                int count = act == 2 ? 7 : act == 3 ? 9 : 6;
                for (int row=1; row<=count; row++)
                {
                    story.RestoreCommitted(flags);
                    string id = $"A{act}-B{row:00}";
                    string expected = act == 3 && row >= 5 ? "A3-B09" : id;
                    var course = watch.Read();
                    Require(watch.Beat == expected && !watch.Done(expected), id + " cursor");
                    Require(!string.IsNullOrWhiteSpace(course.Task) && !string.IsNullOrWhiteSpace(course.Hint) &&
                        !string.IsNullOrWhiteSpace(course.Place), id + " copy");
                    var clue = watch.Clue(course);
                    Require(!string.IsNullOrWhiteSpace(clue), id + " first hint");
                    if (id is "A1-B04" or "A1-B05" or "A4-B01" or "A4-B04")
                        Require(clue != course.Hint && clue.Contains(course.Place), id + " clue before procedure");
                    Require(!course.Task.Contains("father",StringComparison.OrdinalIgnoreCase) &&
                        !clue.Contains("father",StringComparison.OrdinalIgnoreCase), id + " disclosure");
                    Debug.Log($"Watch validation {id} -> {expected} / {course.Task}");
                    flags.Add(id);
                    checkedBeats++;
                }
                story.RestoreCommitted(flags);
                Require(watch.Beat == null && watch.Read().Task == null, "clear completed act " + act);
            }
            Debug.Log($"Watch validation passed {checkedBeats} cursor states, five completions, settings and hint binding.");
        }

        static void Require(bool valid, string check)
        {
            if (!valid) throw new InvalidOperationException("Watch validation failed at " + check);
        }
    }
}
#endif
