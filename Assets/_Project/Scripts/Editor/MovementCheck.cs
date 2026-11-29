using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class MovementCheck
    {
        private const float Frame = 1f / 60f;
        private const float SampleSpacing = .14f;
        internal const float TowerWalkRadius = 3.925f;

        [MenuItem("TheLightHouse/QA/Check Movement")]
        public static void Run() => RunReport("movement.md");

        public static void RunReport(string filename)
        {
            var report = new StringBuilder("# Movement check\n\n| Act | Route | Result | Length (m) | Simulated seconds | Largest vertical move (m) |\n|---|---|---|---:|---:|---:|\n");
            int failures = 0;
            var settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            WorldRepairAudit.ForEachAct(act =>
            {
                void Route(CharacterController controller, string name, Vector3[] points)
                {
                    var result = Traverse(controller, settings, points);
                    if (result.failure != null) failures++;
                    report.AppendLine($"| {act} | {name} | {result.failure ?? "Pass"} | {result.length:F2} | {result.frames * Frame:F2} | {result.vertical:F3} |");
                }

                WithProbe(settings, controller =>
                {
                    Route(controller, "Dock to house", EnvironmentCheck.DockToCourtyard().Concat(new[] { new Vector3(-8.5f, .15f, -10),
                        new Vector3(-8.5f, .15f, -8.6f) }).ToArray());
                    Route(controller, "Cellar down and back", Reversible(CellarStair()
                        .Concat(Line(new(-8, -4.35f, 1.5f), new(-8, -4.35f, 6f))).ToArray()));
                    Route(controller, "Cottage living room and kitchen", new[] { new Vector3(-8.50f, .15f, -8.55f),
                        new Vector3(-10.65f, .15f, -8.45f), new Vector3(-10.65f, .15f, -5.53f),
                        new Vector3(-9.45f, .15f, -5.53f), new Vector3(-9.50f, .15f, -4.30f),
                        new Vector3(-10.25f, .15f, -3.00f) });
                    Route(controller, "Keeper wing to tower gate and back", Reversible(new[]
                    {
                        new Vector3(-13.65f, .15f, -5.25f), new(-12.55f, .15f, -5.25f),
                        new(-10.75f, .15f, -5.45f), new(-9.5f, .15f, -5.50f),
                        new(-8.95f, .15f, -5.70f), new(-8.45f, .15f, -5.70f),
                        new(-7.48f, .15f, -5.70f), new(-6.15f, .15f, -5.62f),
                        new(-6.12f, .15f, -3.25f), new(-4.50f, .15f, -3.25f),
                        new(-3.65f, .28f, -2.9f), new(-3.15f, .23f, -2.67f)
                    }));
                    if (act >= 4) Route(controller, "Cellar corridor to hidden room", new[] { new Vector3(-8, -4.35f, 5.6f),
                        new Vector3(-8, -4.35f, 7.1f), new Vector3(-8, -4.35f, 9.3f) });

                    var flights = TowerFlights();
                    for (int flight = 0; flight < flights.Length; flight++)
                        Route(controller, $"Tower flight {flight + 1} up and down", Reversible(flights[flight]));
                    Route(controller, "Tower between flights", flights.SelectMany(flight => flight).ToArray());
                    Route(controller, "Lantern balcony", new[] { new Vector3(0, LighthouseLayoutSettings.LanternDeckHeight, -2.6f), new Vector3(0, LighthouseLayoutSettings.LanternDeckHeight, -3.9f),
                        new Vector3(1.5f, LighthouseLayoutSettings.LanternDeckHeight, -3.9f) });
                });
            });
            report.AppendLine($"\n**Failures:** {failures}. Door and shelf leaves are isolated during traversal. Door actions are checked separately.");
            Directory.CreateDirectory(WorldRepairAudit.ReportDirectory);
            File.WriteAllText(Path.Combine(WorldRepairAudit.ReportDirectory, filename), report.ToString());
        }

        internal static void WithProbe(PlayerMovementSettings settings, Action<CharacterController> run)
        {
            var disabled = WorldRepairAudit.Find<Collider>().Where(c => c.enabled && !c.isTrigger &&
                (c.GetComponentInParent<Door>() || c.GetComponentInParent<LockedRoomDoor>() ||
                 c.GetComponentInParent<HiddenCellarRoom>() || c.GetComponentInParent<FirstPersonController>())).ToArray();
            foreach (var collider in disabled) collider.enabled = false;
            var probe = new GameObject("Movement QA controller");
            var controller = probe.AddComponent<CharacterController>();
            int layer = LayerMask.NameToLayer("Player");
            if (layer >= 0) probe.layer = layer;
            controller.height = settings.standingHeight;
            controller.radius = settings.capsuleRadius;
            controller.center = Vector3.up * (settings.standingHeight * .5f);
            controller.skinWidth = settings.skinWidth;
            controller.slopeLimit = settings.slopeLimit;
            controller.stepOffset = settings.stepOffset;
            try
            {
                run(controller);
            }
            finally
            {
                Object.DestroyImmediate(probe);
                foreach (var collider in disabled) collider.enabled = true;
                Physics.SyncTransforms();
            }
        }

        internal static Vector3[][] TowerFlights()
        {
            float[] starts = { 225f, 105f, GameplayTowerHeight.UpperStairStart };
            float[] ends = { 435f, 315f, GameplayTowerHeight.UpperStairEnd };
            return starts.Select((start, flight) =>
            {
                int samples = flight == 2 ? 450 : 100;
                float top = flight == 2 ? LighthouseLayoutSettings.LanternDeckHeight : ArchitectureCollisionOverhaul.Levels[flight + 1];
                return Enumerable.Range(0, samples + 1).Select(i =>
                {
                    float t = i / (float)samples;
                    return TowerPoint(Mathf.Lerp(start, ends[flight], t), TowerWalkRadius,
                        Mathf.Lerp(ArchitectureCollisionOverhaul.Levels[flight], top, t));
                }).ToArray();
            }).ToArray();
        }

        internal static Vector3 TowerPoint(float angle, float radius, float height)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians) * radius, height, Mathf.Cos(radians) * radius);
        }

        internal static Vector3[] CellarStair() => Line(new(-8, .15f, -5), new(-8, -4.35f, 1.5f));

        internal static Vector3[] Line(Vector3 start, Vector3 end)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / SampleSpacing));
            return Enumerable.Range(0, count + 1).Select(i => Vector3.Lerp(start, end, i / (float)count)).ToArray();
        }

        internal static Vector3[] Reversible(Vector3[] points) => points.Concat(points.Reverse().Skip(1)).ToArray();

        internal static (string failure, float length, int frames, float vertical) Traverse(
            CharacterController controller, PlayerMovementSettings settings, IReadOnlyList<Vector3> waypoints)
        {
            controller.enabled = false;
            controller.transform.position = waypoints[0] + Vector3.up * settings.skinWidth;
            controller.enabled = true;
            Physics.SyncTransforms();
            float length = 0f, vertical = 0f;
            int frames = 0;
            for (int i = 1; i < waypoints.Count; i++)
            {
                Vector3 target = waypoints[i];
                int stuck = 0;
                int startFrame = frames;
                float maxFrames = (Vector3.Distance(controller.transform.position, target) / settings.walkSpeed * 3f + 2f) / Frame;
                while (true)
                {
                    Vector3 before = controller.transform.position;
                    Vector3 delta = target - before;
                    float errorY = Mathf.Abs(delta.y);
                    delta.y = 0f;
                    if (delta.magnitude < .07f)
                    {
                        if (errorY > .42f) return ($"Wrong level at {target:F2}, feet {before:F2}", length, frames, vertical);
                        break;
                    }

                    Vector3 move = Vector3.ClampMagnitude(delta, settings.walkSpeed * Frame);
                    controller.Move(move + Vector3.up * settings.groundedVelocity * Frame);
                    if (!controller.isGrounded) ControllerGrounding.Snap(controller, settings);
                    Vector3 actual = controller.transform.position - before;
                    length += actual.magnitude;
                    vertical = Mathf.Max(vertical, Mathf.Abs(actual.y));
                    frames++;
                    if (controller.transform.position.y < settings.killPlaneY)
                        return ($"Fell below kill plane at {target:F2}", length, frames, vertical);
                    if (vertical > settings.stepOffset + settings.skinWidth)
                        return ($"Abrupt vertical displacement near {target:F2}", length, frames, vertical);
                    float progress = Vector3.Dot(new Vector3(actual.x, 0f, actual.z), delta.normalized);
                    stuck = progress < .004f ? stuck + 1 : 0;
                    if (stuck >= 2f / Frame || frames - startFrame > maxFrames)
                        return ($"Blocked at {controller.transform.position:F2}, target {target:F2}", length, frames, vertical);
                }
            }
            return (null, length, frames, vertical);
        }
    }
}
