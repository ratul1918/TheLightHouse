using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// One of old Crane's legs, measured in the pose his coat was bound in. His knee joints sit well inside the
    /// trouser legs and his foot joint sits under the ball of the boot, so a leg with straight bones looks bowed and
    /// a boot placed by its joint hangs in the air. Everything here is measured against the leg you can see.
    /// </summary>
    internal sealed class HumanLeg
    {
        readonly Transform thigh, shin, foot;
        readonly Quaternion thighRest, shinRest, footRest;
        readonly Vector3 thighLine, shinLine;
        readonly float inward, side, heel;

        /// <summary>From hip to foot joint when the leg you can see is straight.</summary>
        internal readonly float Reach;
        /// <summary>The foot joint above the floor, and ahead of the body, when he stands.</summary>
        internal readonly float Sole, Ahead;
        internal readonly float Thigh, Shin;
        internal Vector3 Hip => thigh.position;
        internal Vector3 End => foot.position;

        HumanLeg(Animator rig, bool left, Matrix4x4[] binds, int[] bones, float scale)
        {
            side = left ? -1 : 1;
            thigh = rig.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            shin = rig.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            foot = rig.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            Matrix4x4 a = binds[bones[0]].inverse, b = binds[bones[1]].inverse, c = binds[bones[2]].inverse;
            Vector3 hip = a.GetColumn(3), knee = b.GetColumn(3), end = c.GetColumn(3);
            thighRest = a.rotation;
            shinRest = b.rotation;
            footRest = c.rotation;
            thighLine = knee - hip;
            shinLine = end - knee;
            Thigh = thighLine.magnitude * scale;
            Shin = shinLine.magnitude * scale;
            Reach = Vector3.Distance(hip, end) * scale;
            var off = Vector3.ProjectOnPlane(knee - hip, end - hip) * scale;
            inward = Mathf.Max(0, -off.x * side);
            Sole = end.y * scale + .004f;
            Ahead = end.z * scale;
            heel = Ahead + .08f * scale;
        }

        /// <summary>Null when the body was not bound upright and facing forward.</summary>
        internal static HumanLeg Measure(Animator rig, bool left)
        {
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!skin.sharedMesh) continue;
                var bones = skin.bones;
                int At(HumanBodyBones bone) => System.Array.IndexOf(bones, rig.GetBoneTransform(bone));
                var legs = left ? new[] { At(HumanBodyBones.LeftUpperLeg), At(HumanBodyBones.LeftLowerLeg), At(HumanBodyBones.LeftFoot) }
                    : new[] { At(HumanBodyBones.RightUpperLeg), At(HumanBodyBones.RightLowerLeg), At(HumanBodyBones.RightFoot) };
                if (System.Array.IndexOf(legs, -1) >= 0) continue;
                var leg = new HumanLeg(rig, left, skin.sharedMesh.bindposes, legs, rig.GetBoneTransform(HumanBodyBones.Hips).lossyScale.y);
                return leg.thighLine.y < 0 && leg.shinLine.y < 0 ? leg : null;
            }
            return null;
        }

        /// <summary>The boot turns over its toe as the heel leaves, and over its heel as it lands.</summary>
        internal Vector3 Roll(float pitch, Quaternion heading)
        {
            float tilt = pitch * Mathf.Deg2Rad;
            return pitch > 0 ? Vector3.up * (.045f * Mathf.Sin(tilt))
                : Vector3.up * (-heel * Mathf.Sin(tilt)) - heading * Vector3.forward * (heel * (1 - Mathf.Cos(tilt)));
        }

        /// <summary>His clips carry the pelvis behind his boots, as if he were about to sit. Bring it over them.</summary>
        internal static void Carry(Transform hips, Transform actor, HumanLeg left, HumanLeg right, float weight)
        {
            hips.rotation = Quaternion.AngleAxis(-6 * weight, actor.right) * hips.rotation;
            float behind = Vector3.Dot((left.Hip + right.Hip) * .5f - actor.position, actor.forward);
            hips.position += actor.forward * (Mathf.Clamp(.035f - behind, -.05f, .2f) * weight);
        }

        internal void Solve(Vector3 goal, Quaternion heading, Quaternion sole, float weight)
        {
            if (weight <= 0) return;
            Quaternion oldThigh = thigh.localRotation, oldShin = shin.localRotation, oldFoot = foot.localRotation;
            Vector3 line = goal - thigh.position, axis = line.normalized, right = heading * Vector3.right;
            float length = Mathf.Clamp(line.magnitude, Mathf.Abs(Thigh - Shin) + .01f, Mathf.Min(Thigh + Shin - .003f, Reach * 1.025f));
            float along = (Thigh * Thigh - Shin * Shin + length * length) / (2 * length);
            float across = Mathf.Sqrt(Mathf.Max(0, Thigh * Thigh - along * along));
            // The joint always lies this far inside the knee you can see. Whatever bend is left goes forward.
            float inside = Mathf.Min(inward, across * .88f), front = Mathf.Sqrt(Mathf.Max(0, across * across - inside * inside));
            Vector3 fore = Vector3.Cross(axis, right).normalized, lateral = Vector3.Cross(fore, axis).normalized;
            if (Vector3.Dot(lateral, right) < 0) lateral = -lateral;
            var knee = thigh.position + axis * along + fore * front - lateral * (side * inside);
            thigh.rotation = Quaternion.FromToRotation(heading * thighLine, knee - thigh.position) * heading * thighRest;
            shin.rotation = Quaternion.FromToRotation(heading * shinLine, thigh.position + axis * length - shin.position) * heading * shinRest;
            foot.rotation = heading * sole * footRest;
            if (weight >= 1) return;
            thigh.localRotation = Quaternion.Slerp(oldThigh, thigh.localRotation, weight);
            shin.localRotation = Quaternion.Slerp(oldShin, shin.localRotation, weight);
            foot.localRotation = Quaternion.Slerp(oldFoot, foot.localRotation, weight);
        }
    }
}
