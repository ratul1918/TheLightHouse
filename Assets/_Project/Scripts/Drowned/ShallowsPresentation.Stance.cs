using UnityEngine;

namespace TheLightHouse
{
    public sealed partial class ShallowsPresentation
    {
        // Every figure plays the same idle clip. Each keeps its own way of standing on top of it.
        readonly struct Bearing
        {
            internal readonly Vector3 Spine, Neck, LeftArm, LeftForearm, RightArm, RightForearm;
            internal readonly Vector2 Feet; // width scale, metres the leading boot sits forward

            internal Bearing(Vector3 spine, Vector3 neck, Vector3 leftArm, Vector3 leftForearm,
                Vector3 rightArm, Vector3 rightForearm, Vector2 feet)
            {
                Spine = spine; Neck = neck; Feet = feet;
                LeftArm = leftArm; LeftForearm = leftForearm;
                RightArm = rightArm; RightForearm = rightForearm;
            }
        }

        // Spine and neck: bend forward, turn left or right, drop to a side, in degrees.
        // Arms: outward, up and forward. The outward axis is mirrored for the left arm.
        static readonly Bearing[] Bearings =
        {
            // Hung from the shoulders, chin on the chest.
            new(new(15,0,2), new(26,4,-5), new(.10f,-1,.16f), new(.02f,-1,.22f), new(.10f,-1,.12f), new(.02f,-1,.18f), new(.52f,.03f)),
            // One hand still feeling for a rail.
            new(new(7,-14,-3), new(4,10,8), new(.18f,-.62f,.78f), new(.04f,-.12f,1), new(.12f,-1,-.06f), new(.06f,-1,.10f), new(.62f,.12f)),
            // Head back, listening for the song.
            new(new(-8,6,-3), new(-21,-10,14), new(.16f,-1,-.12f), new(.10f,-1,.04f), new(.14f,-1,-.16f), new(.08f,-1,.02f), new(.58f,-.05f)),
            // Broken over one hip.
            new(new(9,8,15), new(6,-6,-22), new(.05f,-1,.05f), new(0,-1,.12f), new(.30f,-.95f,.20f), new(-.35f,-.75f,.55f), new(.70f,.08f)),
            // Holding its own throat and ribs.
            new(new(12,-5,-4), new(14,8,6), new(.16f,-.95f,.24f), new(-.75f,.05f,.55f), new(.22f,-.80f,.45f), new(-.62f,.80f,.30f), new(.48f,-.04f)),
            // Turned away, looking back over the shoulder.
            new(new(3,22,3), new(2,-34,-6), new(.20f,-1,.10f), new(.10f,-1,.24f), new(.12f,-1,.04f), new(.04f,-1,.16f), new(.66f,-.12f))
        };

        [SerializeField, Range(0, 1)] float bearingStrength = .9f;
        [SerializeField, Range(0, 1)] float walkingBearing = .32f;
        const int Joints = 12;
        readonly Transform[] joints = new Transform[Joints];
        readonly Quaternion[] neutral = new Quaternion[Joints], held = new Quaternion[Joints];
        bool holding;
        int bearing;
        float bearingWeight = 1, footWeight = 1;

