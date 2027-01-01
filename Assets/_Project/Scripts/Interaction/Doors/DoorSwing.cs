using UnityEngine;

namespace TheLightHouse
{
    internal sealed class DoorSwing
    {
        private const float SampleAngle = 5f;
        private const float JointTolerance = .025f;
        private readonly Door door;
        private readonly BoxCollider leaf;
        private readonly Quaternion closed;
        private readonly Collider[] nearby = new Collider[32];

        public Vector3 ClosedCenter { get; }
        public Vector3 ClosedNormal { get; }
        public Vector3 HalfSize { get; }
        public Quaternion ClosedOrientation { get; }
        public string Blocker { get; private set; }
        private Quaternion WorldClosed => door.transform.parent ? door.transform.parent.rotation * closed : closed;

        public DoorSwing(Door door, BoxCollider leaf, Quaternion closed)
        {
            this.door = door;
            this.leaf = leaf;
            this.closed = closed;
            var pivot = door.transform;
            Quaternion correction = WorldClosed * Quaternion.Inverse(pivot.rotation);
            Vector3 center = leaf.transform.TransformPoint(leaf.center);
            ClosedCenter = pivot.position + correction * (center - pivot.position);
            ClosedNormal = WorldClosed * Vector3.forward;
            HalfSize = Vector3.Scale(leaf.size * .5f, leaf.transform.lossyScale);
            ClosedOrientation = correction * leaf.transform.rotation;
        }

        public int DirectionAwayFrom(Vector3 opener)
        {
            Vector3 motion = Vector3.Cross(WorldClosed * Vector3.up, ClosedCenter - door.transform.position);
            return Vector3.Dot(motion, opener - ClosedCenter) > 0f ? -1 : 1;
        }

        /// <summary>A leaf on its way open shoves the dead aside. It never shuts through them.</summary>
        public bool IsClear(float from, float to, bool opening = false)
        {
            Blocker = null;
            int samples = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / SampleAngle));
            for (int index = 1; index <= samples; index++)
                if (!PoseClear(Mathf.Lerp(from, to, index / (float)samples), opening)) return false;
            return true;
        }

        private bool PoseClear(float angle, bool opening)
        {
            Quaternion swing = Quaternion.AngleAxis(angle, WorldClosed * Vector3.up);
            Vector3 center = door.transform.position + swing * (ClosedCenter - door.transform.position);
            Quaternion orientation = swing * ClosedOrientation;
            int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Props", "Viewmodel", "Triggers");
            if (opening) mask &= ~LayerMask.GetMask("Drowned");
            int count = Physics.OverlapBoxNonAlloc(center, HalfSize, nearby, orientation, mask, QueryTriggerInteraction.Ignore);
            var hits = nearby;
            if (count == nearby.Length)
            {
                hits = Physics.OverlapBox(center, HalfSize, orientation, mask, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            Vector3 offset = Vector3.Scale(leaf.center, leaf.transform.lossyScale);
            for (int i = 0; i < count; i++)
            {
                var other = hits[i];
                if (other.transform.IsChildOf(door.transform)) continue;
                if (other is CharacterController || other.CompareTag("Player") || other.GetComponentInParent<StalkerAI>())
                {
                    Blocker = other.name;
                    return false;
                }
                if (!Physics.ComputePenetration(leaf, center - orientation * offset, orientation,
                    other, other.transform.position, other.transform.rotation, out _, out float penetration)) continue;
                if (penetration <= JointTolerance) continue;
                Vector3 hinge = door.transform.position;
                hinge.y = center.y;
                bool jamb = other.name.Contains("Jamb") || other.name.Contains("Reveal") || other.name.Contains("pier");
                if (jamb && penetration <= HalfSize.z * 1.35f &&
                    (other.ClosestPoint(hinge) - hinge).sqrMagnitude <= .12f * .12f) continue;
                if (!Physics.ComputePenetration(leaf, ClosedCenter - ClosedOrientation * offset, ClosedOrientation,
                    other, other.transform.position, other.transform.rotation, out _, out float closedDepth) ||
                    penetration > closedDepth + JointTolerance)
                {
                    Blocker = other.name;
                    return false;
                }
            }
            return true;
        }
    }
}
