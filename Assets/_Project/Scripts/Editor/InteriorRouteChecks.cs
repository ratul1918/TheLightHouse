using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse.Editor
{
    internal static class InteriorRouteChecks
    {
        internal static IReadOnlyList<InteriorValidation.ValidationResult> Inspect(int act)
        {
            var flights = MovementCheck.TowerFlights();
            var cellar = MovementCheck.CellarStair();
            var results = new List<InteriorValidation.ValidationResult> { Headroom(flights, cellar) };
            var settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            MovementCheck.WithProbe(settings, controller =>
            {
                var approach = TowerApproach();
                float lanternLevel = LighthouseLayoutSettings.LanternDeckHeight;
                float lanternDoor = ArchitectureCollisionOverhaul.Doors[3];
                var lantern = approach.Concat(flights.SelectMany(flight => flight))
                    .Append(MovementCheck.TowerPoint(lanternDoor, MovementCheck.TowerWalkRadius, lanternLevel))
                    .Append(MovementCheck.TowerPoint(lanternDoor, 2.2f, lanternLevel));
                results.Add(Walk(3, "Courtyard to lantern room", controller, settings, lantern));

                var cottage = new Vector3[] { new(-8.5f, .15f, -8.55f), new(-8.5f, .15f, -10f), new(-5f, .15f, -10f) };
                float quartersLevel = ArchitectureCollisionOverhaul.Levels[2];
                float quartersDoor = ArchitectureCollisionOverhaul.Doors[2];
                var quarters = cottage.Concat(approach).Concat(flights.Take(2).SelectMany(flight => flight))
                    .Append(MovementCheck.TowerPoint(quartersDoor, MovementCheck.TowerWalkRadius, quartersLevel))
                    .Append(MovementCheck.TowerPoint(quartersDoor, 2.15f, quartersLevel));
                results.Add(Walk(4, "Cottage to Crane's quarters", controller, settings, quarters));

                var corridorEnd = new Vector3(-8f, -4.35f, act >= 4 ? 9.3f : 6f);
                var descent = new[] { new Vector3(-8f, .15f, -5.65f) }.Concat(cellar)
                    .Concat(MovementCheck.Line(cellar[^1], corridorEnd)).ToArray();
                string name = act >= 4 ? "Cellar and hidden room round trip" : "Cellar corridor round trip";
                results.Add(Walk(6, name, controller, settings, MovementCheck.Reversible(descent)));
            });
            results.Add(Navigation(act));
            return results;
        }

        private static Vector3[] TowerApproach() => new[]
        {
            new Vector3(0f, .15f, -8.8f), new(0f, .15f, -5.65f), new(0f, .15f, -3.9f),
            new(-1.6f, .15f, -3.55f)
        };

        private static InteriorValidation.ValidationResult Walk(int number, string name, CharacterController controller,
            PlayerMovementSettings settings, IEnumerable<Vector3> points)
        {
            var (failure, length, _, _) = MovementCheck.Traverse(controller, settings, points.ToArray());
            return Result(number, name, failure == null, failure ?? $"Walked {length:F2} m with the standing capsule.");
        }

        private static InteriorValidation.ValidationResult Headroom(Vector3[][] flights, Vector3[] cellar)
        {
            const string name = "Spiral and cellar stair headroom";
            const float required = 2.4f;
            const float offset = .04f;
            var routes = flights.Select((points, index) => (Name: $"Smooth Stair Ramp {index + 1}", Points: points))
                .Append(("Repaired Cellar Ramp", cellar));
            int samples = 0;
            foreach (var (rampName, points) in routes)
            {
                var ramp = GameObject.Find(rampName)?.GetComponent<Collider>();
                if (!ramp || !ramp.enabled)
                    return Result(2, name, false, $"Missing walking collider for {rampName}.");
                // Landing edges are covered by the walking checks. Probe just inside each ramp.
                foreach (var point in points.Skip(1).SkipLast(1))
                {
                    if (!ramp.Raycast(new Ray(point + Vector3.up * .25f, Vector3.down), out var floor, .5f))
                        return Result(2, name, false, $"{rampName} has no support at {point:F2}.");
                    float clearance = required;
                    foreach (var hit in Physics.RaycastAll(floor.point + Vector3.up * offset, Vector3.up,
                        required - offset, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider == ramp || hit.collider.GetComponentInParent<FirstPersonController>()) continue;
                        clearance = Mathf.Min(clearance, hit.distance + offset);
                    }
                    if (clearance < required)
                        return Result(2, name, false, $"{rampName} has {clearance:F2} m at {floor.point:F2} (minimum {required:F2} m).");
                    samples++;
                }
            }
            return Result(2, name, true, $"{samples} supported samples with at least {required:F2} m clearance.");
        }

        private static InteriorValidation.ValidationResult Navigation(int act)
        {
            const string name = "Cottage to story rooms on the NavMesh";
            var stalker = WorldRepairAudit.Find<StalkerAI>().FirstOrDefault();
            var agent = stalker ? stalker.GetComponent<NavMeshAgent>() : null;
            if (!agent) return Result(7, name, false, "Missing the Stalker's NavMeshAgent.");
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var rooms = WorldRepairAudit.Find<RoomTrigger>().Where(room => room.isActiveAndEnabled).ToLookup(room => room.RoomId);
            Vector3[] Samples(string id)
            {
                var room = rooms[id].FirstOrDefault();
                return room ? RoomSamples(room.GetComponent<BoxCollider>().bounds, filter).Distinct().ToArray() : Array.Empty<Vector3>();
            }

            var origins = Samples("entry-hall");
            if (origins.Length == 0) return Result(7, name, false, "No NavMesh sample inside the cottage entry hall.");
            var targets = new List<string> { "lantern-room", "crane-room", "cellar" };
            if (act >= 4) targets.Add("hidden-room");
            var path = new NavMeshPath();
            foreach (string target in targets)
            {
                if (!Samples(target).Any(destination => origins.Any(origin =>
                    NavMesh.CalculatePath(origin, destination, filter, path) && path.status == NavMeshPathStatus.PathComplete)))
                    return Result(7, name, false, $"No complete route from the entry hall into {target}.");
            }
            return Result(7, name, true, $"Complete paths into {string.Join(", ", targets)}.");
        }

        private static IEnumerable<Vector3> RoomSamples(Bounds bounds, NavMeshQueryFilter filter)
        {
            var floorBounds = bounds;
            floorBounds.Expand(new Vector3(0f, .3f, 0f));
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            {
                var point = new Vector3(bounds.center.x + x * bounds.extents.x * .35f,
                    bounds.min.y + .18f, bounds.center.z + z * bounds.extents.z * .35f);
                if (NavMesh.SamplePosition(point, out var hit, .72f, filter) && floorBounds.Contains(hit.position) &&
                    Mathf.Abs(hit.position.y - point.y) <= .55f)
                    yield return hit.position;
            }
        }

        private static InteriorValidation.ValidationResult Result(int number, string name, bool passed, string details) =>
            new() { Number = number, Name = name, Passed = passed, Details = details };
    }
}