        void BindStance(string figureId)
        {
            int dash = figureId?.LastIndexOf('-') ?? -1;
            int.TryParse(dash < 0 ? "0" : figureId[(dash + 1)..], out int number);
            // Offset each group so the shore and the courtyard do not repeat the same order.
            int group = 0;
            for (int i = 0; i < dash; i++) group += figureId[i];
            bearing = Mathf.Abs(number + group) % Bearings.Length;
            int k = 0;
            foreach (var bone in new[]
            {
                HumanBodyBones.Spine, HumanBodyBones.Neck,
                HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
                HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
            }) joints[k++] = animator.GetBoneTransform(bone);
            if (!joints[1]) joints[1] = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        // An observed figure is frozen and may not be animated this frame. Undo exactly what was added.
        void ReleaseStance()
        {
            if (!holding) return;
            holding = false;
            for (int i = 0; i < Joints; i++)
                if (joints[i] && joints[i].localRotation == held[i]) joints[i].localRotation = neutral[i];
        }

        void HoldStance()
        {
            if (!ready) return; // Off screen too, or a figure snaps into its stance as Daniel turns to it.
            if (playing || dawn)
            {
                bool standing = pose == Idle && !turning;
                float step = Time.deltaTime * 1.6f;
                bearingWeight = Mathf.MoveTowards(bearingWeight, pose == Reach || pose == Submerge || dawn ? 0 :
                    standing ? 1 : walkingBearing, step);
                footWeight = Mathf.MoveTowards(footWeight, standing && !dawn ? 1 : 0, step * 1.8f);
            }
            float weight = Mathf.SmoothStep(0, 1, bearingWeight) * bearingStrength;
            if (weight <= 0 && footWeight <= 0) return;
            for (int i = 0; i < Joints; i++) if (joints[i]) neutral[i] = joints[i].localRotation;
            var b = Bearings[bearing];
            float mirror = phase > .5f ? -1 : 1;
            Bend(joints[0], b.Spine, weight, mirror);
            Bend(joints[1], b.Neck, weight, mirror);
            bool swap = mirror < 0;
            Aim(joints[2], joints[3], leftBoot ? joints[3].GetChild(0) : null, swap ? b.RightArm : b.LeftArm, swap ? b.RightForearm : b.LeftForearm, -1, weight);
            Aim(joints[4], joints[5], rightBoot ? joints[5].GetChild(0) : null, swap ? b.LeftArm : b.RightArm, swap ? b.LeftForearm : b.RightForearm, 1, weight);
            // Thick trousers and a spread coat fill the space where a thin man's hand would hang.
            float room = (build == 1 ? .235f : .17f) * strideScale;
            Clear(2, 6, -1, room, weight);
            Clear(4, 9, 1, room, weight);
            if (footWeight > 0)
            {
                float stand = Mathf.SmoothStep(0, 1, footWeight) * bearingStrength;
                Gather(6, b.Feet, mirror, stand);
                Gather(9, b.Feet, -mirror, stand);
            }
            for (int i = 0; i < Joints; i++) if (joints[i]) held[i] = joints[i].localRotation;
            holding = true;
        }

        void Bend(Transform bone, Vector3 degrees, float weight, float mirror)
        {
            if (!bone) return;
            bone.rotation = Quaternion.AngleAxis(degrees.y * mirror * weight, transform.up) *
                Quaternion.AngleAxis(degrees.z * mirror * weight, transform.forward) *
                Quaternion.AngleAxis(degrees.x * weight, transform.right) * bone.rotation;
        }

        void Aim(Transform upper, Transform lower, Transform wrist, Vector3 arm, Vector3 forearm, float side, float weight)
        {
            if (!upper || !lower || !wrist) return;
            // The trunk carries the arms with it, except for the pull of gravity on a hanging one.
            Vector3 World(Vector3 v) => transform.right * (v.x * side) + transform.up * v.y + transform.forward * v.z;
            upper.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(lower.position - upper.position, World(arm)), weight) * upper.rotation;
            lower.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(wrist.position - lower.position, World(forearm)), weight) * lower.rotation;
        }

        // Swing a hanging arm out from the shoulder until its hand no longer passes through the thigh.
        void Clear(int arm, int thigh, float side, float room, float weight)
        {
            var upper = joints[arm]; var leg = joints[thigh];
            if (!upper || !leg || !joints[arm + 1] || joints[arm + 1].childCount == 0) return;
            var wrist = joints[arm + 1].GetChild(0).position;
            var from = wrist - leg.position;
            if (Vector3.Dot(from, transform.up) > .16f || Mathf.Abs(Vector3.Dot(from, transform.forward)) > .30f) return;
            float missing = room - Vector3.Dot(from, transform.right) * side;
            float drop = Vector3.Dot(upper.position - wrist, transform.up);
            if (missing <= 0 || drop < .2f) return;
            float turn = Mathf.Min(24, Mathf.Atan2(missing, drop) * Mathf.Rad2Deg) * Mathf.Clamp01(weight / .28f);
            upper.rotation = Quaternion.AngleAxis(turn * side, transform.forward) * upper.rotation;
        }

        void Gather(int thigh, Vector2 feet, float lead, float weight)
        {
            var foot = joints[thigh + 2];
            if (!joints[thigh] || !joints[thigh + 1] || !foot) return;
            float across = Vector3.Dot(foot.position - transform.position, transform.right);
            var shift = transform.right * (across * (feet.x - 1)) + transform.forward * (feet.y * lead);
            CraneFootPlant.SolveLimb(joints[thigh], joints[thigh + 1], foot, foot.position + shift * weight, transform.forward);
        }
    }
}
