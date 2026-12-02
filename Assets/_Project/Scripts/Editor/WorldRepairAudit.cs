using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class WorldRepairAudit
    {
        internal const string ReportDirectory = "docs/final-qa/repair";
        internal const string SceneDirectory = "Assets/_Project/Scenes";

        [MenuItem("TheLightHouse/QA/Capture World Inventory")]
        public static void CaptureBaseline()
        {
            var report = new StringBuilder("# Baseline world inventory\n");
            Directory.CreateDirectory(ReportDirectory);
            using var overlaps = File.CreateText(Path.Combine(ReportDirectory, "collider-overlaps.tsv"));
            overlaps.WriteLine("Act\tCollider A\tCollider B\tBounds intersection (m)\tConfirmed penetration (m)");
            ForEachAct(act =>
            {
                var colliders = Find<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy).ToArray();
                var rooms = Find<RoomTrigger>();
                var interactables = Find<MonoBehaviour>().Where(b => b is IInteractable).ToArray();
                var doors = interactables.Where(b => b is Door || b is LockedRoomDoor || b is HiddenCellarRoom).ToArray();
                var passages = Find<Transform>().Where(t =>
                    t.name.Contains("gate", StringComparison.OrdinalIgnoreCase) ||
                    t.name.Contains("door", StringComparison.OrdinalIgnoreCase))
                    .Where(t => t.GetComponent<Collider>() || t.name.EndsWith("Gate", StringComparison.OrdinalIgnoreCase)).ToArray();
                var stairs = colliders.Where(c => c.name.Contains("ramp", StringComparison.OrdinalIgnoreCase) ||
                    c.name.Contains("stair", StringComparison.OrdinalIgnoreCase)).ToArray();
                report.AppendLine($"\n## Act {act}\n\n{ArchitectureTraversalValidation.Inspect().Split('\n')[0]}");
                report.AppendLine("\n### Doors and gates\n\n| Object | Position | World size | Parent | Local leaf offset | Lock | Key |\n|---|---|---|---|---|---|---|");
                foreach (var door in doors)
                {
                    var properties = new SerializedObject(door);
                    var leaf = door.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger);
                    var bounds = leaf ? leaf.bounds : new Bounds(door.transform.position, Vector3.zero);
                    string locked = door is LockedRoomDoor ? "true" : properties.FindProperty("locked")?.boolValue.ToString() ?? "story";
                    report.AppendLine($"| {door.name} | {Vector(door.transform.position)} | {Vector(bounds.size)} | {door.transform.parent?.name} | {Vector(door.transform.InverseTransformPoint(bounds.center))} | {locked} | {properties.FindProperty("keyId")?.stringValue} |");
                }
                foreach (var opening in passages.Where(t => !doors.Any(d => t.IsChildOf(d.transform))))
                {
                    var collider = opening.GetComponent<Collider>();
                    report.AppendLine($"| {opening.name} | {Vector(opening.position)} | {Vector(collider ? collider.bounds.size : Vector3.zero)} | {opening.parent?.name} | | | |");
                }

                report.AppendLine("\n### Room volumes\n\n| ID | Floor | Bounds center and size | Object | Nearby doors, windows and hiding spots |\n|---|---|---|---|---|");
                var windows = Find<Transform>().Where(t => t.CompareTag("Window")).ToArray();
                foreach (var room in rooms)
                {
                    var b = room.GetComponent<BoxCollider>().bounds;
                    var area = b;
                    area.Expand(1f);
                    var features = doors.Select(d => d.transform).Concat(windows).Concat(Find<HidingSpot>().Select(h => h.transform))
                        .Where(t => area.Contains(t.position)).Select(t => t.name);
                    report.AppendLine($"| {room.RoomId} | {new SerializedObject(room).FindProperty("floorLevel").intValue} | {Vector(b.center)}, {Vector(b.size)} | {PathOf(room.transform)} | {string.Join(", ", features)} |");
                }

                report.AppendLine("\n### Stair and ramp colliders\n");
                foreach (var stair in stairs)
                    report.AppendLine($"- {PathOf(stair.transform)}, {stair.GetType().Name}, center {Vector(stair.bounds.center)}, world bounds {Vector(stair.bounds.size)}");

                report.AppendLine("\n### Interactables, pickups and triggers\n");
                foreach (var item in interactables)
                    report.AppendLine($"- {PathOf(item.transform)}, {item.GetType().Name}, {Vector(item.transform.position)}");
                foreach (var trigger in Find<Collider>().Where(c => c.isTrigger))
                    report.AppendLine($"- {PathOf(trigger.transform)}, {trigger.GetType().Name} trigger, {Vector(trigger.bounds.center)}, size {Vector(trigger.bounds.size)}");

                report.AppendLine($"\nIntersecting solid collider bounds: {WriteOverlaps(act, colliders, overlaps)}. See [collider-overlaps.tsv](collider-overlaps.tsv). Bounds-only candidates include intentional joints and concave meshes.");
                File.WriteAllText(Path.Combine(ReportDirectory, "inventory.md"), report.ToString());

            });
        }


        [MenuItem("TheLightHouse/QA/Capture Repaired Routes")]
        public static void CaptureRepairedRoutes()
        {
            var names = new HashSet<string> { "dock-approach", "courtyard", "entry-vestibule", "tower-stair-spiral",
                "dining-table-meal", "cellar-arched-portal", "cellar-stair-descent", "lantern-balcony-catwalk" };
            ForEachAct(act =>
            {
                if (act != 1 && act != 4 && act != 5) return;
                string directory = Path.Combine(ReportDirectory, "after", $"Act{act}");
                foreach (var shot in LevelPreviewCapture.GetCurrentShots().Where(shot =>
                    names.Contains(shot.Name) || (act >= 4 && shot.Name == "hidden-radio-room")))
                    LevelPreviewCapture.CaptureShot(shot, 640, 360, directory, shadows: false);
            });
        }

        public static void CaptureBaselinePhotos(int requestedAct)
        {
            ForEachAct(act =>
            {
                if (act != requestedAct) return;
                var doors = Find<MonoBehaviour>().Where(b => b is Door || b is LockedRoomDoor || b is HiddenCellarRoom).ToArray();
                var stairs = Find<Collider>().Where(c => c.enabled && c.gameObject.activeInHierarchy &&
                    c.name.Contains("ramp", StringComparison.OrdinalIgnoreCase)).ToArray();
                CaptureAct(act, doors, Find<RoomTrigger>(), stairs);
            });
        }

        private static void CaptureAct(int act, MonoBehaviour[] doors, RoomTrigger[] rooms, Collider[] stairs)
        {
            string directory = Path.Combine(ReportDirectory, "baseline", $"Act{act}");
            int shot = 0;
            void Capture(string name, Vector3 eye, Vector3 target)
            {
                string safeName = string.Concat(name.Select(c => char.IsLetterOrDigit(c) ? c : '-'));
                LevelPreviewCapture.CaptureShot(new($"{++shot:D2}-{safeName}", eye, target), 480, 270, directory);
            }

            foreach (var door in doors.Where(d => d.isActiveAndEnabled))
            {
                var leaf = door.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger);
                if (!leaf) continue;
                Vector3 target = leaf.bounds.center;
                Vector3 eye = target + door.transform.forward * 1.6f;
                eye.y = leaf.bounds.min.y + 1.62f;
                Capture(door.name, eye, target);
            }
            foreach (var room in rooms.Where(r => r.isActiveAndEnabled))
            {
                var b = room.GetComponent<BoxCollider>().bounds;
                Vector3 eye = b.center + Vector3.back * (b.extents.z + .5f);
                eye.y = b.min.y + 1.62f;
                Capture(room.RoomId, eye, b.center);
            }
            foreach (var stair in stairs.Where(c => c.name.Contains("ramp", StringComparison.OrdinalIgnoreCase)))
            {
                var b = stair.bounds;
                var eye = new Vector3(b.center.x, b.min.y + 1.62f, b.min.z - .5f);
                Capture(stair.name, eye, b.center);
            }
        }

        internal static T[] Find<T>() where T : Component =>
            UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(item => PathOf(item.transform), StringComparer.Ordinal).ToArray();

        internal static void ForEachAct(Action<int> run)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run world repair checks in Edit Mode.");
            if (Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
                .Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save current scenes before running world repair checks.");

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                for (int act = 1; act <= 5; act++)
                {
                    EditorSceneManager.OpenScene($"{SceneDirectory}/Act{act}.unity");
                    Physics.SyncTransforms();
                    run(act);
                }
            }
            finally
            {
                if (setup.Any(scene => scene.isActive && scene.isLoaded && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        internal static string PathOf(Transform value) =>
            value.parent ? $"{PathOf(value.parent)}/{value.name}" : value.name;

        internal static string Vector(Vector3 value) => value.ToString("F2");

        private static int WriteOverlaps(int act, Collider[] colliders, TextWriter output)
        {
            var sorted = colliders.Select(c => (collider: c, bounds: c.bounds)).OrderBy(c => c.bounds.min.x).ToArray();
            int count = 0;
            const float tolerance = .025f;
            for (int i = 0; i < sorted.Length; i++)
            {
                var a = sorted[i];
                for (int j = i + 1; j < sorted.Length && sorted[j].bounds.min.x < a.bounds.max.x - tolerance; j++)
                {
                    var b = sorted[j];
                    Vector3 overlap = Vector3.Min(a.bounds.max, b.bounds.max) - Vector3.Max(a.bounds.min, b.bounds.min);
                    if (overlap.y <= tolerance || overlap.z <= tolerance || overlap.x <= tolerance)
                        continue;
                    bool penetrates = Physics.ComputePenetration(a.collider, a.collider.transform.position, a.collider.transform.rotation,
                        b.collider, b.collider.transform.position, b.collider.transform.rotation, out _, out float depth);
                    output.WriteLine($"{act}\t{PathOf(a.collider.transform)}\t{PathOf(b.collider.transform)}\t{Vector(overlap)}\t{(penetrates ? depth.ToString("F3") : "")}");
                    count++;
                }
            }
            return count;
        }
    }
}
