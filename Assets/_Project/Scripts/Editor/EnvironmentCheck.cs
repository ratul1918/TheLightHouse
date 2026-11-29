using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class EnvironmentCheck
    {
        [MenuItem("TheLightHouse/QA/Check Environment")]
        public static void Run() => RunReport("environment.md");

        public static void RunReport(string filename)
        {
            var report = new StringBuilder("# Exterior check\n\n");
            int total = 0;
            var settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            WorldRepairAudit.ForEachAct(act =>
            {
                var issues = new List<string>();
                var dock = GameObject.Find("Dock Jetty");
                var road = GameObject.Find("Winding Coastal Road");
                var shed = GameObject.Find("Weathered Coastal Boat Shed");
                if (!dock) issues.Add("Dock Jetty missing.");
                if (!road) issues.Add("Coastal road missing.");
                if (!shed) issues.Add("Boat shed missing.");
                report.AppendLine($"## Act {act}\n\n");
                if (dock)
                {
                    int holes = Grid(-4.32f, -2.08f, -35.65f, -26f, .14f, .4f);
                    report.AppendLine($"- Dock deck grid missing support at {holes} points.");
                    if (holes > 0) issues.Add($"Dock has {holes} unsupported deck samples.");
                }

                if (road)
                {
                    var unsupported = new List<Vector3>();
                    foreach (var point in RoadCenterline())
                        for (int lane = -1; lane <= 1; lane++)
                            if (!HasSurface(point + Vector3.right * lane * .85f, .65f)) unsupported.Add(point + Vector3.right * lane * .85f);
                    report.AppendLine($"- Coastal road grid missing support at {unsupported.Count} points.");
                    if (unsupported.Count > 0)
                        issues.Add($"Coastal road unsupported samples: {string.Join(", ", unsupported.Select(WorldRepairAudit.Vector))}.");
                }

                var blocker = new GameObject("Exterior QA capsule", typeof(CharacterController));
                var controller = blocker.GetComponent<CharacterController>();
                int layer = LayerMask.NameToLayer("Player");
                if (layer >= 0) blocker.layer = layer;
                controller.height = settings.standingHeight;
                controller.radius = settings.capsuleRadius;
                controller.center = Vector3.up * (controller.height * .5f);
                controller.skinWidth = settings.skinWidth;
                controller.slopeLimit = settings.slopeLimit;
                controller.stepOffset = settings.stepOffset;
                var doors = WorldRepairAudit.Find<Door>().Where(door => door.isActiveAndEnabled)
                    .Select(WorldDoorBuilder.FindLeaf).Where(leaf => leaf && leaf.enabled).Cast<Collider>();
                var players = WorldRepairAudit.Find<FirstPersonController>().SelectMany(player =>
                    player.GetComponentsInChildren<Collider>().Where(collider => collider.enabled));
                var isolatedColliders = doors.Concat(players).Distinct().ToArray();
                foreach (var collider in isolatedColliders) collider.enabled = false;

                try
                {
                    var path = DockToCourtyard();
                    CheckRoute("Dock to courtyard", path);
                    CheckRoute("Courtyard to house", new[] { path.Last(), new Vector3(-8.5f, .20f, -10.2f), new Vector3(-8.5f, .15f, -8.55f) });
                    CheckRoute("Courtyard to boat shed", new[] { new Vector3(-1.70f, .17f, -12.93f), new Vector3(.38f, .61f, -12.93f),
                        new Vector3(4.75f, .61f, -14), new Vector3(6.4f, .61f, -14), new Vector3(7.5f, .61f, -14) });
                    CheckRoute("Courtyard to dock", path.Reverse().ToArray());

                    var headlands = GameObject.Find(HarrowRockHeadlands.RootName);
                    var island = GameObject.Find("Harrow Rock Island")?.GetComponent<MeshCollider>();
                    if (!headlands || !island)
                    {
                        issues.Add("Expanded terrain or headland dressing missing.");
                    }
                    else
                    {
                        var ridge = HarrowRockHeadlands.SampleRoute(island);
                        var layout = AssetDatabase.LoadAssetAtPath<IslandArrivalSettings>(
                            "Assets/_Project/Settings/IslandArrivalSettings.asset");
                        if (ridge.Any(point => point.y <= layout.seaLevel))
                            issues.Add("The headland trail reaches the water.");
                        if (!headlands.transform.Find("Wreckers' Cairn") ||
                            !headlands.transform.Find("Abandoned East Signal Lookout") ||
                            headlands.GetComponentsInChildren<CapsuleCollider>().Length < 20)
                            issues.Add("Headland landmarks or pine stands are missing.");
                        report.AppendLine($"- Playable island mesh spans {island.bounds.size.x:F1} × {island.bounds.size.z:F1} m.");
                        CheckRoute("Cottage approach to the sea door via the headlands",
                            new[] { new Vector3(-8.5f, .16f, -10.65f) }.Concat(ridge).ToArray());
                        CheckRoute("Sea door to cottage approach via the headlands",
                            ridge.Reverse().Append(new Vector3(-8.5f, .16f, -10.65f)).ToArray());

                        var surface = Object.FindAnyObjectByType<NavMeshSurface>();
                        if (!surface)
                        {
                            issues.Add("No NavMesh surface for the headland trail.");
                        }
                        else
                        {
                            var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
                            var navPath = new NavMeshPath();
                            if (!NavMesh.SamplePosition(ridge[0], out var west, 1f, filter))
                                issues.Add("No NavMesh support at the west trail entrance.");
                            else
                                foreach (int target in new[] { ridge.Length / 2, ridge.Length - 1 })
                                    if (!NavMesh.SamplePosition(ridge[target], out var destination, 1f, filter) ||
                                        !NavMesh.CalculatePath(west.position, destination.position, filter, navPath) ||
                                        navPath.status != NavMeshPathStatus.PathComplete)
                                        issues.Add($"No complete NavMesh path to headland waypoint {target}.");
                        }
                    }

                    if (dock)
                    {
                        int unguarded = 0;
                        foreach (float z in new[] { -27.5f, -30f, -33f, -34.8f })
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 start = new(-3.2f, .19f, z);
                            Vector3 end = start + Vector3.right * side * 2f;
                            var result = MovementCheck.Traverse(controller, settings, new[] { start, end });
                            if (result.failure == null || Mathf.Abs(controller.transform.position.x - start.x) > 1.55f)
                                unguarded++;
                        }
                        if (unguarded > 0) issues.Add($"Dock edges allowed {unguarded} out of 8 side probes past the rail.");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(blocker);
                    foreach (var collider in isolatedColliders) collider.enabled = true;
                }

                if (shed)
                {
                    var exteriorProps = shed.GetComponentsInChildren<Collider>().Where(c => c.enabled &&
                        (c.name.Contains("Crate") || c.name.Contains("Barrel")));
                    foreach (var prop in exteriorProps)
                    {
                        Vector3 basePoint = new(prop.bounds.center.x, prop.bounds.min.y + .10f, prop.bounds.center.z);
                        var supports = Physics.RaycastAll(basePoint, Vector3.down, .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        if (!supports.Any(hit => !hit.collider.transform.IsChildOf(prop.transform)))
                            issues.Add($"{prop.name} has no colliding support near its base at {WorldRepairAudit.Vector(basePoint)}.");
                    }
                }

                total += issues.Count;
                report.AppendLine($"\n**Issues:** {issues.Count}.\n");
                foreach (string issue in issues) report.AppendLine($"- {issue}");
                report.AppendLine();

                void CheckRoute(string name, Vector3[] points)
                {
                    var result = MovementCheck.Traverse(controller, settings, points);
                    report.AppendLine($"- {name}, {result.length:F2} m. {result.failure ?? "Pass"}.");
                    if (result.failure != null) issues.Add($"{name}: {result.failure}.");
                }
            });

            report.AppendLine($"**Total issues:** {total}.");
            File.WriteAllText(Path.Combine(WorldRepairAudit.ReportDirectory, filename), report.ToString());
        }

        internal static Vector3[] DockToCourtyard()
        {
            var dock = new[] { new Vector3(-3.2f, .19f, -33.5f), new Vector3(-3.6f, .19f, -29.2f),
                new Vector3(-3.2f, .19f, -26f), new Vector3(-2.15f, .18f, -24.4f) };
            return dock.Concat(RoadCenterline().Where(point => point.z > -23.25f && point.z < -16.0f))
                .Concat(new[] { new Vector3(-1.05f, .16f, -15.30f), new Vector3(-1.24f, .16f, -12.35f),
                    new Vector3(-1.18f, .16f, -10.5f), new Vector3(0f, .20f, -10f) }).ToArray();
        }

        private static IEnumerable<Vector3> RoadCenterline()
        {
            // Offset lane probes from the terminal edge, where the diagonal mesh closes.
            for (int i = 1; i < 56; i++)
            {
                float t = i / 56f;
                yield return new Vector3(-.8f + 2.2f * Mathf.Sin(t * Mathf.PI) - .4f * t,
                    Mathf.Lerp(.13f, .16f, t), Mathf.Lerp(-34f, -10.5f, t));
            }
        }

        private static int Grid(float minX, float maxX, float minZ, float maxZ, float spacing, float reach)
        {
            int holes = 0;
            for (float x = minX; x <= maxX; x += spacing)
            for (float z = minZ; z <= maxZ; z += spacing)
                if (!HasSurface(new Vector3(x, .19f, z), reach)) holes++;
            return holes;
        }

        private static bool HasSurface(Vector3 expected, float reach) =>
            Physics.Raycast(expected + Vector3.up * .15f, Vector3.down, out var hit, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y >= .64f;
    }
}
