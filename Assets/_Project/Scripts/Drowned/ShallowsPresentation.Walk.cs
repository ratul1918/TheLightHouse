using UnityEngine;

namespace TheLightHouse
{
    // The dead walk the way they walked when they were alive: a recorded walk of a real man, each boot set down
    // heel first on the ground it covers. What is wrong with them is that they stop when they are looked at.
    public sealed partial class ShallowsPresentation
    {
        readonly struct Manner
        {
            internal readonly Vector3 Spine, Neck;
            internal readonly StrideGait.Style Step;

            internal Manner(Vector3 spine, Vector3 neck, float stride, float width, float lift)
            {
                Spine = spine; Neck = neck;
                Step = new StrideGait.Style { Stride = stride, Pace = 1.3f, LeftAt = .98f, RightAt = .485f,
                    LeftDuty = .62f, RightDuty = .62f, LeftLift = lift, RightLift = lift, Width = width, Stand = .2f, Flat = .05f };
            }
        }

        // Five people, five small habits. Bend forward, turn and drop to a side, in degrees.
        static readonly Manner[] Walks =
        {
            new(new(3, 0, 0), new(2, 0, 4), 1.38f, .095f, .055f),    // Deckhand: a long, easy step.
            new(new(6, -3, -2), new(5, 3, 3), 1.34f, .11f, .05f),    // Fisherman: heavy in the back.
            new(new(-1, 3, 1), new(4, -3, -3), 1.32f, .115f, .05f),  // Merchant: upright.
            new(new(2, 1, 1), new(8, -2, -5), 1.22f, .08f, .05f),    // Passenger: short steps, eyes down.
            new(new(9, 0, 1), new(-3, 0, -2), 1.36f, .10f, .055f)    // Undead: bent under something.
        };

        [Tooltip("Seconds in which a body that has been seen lets its weight settle before it is still.")]
        [SerializeField, Min(.1f)] float settleSeconds = .5f;
        [SerializeField, Min(10)] float turnEase = 330;
        static AnimatorOverrideController living;
        AnimationClip mans, rest;
        bool human;
        float settling, turnSpeed, seenAt;
        int seenFrame = -9, seenLandings;

        void BindWalk()
        {
            if (!living) living = Resources.Load<AnimatorOverrideController>("DrownedWalk");
            gait = new StrideGait(transform, animator);
            human = living;
            if (!human) return;
            mans = living["Horror Walk"];
            rest = living["Horror Idle"];
            animator.runtimeAnimatorController = living;
        }

        // A standing man starts on whichever leg carries less.
        float FirstStep => phase > .5f ? .10f : .60f;

        /// <summary>He has been seen in the middle of a step. True until that boot is down.</summary>
        internal bool Completing()
        {
            if (!human || !playing || settling > 0 || pose != Walk) return false;
            if (Time.frameCount - seenFrame > 2) { seenAt = Time.time; seenLandings = gait.Landings; }
            seenFrame = Time.frameCount;
            return gait.Landings == seenLandings && Time.time - seenAt < .7f;
        }

        // Ease out of the walk into the stance, then hold it.
        bool SettleWalk()
        {
            if (!human || pose != Walk && pose != Retreat) return false;
            settling = settleSeconds;
            motion = Vector3.zero;
            ChangePose(Idle);
            return true;
        }

        void Plant()
        {
            float contact = .082f * strideScale;
            bool walking = pose == Walk || pose == Retreat;
            if (walking && resistance < .9f) gait.Walk(motion, Cycle, Gait, contact, Time.deltaTime);
            else if (pose == Idle && resistance < .9f) gait.Stand(Walks[build].Step.Width * strideScale, .2f, contact, Time.deltaTime, 0,
                playing && settling <= 0 ? .15f : .55f); // Under his eyes it keeps whatever stance it stopped in.
            else gait.Rest(contact, Time.deltaTime);
        }

        // A man leans into a turn and out of it. Only a toy starts at full speed.
        float TurnRate(float most)
        {
            if (!human) return most;
            float left = Quaternion.Angle(transform.rotation, facing);
            turnSpeed = Mathf.MoveTowards(turnSpeed, Mathf.Min(most, Mathf.Sqrt(2 * turnEase * left) + 4), turnEase * 1.3f * Time.deltaTime);
            return turnSpeed;
        }
    }
}
