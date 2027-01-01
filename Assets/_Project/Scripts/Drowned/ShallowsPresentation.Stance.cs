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

        // One walk for each body, so a silhouette is known by how it moves. Lurch rolls the trunk over the
        // standing leg, Nod drops it at each landing, and the swings carry the arms against the legs.
        readonly struct Shamble
        {
            internal readonly Bearing Carriage;
            internal readonly StrideGait.Style Step;
            internal readonly float Lurch, Nod, LeftSwing, RightSwing, Jerk;

            internal Shamble(Bearing carriage, float stride, Vector2 duty, Vector2 lift, float width, float lurch, float nod, Vector2 swing, float jerk, float stand = .12f)
            {
                Carriage = carriage; Lurch = lurch; Nod = nod; LeftSwing = swing.x; RightSwing = swing.y; Jerk = jerk;
                Step = new StrideGait.Style { Stride = stride, Pace = 1.4f, LeftAt = .18f, RightAt = .77f,
                    LeftDuty = duty.x, RightDuty = duty.y, LeftLift = lift.x, RightLift = lift.y, Width = width, Stand = stand };
            }
        }

        static readonly Shamble[] Shambles =
        {
            // Deckhand: quick, broken, head thrown forward.
            new(new(new(4,0,0), new(-14,0,9), new(.16f,-1,.10f), new(.10f,-.90f,.55f), new(.20f,-1,-.12f), new(.02f,-1,.12f), Vector2.zero),
                1.34f, new(.56f,.60f), new(.13f,.08f), .10f, 5, 5, new(.34f,.20f), 1),
            // Fisherman: hauls a dead right leg behind him, that shoulder dropped.
            new(new(new(2,-9,-9), new(10,8,12), new(.30f,-.95f,.24f), new(.12f,-.95f,.40f), new(.10f,-1,-.10f), new(.02f,-1,.04f), Vector2.zero),
                1.42f, new(.70f,.52f), new(.10f,.004f), .13f, 9, 6, new(.24f,.06f), .1f),
            // Merchant: top-heavy, one arm useless, the other still asking.
            new(new(new(-6,8,4), new(12,-6,-8), new(.24f,-1,-.06f), new(.10f,-1,.02f), new(.20f,-.72f,.70f), new(.04f,-.30f,1), Vector2.zero),
                1.40f, new(.64f,.64f), new(.06f,.06f), .17f, 8, 3, new(.05f,.08f), 0),
            // Passenger: small steps, head on her shoulder, hands held in.
            new(new(new(-2,5,3), new(20,-6,-24), new(.08f,-1,.16f), new(-.16f,-1,.34f), new(.10f,-1,.08f), new(-.10f,-1,.26f), Vector2.zero),
                1.12f, new(.62f,.62f), new(.035f,.035f), .055f, 2.5f, 1.5f, new(.07f,.07f), .25f),
            // Undead: bent double, arms near the ground.
            new(new(new(30,0,3), new(-36,0,-6), new(.20f,-1,.10f), new(.06f,-1,.20f), new(.20f,-1,.18f), new(.06f,-1,.26f), Vector2.zero),
                1.50f, new(.60f,.60f), new(.15f,.12f), .15f, 6, 4, new(.30f,.30f), .5f, .03f)
        };

        [SerializeField, Range(0, 1)] float bearingStrength = .9f;
        [SerializeField, Range(0, 1)] float walkingBearing = .92f;
        float walkBlend;

        StrideGait.Style Gait
        {
            get
            {
                var step = human ? Walks[build].Step : Shambles[build].Step;
                step.Stride *= strideScale * Mathf.Lerp(.95f, 1.05f, phase);
                step.Width *= strideScale;
                return step;
            }
        }

        // Where the walking clip stands in its loop. It is the only clock the legs, arms and trunk share.
        float Cycle
        {
            get
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0) is var next && next.fullPathHash is var hash && (hash == Walk || hash == Retreat)) state = next;
                return Mathf.Repeat(state.normalizedTime, 1);
            }
        }

        float ClipRate(float speed, float reach)
        {
            var step = Gait;
            step.Stride *= reach;
            return Mathf.Clamp(StrideGait.Rate(step, speed) * walkLength, .08f, 9);
        }
        const int Joints = 15;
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
                HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
                HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.Head
            }) joints[k++] = animator.GetBoneTransform(bone);
            if (!joints[1]) joints[1] = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        // An observed figure is frozen and may not be animated this frame. Undo exactly what was added.
        void ReleaseStance()
        {
            ReleaseGrasp();
            if (!holding) return;
            holding = false;
            for (int i = 0; i < Joints; i++)
                if (joints[i] && joints[i].localRotation == held[i]) joints[i].localRotation = neutral[i];
        }

        void HoldStance()
        {
            if (!ready) return; // Off screen too, or a figure snaps into its stance as Daniel turns to it.
            bool walking = pose == Walk || pose == Retreat;
            if (playing || dawn)
            {
                bool standing = pose == Idle && !turning;
                float step = Time.deltaTime * 1.6f;
                bearingWeight = Mathf.MoveTowards(bearingWeight, pose == Reach || pose == Submerge ? 0 :
                    standing ? 1 : walkingBearing, step * 1.6f);
                walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1 : 0, step * 1.4f);
                footWeight = Mathf.MoveTowards(footWeight, standing && !dawn ? 1 : 0, step * 1.8f);
            }
            float weight = Mathf.SmoothStep(0, 1, bearingWeight) * bearingStrength;
            if (weight <= 0 && footWeight <= 0 && !Attacking) return;
            for (int i = 0; i < Joints; i++) if (joints[i]) neutral[i] = joints[i].localRotation;
            var b = Bearings[bearing];
            float mirror = phase > .5f ? -1 : 1, moving = Mathf.SmoothStep(0, 1, walkBlend), still = 1 - moving;
            var gaitOf = Shambles[build];
            var w = human ? new Bearing(Walks[build].Spine, Walks[build].Neck, default, default, default, default, default) : gaitOf.Carriage;
            // The left arm goes forward with the right boot.
            float beat = 2 * Mathf.PI * (Cycle - gaitOf.Step.LeftAt), sway = Mathf.Cos(beat);
            float twitch = gaitOf.Jerk * (Mathf.PerlinNoise(elapsed * 3.1f, phase * 40) - .5f);
            var spine = Vector3.Lerp(new(b.Spine.x, b.Spine.y * mirror, b.Spine.z * mirror), w.Spine, moving);
            var neck = Vector3.Lerp(new(b.Neck.x, b.Neck.y * mirror, b.Neck.z * mirror), w.Neck, moving);
            if (!human) spine += moving * new Vector3(gaitOf.Nod * Mathf.Cos(2 * beat) + 9 * twitch, -.7f * gaitOf.Lurch * sway, gaitOf.Lurch * Mathf.Sin(beat));
            if (!human) neck += moving * new Vector3(-.6f * gaitOf.Nod * Mathf.Cos(2 * beat - .5f), 26 * twitch, -.5f * gaitOf.Lurch * Mathf.Sin(beat - .4f) + 18 * twitch);
            Bend(joints[0], spine, weight);
            Bend(joints[1], neck, weight);
            bool swap = mirror < 0;
            Vector3 Swing(float amount, float late) => new(0, 0, moving * amount * (Mathf.Cos(beat - late) + twitch));
            // His own arms swing against his legs while he walks.
            float arms = human ? weight * still : weight;
            Aim(joints[2], joints[3], leftBoot ? joints[3].GetChild(0) : null,
                (swap ? b.RightArm : b.LeftArm) * still + w.LeftArm * moving + Swing(-gaitOf.LeftSwing, .25f),
                (swap ? b.RightForearm : b.LeftForearm) * still + w.LeftForearm * moving + Swing(-1.3f * gaitOf.LeftSwing, .7f), -1, arms);
            Aim(joints[4], joints[5], rightBoot ? joints[5].GetChild(0) : null,
                (swap ? b.LeftArm : b.RightArm) * still + w.RightArm * moving + Swing(gaitOf.RightSwing, .25f),
                (swap ? b.LeftForearm : b.RightForearm) * still + w.RightForearm * moving + Swing(1.3f * gaitOf.RightSwing, .7f), 1, arms);
            Roll(joints[3], joints[12], -1, weight);
            Roll(joints[5], joints[13], 1, weight);
            // Thick trousers and a spread coat fill the space where a thin man's hand would hang.
            float room = (build == 1 ? .235f : .17f) * strideScale;
            Clear(2, 6, -1, room, weight);
            Clear(4, 9, 1, room, weight);
            if (footWeight > 0 && !human)
            {
                float stand = Mathf.SmoothStep(0, 1, footWeight) * bearingStrength;
                Gather(6, b.Feet, mirror, stand);
                Gather(9, b.Feet, -mirror, stand);
            }
            Attack();
            for (int i = 0; i < Joints; i++) if (joints[i]) held[i] = joints[i].localRotation;
            holding = true;
        }

        void Bend(Transform bone, Vector3 degrees, float weight)
        {
            if (!bone) return;
            bone.rotation = Quaternion.AngleAxis(degrees.y * weight, transform.up) *
                Quaternion.AngleAxis(degrees.z * weight, transform.forward) *
                Quaternion.AngleAxis(degrees.x * weight, transform.right) * bone.rotation;
        }

        // The trunk carries the arms with it, except for the pull of gravity on a hanging one.
        void Aim(Transform upper, Transform lower, Transform wrist, Vector3 arm, Vector3 forearm, float side, float weight) =>
            StrideGait.Hang(transform, upper, lower, wrist, side, arm, forearm, weight);

        // A slack hand hangs with its thumb forward. The clip turned some palms out like a beggar's.
        void Roll(Transform lower, Transform hand, float side, float weight)
        {
            if (!lower || !hand) return;
            var along = (hand.position - lower.position).normalized;
            var thumb = Vector3.ProjectOnPlane(build < 2 ? hand.right * side : -hand.forward, along);
            var rest = Vector3.ProjectOnPlane(transform.forward * .85f - transform.right * (side * .5f), along);
            float turn = Vector3.SignedAngle(thumb, rest, along) * weight;
            lower.rotation = Quaternion.AngleAxis(turn * .55f, along) * lower.rotation;
            hand.rotation = Quaternion.AngleAxis(turn * .45f, along) * hand.rotation;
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
