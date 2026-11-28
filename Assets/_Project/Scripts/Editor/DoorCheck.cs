using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class DoorCheck
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("TheLightHouse/QA/Check Doors")]
        public static void Run() => RunReport("doors.md", true);

        public static void RunReport(string filename, bool captureFailures = false)
        {
            var report = new StringBuilder("# Door and gate check\n\n| Act | Door ID | Location | Leaf width × height | Hinge | Lock / key | Beat | Aim, lock, swing and navigation |\n|---|---|---|---|---|---|---|---|\n");
            int failures = 0;
            WorldRepairAudit.ForEachAct(act =>
            {
                var interactor = WorldRepairAudit.Find<Interactor>().First();
                var scenePlayerColliders = WorldRepairAudit.Find<FirstPersonController>()
                    .SelectMany(player => player.GetComponentsInChildren<Collider>())
                    .Where(collider => collider.enabled).ToArray();
                foreach (var collider in scenePlayerColliders) collider.enabled = false;
                try
                {
                    var doors = WorldRepairAudit.Find<Door>().Where(door => door.isActiveAndEnabled).ToArray();
                    foreach (var door in doors)
                    {
                        var leaf = WorldDoorBuilder.FindLeaf(door);
                        if (!leaf)
                        {
                            report.AppendLine($"| {act} | {door.DoorId} | {door.name} | | | | | Missing solid leaf |");
                            failures++;
                            continue;
                        }

                        var properties = new SerializedObject(door);
                        var paired = properties.FindProperty("pairedDoor").objectReferenceValue as Door;
                        var key = properties.FindProperty("keyId").stringValue;
                        var config = properties.FindProperty("config").objectReferenceValue as DoorConfig;
                        string beat = properties.FindProperty("unlockBeat").stringValue;
                        if (string.IsNullOrEmpty(beat)) beat = door.DoorId switch
                        {
                            "tower-front-door" when act == 1 => "A1-B03",
                            "tower-front-door" when act == 2 => "A2-B06",
                            "cellar-door" when act == 4 => "A4-B02",
                            "crane-room-door" => "A4-B04",
                            _ => ""
                        };
                        if (door is LockedRoomDoor && string.IsNullOrEmpty(key)) key = "CraneRoomKey";

                        Vector3 size = Vector3.Scale(leaf.size, leaf.transform.lossyScale);
                        Vector3 center = leaf.bounds.center;
                        Vector3 normal = leaf.transform.forward;
                        Vector3 eye = new(center.x, leaf.bounds.min.y + 1.62f, center.z);
                        var problems = new HashSet<string>();
                        Vector3 focus = eye;
                        bool startsLocked = door is LockedRoomDoor || properties.FindProperty("locked").boolValue;
                        Invoke(door, "Awake");
                        Invoke(door, "CreateInteractionTarget");
                        if (paired)
                        {
                            Invoke(paired, "Awake");
                            Invoke(paired, "CreateInteractionTarget");
                        }
                        try
                        {
                            if (startsLocked)
                            {
                                door.InteractFrom(eye - normal * 1.5f);
                                door.StopInteract();
                                if (!door.IsLocked || door.IsOpen) problems.Add("locked interaction allowed entry");
                            }

                            for (int side = -1; side <= 1; side += 2)
                            {
                                focus = eye + normal * side * 1.5f;
                                var aim = new Ray(focus, -normal * side);
                                var hit = typeof(Interactor).GetMethod("FocusFrom", PrivateInstance).Invoke(interactor, new object[] { aim });
                                if (!ReferenceEquals(hit, door) && (!paired || !ReferenceEquals(hit, paired)))
                                    problems.Add($"aim misses from side {side} ({(hit as Component)?.name ?? "occluded"})");

                                if (door.IsLocked && !string.IsNullOrEmpty(properties.FindProperty("unlockBeat").stringValue))
                                    Invoke(door, "StoryBeat", new StoryBeatTriggeredEvent(beat));
                                else if (door.IsLocked && door is LockedRoomDoor)
                                    TestKey(door, act, focus, problems);
                                else if (door.IsLocked && act == 4 && door.DoorId == "cellar-door")
                                {
                                    var gate = WorldRepairAudit.Find<ActFourGate>().FirstOrDefault();
                                    if (gate) typeof(ActFourGate).GetMethod("Open", PrivateInstance).Invoke(gate, null);
                                }
                                if (door.IsLocked)
                                {
                                    if (act != 1) problems.Add("authored unlock condition did not release");
                                    door.SetLocked(false);
                                }
                                if (!door.TryOpen(focus))
                                {
                                    problems.Add($"blocked swing from side {side} ({door.Obstruction ?? paired?.Obstruction ?? "unknown"})");
                                    continue;
                                }

                                float target = (float)typeof(Door).GetField("openTarget", PrivateInstance).GetValue(door);
                                Invoke(door, "ApplyAngle", target);
                                if (paired)
                                {
                                    float pairedAngle = (float)typeof(Door).GetField("openTarget", PrivateInstance).GetValue(paired);
                                    Invoke(paired, "ApplyAngle", pairedAngle);
                                }
                                Physics.SyncTransforms();
                                if (door.Prompt != "Close door") problems.Add("open prompt did not update");
                                hit = typeof(Interactor).GetMethod("FocusFrom", PrivateInstance).Invoke(interactor, new object[] { aim });
                                if (!ReferenceEquals(hit, door) && (!paired || !ReferenceEquals(hit, paired)))
                                    problems.Add($"open interaction misses from side {side}");

                                var threshold = paired
                                    ? Vector3.Lerp(door.transform.position, paired.transform.position, .5f)
                                    : center;
                                threshold.y = leaf.bounds.min.y;
                                if (!CanCross(threshold, normal * side)) problems.Add($"capsule blocked from side {side}");

                                if (side == 1 && !HasNavMeshPath(threshold, normal))
                                    problems.Add("no complete NavMesh path around threshold");

                                if (side == 1 && !GuardsOccupiedOpening(door, threshold))
                                    problems.Add("closing can hit an occupied threshold");
                                door.SlamForce();
                                if (door.IsOpen) problems.Add("unoccupied leaf did not close");
                                Invoke(door, "Restore", null, false, 0f);
                                if (paired) Invoke(paired, "Restore", null, false, 0f);
                                Physics.SyncTransforms();
                            }

                            if (size.y < 2.1f || (size.x < 1f && !paired)) problems.Add("leaf below minimum dimensions");
                        }
                        finally
                        {
                            Invoke(door, "Restore", null, false, 0f);
                            if (paired) Invoke(paired, "Restore", null, false, 0f);
                            RemoveTarget(door);
                            if (paired) RemoveTarget(paired);
                        }

                        if (problems.Count > 0 && captureFailures)
                        {
                            var directory = Path.Combine(WorldRepairAudit.ReportDirectory, "door-failures", $"Act{act}");
                            string name = string.Concat(door.DoorId.Select(c => char.IsLetterOrDigit(c) ? c : '-'));
                            LevelPreviewCapture.CaptureShot(new(name, focus, center), 480, 270, directory, shadows: false);
                        }
                        failures += problems.Count > 0 ? 1 : 0;
                        report.AppendLine($"| {act} | {door.DoorId} | {door.name} {WorldRepairAudit.Vector(center)} | {size.x:F2} × {size.y:F2} | {(config && config.hingeOnRight ? "Right" : "Left")} | {(startsLocked ? "Locked" : "Unlocked")} {key} | {beat} | {(problems.Count == 0 ? "Pass" : string.Join("; ", problems))} |");
                    }

                    report.AppendLine($"| {act} | courtyard passage | Courtyard walls | | | Open passage | A5-B01 | See Environment check |");
                    report.AppendLine($"| {act} | dock passage | Dock jetty | | | Open passage | A1-B02 / A5-B05 | See Environment check |");
                    if (WorldRepairAudit.Find<HiddenCellarRoom>().Any(h => h.isActiveAndEnabled))
                        report.AppendLine($"| {act} | hidden shelf | Cellar | | Sliding | Story | A4-B03 | Separate sliding mechanism |");
                }
                finally
                {
                    foreach (var collider in scenePlayerColliders) collider.enabled = true;
                }
            });
            report.AppendLine($"\n**Failed hinged doors:** {failures}.");
            File.WriteAllText(Path.Combine(WorldRepairAudit.ReportDirectory, filename), report.ToString());
        }

        private static void TestKey(Door door, int act, Vector3 opener, HashSet<string> problems)
        {
            var inventory = WorldRepairAudit.Find<Inventory>().FirstOrDefault();
            if (!inventory)
            {
                problems.Add($"Act {act} inventory unavailable for key");
                return;
            }
            var previous = inventory.Items.ToArray();
            try
            {
                inventory.Restore(previous.Append("CraneRoomKey"));
                door.InteractFrom(opener);
                door.StopInteract();
                if (door.IsLocked) problems.Add("key did not unlock");
            }
            finally { inventory.Restore(previous); }
        }

        private static bool GuardsOccupiedOpening(Door door, Vector3 threshold)
        {
            var obstacle = new GameObject("Occupied door QA", typeof(CapsuleCollider));
            obstacle.tag = "Player";
            obstacle.transform.position = threshold;
            try
            {
                var controller = obstacle.GetComponent<CapsuleCollider>();
                controller.height = 1.8f;
                controller.radius = .4f;
                controller.center = Vector3.up * .9f;
                door.SlamForce();
                return door.IsOpen;
            }
            finally { Object.DestroyImmediate(obstacle); }
        }

        private static bool CanCross(Vector3 threshold, Vector3 normal)
        {
            var settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            var probe = new GameObject("Door QA capsule", typeof(CharacterController));
            try
            {
                int layer = LayerMask.NameToLayer("Player");
                if (layer >= 0) probe.layer = layer;
                var capsule = probe.GetComponent<CharacterController>();
                capsule.height = settings.standingHeight;
                capsule.radius = settings.capsuleRadius;
                capsule.center = Vector3.up * (settings.standingHeight * .5f);
                capsule.skinWidth = settings.skinWidth;
                capsule.slopeLimit = settings.slopeLimit;
                capsule.stepOffset = settings.stepOffset;
                Vector3 approach = threshold + normal * .70f, exit = threshold - normal * .70f;
                if (Physics.Raycast(approach + Vector3.up * .6f, Vector3.down, out var floor, 1.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) approach.y = floor.point.y;
                if (Physics.Raycast(exit + Vector3.up * .6f, Vector3.down, out floor, 1.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) exit.y = floor.point.y;
                return MovementCheck.Traverse(capsule, settings, new[] { approach, exit }).failure == null;
            }
            finally { Object.DestroyImmediate(probe); }
        }

        private static bool HasNavMeshPath(Vector3 threshold, Vector3 normal)
        {
            const float reach = .8f;
            if (!NavMesh.SamplePosition(threshold + normal * reach, out var a, reach, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(threshold - normal * reach, out var b, reach, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete;
        }

        private static void RemoveTarget(Door door)
        {
            var field = typeof(Door).GetField("interactionTarget", PrivateInstance);
            var target = field.GetValue(door) as GameObject;
            if (target) Object.DestroyImmediate(target);
            field.SetValue(door, null);
        }

        private static void Invoke(Door door, string method, params object[] arguments) =>
            typeof(Door).GetMethod(method, PrivateInstance).Invoke(door, arguments);
    }
}
