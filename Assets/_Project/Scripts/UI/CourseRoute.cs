using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    internal sealed class CourseRoute
    {
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[96];
        Vector3 origin, point;
        float sampleAt;
        bool found;
        Transform destination;
        internal float Remaining { get; private set; }

        internal void Invalidate() => sampleAt = 0;

        internal bool TryPoint(Vector3 player, Transform target, out Vector3 waypoint)
        {
            if (target != destination || sampleAt == 0 || Time.unscaledTime >= sampleAt &&
                (!found || (origin - player).sqrMagnitude > .49f))
            {
                sampleAt = Time.unscaledTime + .55f;
                destination = target;
                origin = player;
                found = Resolve(target);
            }
            waypoint = point;
            return found;
        }

        bool Resolve(Transform target)
        {
            point = target.position;
            Remaining = Vector3.Distance(origin, point);
            var door = target.GetComponentInParent<Door>();
            if (door && door.IsLocked && door.UnlockBeat != "A2-B01" && door is not LockedRoomDoor) return false;
            // A rail or a stair well can be seen across but not walked across.
            bool seen = Visible(point, target);

            path ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(origin, out var start, 1.5f, NavMesh.AllAreas) ||
                !Floor(point, out var end) ||
                Mathf.Abs(start.position.y-origin.y)>1.05f ||
                Mathf.Abs(end.position.y-point.y)>3f ||
                !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete) return seen;
            int count = path.GetCornersNonAlloc(corners);
            if (count < 2 || count==corners.Length && (corners[count-1]-end.position).sqrMagnitude>.25f) return seen;
            if (seen && count == 2) return true;
            // Keep the diamond on the next turn, but measure the entire walk to the interaction.
            Remaining = Vector3.Distance(origin, corners[0]) + Vector3.Distance(corners[count - 1], target.position);
            for (int i = 1; i < count; i++) Remaining += Vector3.Distance(corners[i-1], corners[i]);
            for (int i = 1; i < count; i++)
            {
                if (Physics.Linecast(corners[i-1]+Vector3.up,corners[i]+Vector3.up,out var hit,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                    hit.collider.GetComponentInParent<Door>() is { IsOpen: false } barrier)
                {
                    if (barrier.IsLocked && barrier != door) return false;
                    point = hit.point;
                    return true;
                }
                if ((corners[i]-origin).sqrMagnitude < 2.25f && i+1<count) continue;
                point = corners[i];
                return true;
            }
            return seen;
        }

        /// <summary>
        /// Nearest walkable floor on the target's own storey. A plain sample round a page on a window bench
        /// or a sound on the cellar stairs found the roof or the yard above it, and the marker went out.
        /// </summary>
        internal static bool Floor(Vector3 at, out NavMeshHit end)
        {
            for (float reach = 0; reach < 3.1f; reach += .5f)
                for (int turn = 0; turn < (reach == 0 ? 1 : 8); turn++)
                    foreach (float drop in new[] { .3f, .9f, 1.7f, 2.5f })
                        if (NavMesh.SamplePosition(at + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * reach + Vector3.down * drop,
                                out end, .5f, NavMesh.AllAreas) && end.position.y < at.y + .25f) return true;
            return NavMesh.SamplePosition(at, out end, 2.8f, NavMesh.AllAreas);
        }

        bool Visible(Vector3 destination, Transform target)
        {
            if (Mathf.Abs(destination.y-origin.y)>2.5f) return false;
            var eye = origin + Vector3.up * 1.45f;
            var aim = destination + Vector3.up * .45f;
            return !Physics.Linecast(eye,aim,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(target);
        }
    }
}
