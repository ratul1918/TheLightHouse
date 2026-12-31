using System;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// The long torn coat of the dead captain. Eight strips hang from his belt, two joints to a strip. They trail
    /// behind him as he walks, swing on when he stops, and the boots push them aside instead of passing through.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class CoatTails : MonoBehaviour
    {
        [Serializable]
        struct Strip
        {
            public Transform Top, Middle;
            public Vector3 Hem;          // end of the strip, in the space of its middle joint at rest
        }

        static readonly float[] Along = { .3f, .6f, 1 };
        struct Point { internal Vector3 At, Before; }

        [SerializeField] Strip[] strips = Array.Empty<Strip>();
        [SerializeField, Min(0)] float ankleHeight = .13f;
        [SerializeField, Range(0, 1)] float carried = .16f;
        [SerializeField, Range(0, 1)] float drag = .06f;
        [SerializeField, Min(0)] float weight = 5.5f;
        [SerializeField, Min(0)] float thigh = .135f, shin = .098f;

        Transform hips;
        readonly Transform[] knees = new Transform[2], legs = new Transform[2], boots = new Transform[2];
        Quaternion[] topRest, middleRest;
        Vector3[] topAt, middleAt;
        Point[] points;
        Vector3 last;
        float behind, seen = float.NegativeInfinity;

        /// <summary>Height of the ankle joint over the floor when the sole lies flat.</summary>
        internal float AnkleHeight => ankleHeight * transform.lossyScale.y;

        void Awake()
        {
            var rig = GetComponent<Animator>();
            hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            legs[0] = rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg); legs[1] = rig.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            knees[0] = rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg); knees[1] = rig.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            boots[0] = rig.GetBoneTransform(HumanBodyBones.LeftFoot); boots[1] = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            points = new Point[strips.Length * 2];
            topRest = Array.ConvertAll(strips, s => s.Top.localRotation);
            middleRest = Array.ConvertAll(strips, s => s.Middle.localRotation);
            topAt = Array.ConvertAll(strips, s => s.Top.localPosition);
            middleAt = Array.ConvertAll(strips, s => s.Middle.localPosition);
        }

        void OnEnable() => seen = float.NegativeInfinity;

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            bool fresh = Time.time - seen > .25f || (hips.position - last).sqrMagnitude > .8f;
            seen = Time.time;
            last = hips.position;
            // The coat hangs from the belt but falls straight down, however far he stoops.
            var hang = Quaternion.Slerp(hips.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up), Vector3.up), .65f);
            behind = fresh ? 0 : Mathf.Min(behind + Time.deltaTime, .05f);
            const float Step = 1 / 90f;
            int steps = fresh ? 1 : Mathf.FloorToInt(behind / Step);
            behind -= fresh ? 0 : steps * Step;
            float floor = transform.position.y + .03f;
            for (int i = 0; i < strips.Length; i++)
            {
                var strip = strips[i];
                strip.Top.localPosition = topAt[i];
                strip.Middle.localPosition = middleAt[i];
                Vector3 top = strip.Top.position;
                Vector3 scale = transform.lossyScale;
                Vector3 upper = Vector3.Scale(topRest[i] * middleAt[i], scale), lower = Vector3.Scale(topRest[i] * (middleRest[i] * strip.Hem), scale);
                Vector3 middleGoal = top + hang * upper, hemGoal = middleGoal + hang * lower;
                ref var middle = ref points[i * 2];
                ref var hem = ref points[i * 2 + 1];
                if (fresh) { middle.At = middle.Before = middleGoal; hem.At = hem.Before = hemGoal; }
                // Which way is out of the coat here.
                var outward = Vector3.ProjectOnPlane(top - hips.position, Vector3.up);
                if (outward.sqrMagnitude < 1e-5f) outward = -transform.forward;
                outward.Normalize();
                for (int s = 0; s < steps; s++)
                {
                    Fall(ref middle, middleGoal, carried * 1.8f);
                    Fall(ref hem, hemGoal, carried);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        // A raised thigh meets the cloth between the belt and the knee, not at either end.
                        foreach (float along in Along)
                        {
                            var cloth = Vector3.Lerp(top, middle.At, along);
                            middle.At += (Clear(cloth, outward) - cloth) / along;
                        }
                        middle.At = top + (middle.At - top).normalized * upper.magnitude;
                        var fold = Vector3.Lerp(middle.At, hem.At, .5f);
                        hem.At += (Clear(fold, outward) - fold) * 1.6f;
                        hem.At = Clear(hem.At, outward);
                        hem.At = middle.At + (hem.At - middle.At).normalized * lower.magnitude;
                        if (hem.At.y < floor) hem.At.y = floor;
                    }
                }
                var turn = Quaternion.FromToRotation(hang * upper, middle.At - top) * hang;
                strip.Top.rotation = turn * topRest[i];
                strip.Middle.rotation = Quaternion.FromToRotation(hang * lower, hem.At - middle.At) * hang * (topRest[i] * middleRest[i]);
            }

            void Fall(ref Point p, Vector3 goal, float stiff)
            {
                var speed = Vector3.ClampMagnitude((p.At - p.Before) * (1 - drag), .09f);
                p.Before = p.At;
                p.At += speed + Vector3.down * (weight * Step * Step);
                p.At += (goal - p.At) * (stiff * stiff);
            }

            Vector3 Clear(Vector3 at, Vector3 outward)
            {
                for (int side = 0; side < 2; side++)
                {
                    at = Push(at, outward, legs[side].position, knees[side].position, thigh);
                    at = Push(at, outward, knees[side].position, boots[side].position, shin);
                    // A leg flung out behind points along the cloth instead of across it, and has to carry it.
                    Vector3 knee = knees[side].position, boot = boots[side].position, half = (knee + boot) * .5f;
                    at = Push(at, outward, knee, knee, shin);
                    at = Push(at, outward, half, half, shin);
                    at = Push(at, outward, boot, boot, shin);
                }
                return at;
            }
        }

        static Vector3 Push(Vector3 at, Vector3 outward, Vector3 from, Vector3 to, float radius)
        {
            var along = to - from;
            float t = Vector3.Dot(at - from, along) / Mathf.Max(1e-5f, along.sqrMagnitude);
            if (t < -.15f || t > 1.25f) return at;
            var off = at - (from + along * Mathf.Clamp01(t));
            float depth = Vector3.Dot(off, outward), across = (off - outward * depth).sqrMagnitude;
            if (across >= radius * radius) return at;
            float edge = Mathf.Sqrt(radius * radius - across);
            // Cloth is outside the leg or against it. It is never allowed to settle on the inner side.
            return depth < edge ? at + outward * (edge - depth) : at;
        }
    }
}
