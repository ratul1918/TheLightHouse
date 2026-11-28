using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class RoomCheck
    {
        private static readonly string[] RequiredRooms = { "dock", "cliff-path", "courtyard", "boat-shed", "shoreline",
            "entry-hall", "keeper-room", "kitchen-pantry", "storeroom", "generator-room", "vestibule", "arrival-hall",
            "tower-landing", "bedroom-library", "upper-landing", "crane-room", "lantern-room", "gallery", "cellar-stair", "cellar" };
        private static readonly HashSet<string> OpenAreas = new() { "dock", "cliff-path", "courtyard", "shoreline", "gallery", "cellar-stair", "tower-landing", "upper-landing" };

        [MenuItem("TheLightHouse/QA/Check Rooms")]
        public static void Run() => RunReport("rooms.md", true);

        public static void RunReport(string filename, bool capturePlans = false)
        {
            var report = new StringBuilder("# Room check\n\n");
            int total = 0;
            WorldRepairAudit.ForEachAct(act =>
            {
                var rooms = WorldRepairAudit.Find<RoomTrigger>().Where(room => room.isActiveAndEnabled).ToArray();
                var features = WorldRepairAudit.Find<MonoBehaviour>()
                    .Where(b => b.isActiveAndEnabled && b is IInteractable).ToArray();
                var issues = new List<string>();
                report.AppendLine($"## Act {act}\n\n");
                foreach (string id in RequiredRooms.Concat(act >= 4 ? new[] { "hidden-room" } : Array.Empty<string>()))
                    if (!rooms.Any(room => room.RoomId == id)) issues.Add($"Room trigger missing for {id}.");
                foreach (var duplicates in rooms.GroupBy(room => room.RoomId).Where(g => g.Count() > 1))
                    issues.Add($"Duplicate room ID {duplicates.Key}.");

                var dock = rooms.FirstOrDefault(room => room.RoomId == "dock");
                Vector3 dockFeet = dock ? Floor(dock.GetComponent<BoxCollider>().bounds) : default;
                bool validDock = dock && NavMesh.SamplePosition(dockFeet, out _, 1.4f, NavMesh.AllAreas);
                report.AppendLine("| Room | Floor samples | Overhead samples | Features | Path from dock |\n|---|---:|---:|---|---|");

                foreach (var room in rooms)
                {
                    var volume = room.GetComponent<BoxCollider>();
                    if (!volume.enabled || !volume.isTrigger)
                    {
                        issues.Add($"{room.RoomId} is missing an enabled trigger collider.");
                        continue;
                    }
                    var bounds = volume.bounds;
                    var interior = features.Where(item => bounds.Contains(item.transform.position)).Select(item => item.name).Distinct();
                    int floors = 0, ceilings = 0;
                    float overheadReach = bounds.extents.y + (room.RoomId == "cellar" ? 2.4f : .65f);
                    for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        var position = bounds.center + new Vector3(bounds.extents.x * x * .72f, 0, bounds.extents.z * z * .72f);
                        if (Physics.Raycast(position, Vector3.down, bounds.extents.y + .42f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) floors++;
                        if (Physics.Raycast(position, Vector3.up, overheadReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) ceilings++;
                    }
                    if (!OpenAreas.Contains(room.RoomId) && floors < 7) issues.Add($"{room.RoomId}: floor hits {floors}/9.");
                    if (!OpenAreas.Contains(room.RoomId) && ceilings < 7) issues.Add($"{room.RoomId}: overhead hits {ceilings}/9.");

                    bool connected = validDock && Connected(dockFeet, bounds);
                    if (!connected) issues.Add($"{room.RoomId}: no complete sampled route from dock.");
                    report.AppendLine($"| {room.RoomId} | {floors}/9 | {ceilings}/9 | {string.Join(", ", interior)} | {(connected ? "Complete" : "Unavailable")} |");
                }

                for (int i = 0; i < rooms.Length; i++)
                for (int j = i + 1; j < rooms.Length; j++)
                {
                    Bounds a = rooms[i].GetComponent<BoxCollider>().bounds;
                    Bounds b = rooms[j].GetComponent<BoxCollider>().bounds;
                    var overlap = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min);
                    if (overlap.x > .15f && overlap.y > .15f && overlap.z > .15f)
                        issues.Add($"Volumes overlap: {rooms[i].RoomId}, {rooms[j].RoomId} ({WorldRepairAudit.Vector(overlap)} m).");
                }

                var spots = WorldRepairAudit.Find<HidingSpot>().Where(s => s.isActiveAndEnabled).ToArray();
                if (spots.Length < 8) issues.Add($"Only {spots.Length} active hiding spots.");
                foreach (var spot in spots)
                {
                    Vector3 location = spot.Pose.position;
                    if (!rooms.Any(room => room.GetComponent<BoxCollider>().bounds.Contains(location)))
                        issues.Add($"Hiding pose outside room volumes: {spot.Id} at {WorldRepairAudit.Vector(location)}.");
                }

                total += issues.Count;
                report.AppendLine($"\n**Issues:** {issues.Count}.\n");
                foreach (string issue in issues) report.AppendLine($"- {issue}");
                report.AppendLine();
                if (capturePlans) RoomPlanCapture.Capture(act, rooms);
            });

            report.AppendLine($"**Total issues:** {total}.\n\nThe room graph uses sampled NavMesh paths. Floor and overhead grids check the authored volumes and do not classify intentional windows or open stairs as wall leaks.");
            File.WriteAllText(Path.Combine(WorldRepairAudit.ReportDirectory, filename), report.ToString());
        }

        private static Vector3 Floor(Bounds room)
        {
            return Physics.Raycast(room.center, Vector3.down, out var hit, room.extents.y + .6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point : new Vector3(room.center.x, room.min.y, room.center.z);
        }

        private static bool Connected(Vector3 origin, Bounds room)
        {
            const float tolerance = 1.4f;
            if (!NavMesh.SamplePosition(origin, out var a, tolerance, NavMesh.AllAreas) ||
                Mathf.Abs(a.position.y - origin.y) > .5f) return false;
            var path = new NavMeshPath();
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                var target = new Vector3(room.center.x + room.extents.x * x * .65f,
                    room.min.y + .18f, room.center.z + room.extents.z * z * .65f);
                if (!NavMesh.SamplePosition(target, out var b, .72f, NavMesh.AllAreas) ||
                    Mathf.Abs(b.position.y - target.y) > .55f) continue;
                if (NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete) return true;
            }
            return false;
        }
    }

    internal static class RoomPlanCapture
    {
        private const int PlanLayer = 31;

        internal static void Capture(int act, RoomTrigger[] rooms)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var roomMaterial = new Material(shader) { color = new Color(.18f, .32f, .43f) };
            var doorMaterial = new Material(shader) { color = new Color(.95f, .59f, .25f) };
            try
            {
                foreach (var level in rooms.GroupBy(room => new SerializedObject(room).FindProperty("floorLevel").intValue))
                {
                    var items = level.Select(room => (room.RoomId, bounds: room.GetComponent<BoxCollider>().bounds)).ToArray();
                    var doors = WorldRepairAudit.Find<Door>().Where(d => d.isActiveAndEnabled && items.Any(item =>
                    {
                        var bounds = item.bounds;
                        bounds.Expand(.9f);
                        return bounds.Contains(d.transform.position + Vector3.up * .4f);
                    })).ToArray();
                    var map = new Bounds(items[0].bounds.center, Vector3.zero);
                    foreach (var item in items) map.Encapsulate(item.bounds);
                    var drawings = new List<GameObject>();
                    try
                    {
                        void Mark(Vector3 position, Vector3 size, Material material)
                        {
                            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            drawings.Add(marker);
                            marker.layer = PlanLayer;
                            marker.transform.position = position;
                            marker.transform.localScale = size;
                            marker.GetComponent<Renderer>().sharedMaterial = material;
                        }

                        foreach (var item in items)
                        {
                            var position = new Vector3(item.bounds.center.x, 100f, item.bounds.center.z);
                            Mark(position, new Vector3(item.bounds.size.x, .06f, item.bounds.size.z), roomMaterial);
                            var label = new GameObject(item.RoomId, typeof(TextMesh));
                            drawings.Add(label);
                            label.layer = PlanLayer;
                            label.transform.SetPositionAndRotation(position + Vector3.up * .09f, Quaternion.Euler(90f, 0f, 0f));
                            var text = label.GetComponent<TextMesh>();
                            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                            label.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
                            text.text = item.RoomId;
                            text.anchor = TextAnchor.MiddleCenter;
                            text.alignment = TextAlignment.Center;
                            text.characterSize = Mathf.Max(.08f, map.extents.z / 125f);
                            text.fontSize = 48;
                            text.color = Color.white;
                        }
                        foreach (var door in doors)
                            Mark(new Vector3(door.transform.position.x, 100.07f, door.transform.position.z),
                                new Vector3(.35f, .08f, .35f), doorMaterial);
                        var center = new Vector3(map.center.x, 100f, map.center.z);
                        float size = Mathf.Max(map.extents.x * 720f / 1000f, map.extents.z) + 1.6f;
                        LevelPreviewCapture.CaptureShot(new($"act-{act}-level-{level.Key}", center + Vector3.up * 50f, center),
                            1000, 720, Path.Combine(WorldRepairAudit.ReportDirectory, "plans"),
                            shadows: false, layerMask: 1 << PlanLayer, orthographicSize: size);
                    }
                    finally { foreach (var value in drawings) Object.DestroyImmediate(value); }
                }
            }
            finally
            {
                Object.DestroyImmediate(roomMaterial);
                Object.DestroyImmediate(doorMaterial);
            }
        }
    }
}
