using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// Places the boots of a walking body. A planted boot is fixed to the world until its swing begins, and the
    /// stride length sets the clip rate, so the feet cover exactly the ground the body covers at any speed.
    /// The clip still supplies the hips, the trunk and the roll of each boot.
    /// </summary>
    internal sealed class StrideGait
    {
        internal struct Style
        {
            internal float Stride;            // metres in two steps at the reference pace
            internal float Pace;              // reference pace, metres a second
            internal float LeftAt, RightAt;   // clip time at which each boot lands
            internal float LeftDuty, RightDuty, LeftLift, RightLift, Width;
            internal float Stand;             // how far the hips may rise to straighten a clip that crouches
            internal float Flat;              // how far the clip carries a flat boot above the floor
            internal bool Heel;               // roll the boot from heel to toe here rather than in the clip
        }

        sealed class Foot
        {
            internal Transform Thigh, Shin, Ankle;
            internal Vector3 At, From;
            internal bool Planted;
            internal HumanLeg Human;
            internal float Pitch, Heading, Turned, Step, Duty;
        }

        readonly int mask = CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned", "Enemy", "Stalker");
        readonly Transform actor, hips;
        readonly Foot left, right;
        bool heel;
        float weight, sink, stand, flat, last = float.NegativeInfinity;
        Vector3 root;

        internal bool Active => weight > 0;
        /// <summary>Counts the boots as they land, so a footstep can be heard when it is seen.</summary>
        internal int Landings { get; private set; }
        internal Vector3 Landed { get; private set; }

        internal StrideGait(Transform actor, Animator rig, bool human = false)
        {
            this.actor = actor;
            hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            Foot Leg(HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones ankle) => new()
                { Thigh = rig.GetBoneTransform(thigh), Shin = rig.GetBoneTransform(shin), Ankle = rig.GetBoneTransform(ankle) };
            left = Leg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            right = Leg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            if (!human) return;
            left.Human = HumanLeg.Measure(rig, true);
            right.Human = HumanLeg.Measure(rig, false);
        }

        internal bool Human => left.Human != null && right.Human != null;

        internal static float Length(in Style style, float speed) =>
            style.Stride * Mathf.Lerp(.5f, 1, Mathf.InverseLerp(0, style.Pace, speed)) * Mathf.Max(1, Mathf.Sqrt(speed / style.Pace));

        /// <summary>Walk cycles a second that carry the body this fast without a slip.</summary>
        internal static float Rate(in Style style, float speed) => speed / Mathf.Max(.2f, Length(style, speed));

        internal void Clear() { weight = sink = 0; last = float.NegativeInfinity; }

        internal void Walk(Vector3 velocity, float cycle, Style style, float contact, float delta)
        {
            velocity.y = 0;
            float speed = velocity.magnitude;
            if (!hips || !left.Ankle || !right.Ankle || delta <= 0) return;
            if (speed < .02f) { Rest(contact, delta); return; }
            bool fresh = Time.time - last > .2f || (actor.position - root).sqrMagnitude > .36f;
            last = Time.time;
            root = actor.position;
            weight = fresh ? 1 : Mathf.MoveTowards(weight, 1, delta * 7);
            stand = style.Stand;
            flat = style.Flat;
            heel = style.Heel && Human;
            left.Step = right.Step = 0;
            left.Heading = right.Heading = actor.eulerAngles.y;
            float length = Length(style, speed);
            Place(left, -1, cycle - style.LeftAt, style.LeftDuty, style.LeftLift, fresh);
            Place(right, 1, cycle - style.RightAt, style.RightDuty, style.RightLift, fresh);
            Solve(contact, delta);

            void Place(Foot foot, float side, float phase, float duty, float lift, bool reset)
            {
                phase = Mathf.Repeat(phase, 1);
                // A running stride is longer than the leg can hold on the ground, and the last of it dragged.
                // The boot leaves early instead, which is what a run is.
                if (!heel)
                {
                    float leg = ((foot.Shin.position - foot.Thigh.position).magnitude + (foot.Ankle.position - foot.Shin.position).magnitude) * .985f;
                    float drop = Mathf.Max(0, foot.Thigh.position.y - actor.position.y - contact - .05f);
                    float hold = 2 * Mathf.Sqrt(Mathf.Max(.03f, leg * leg - drop * drop)) / length;
                    float held = Mathf.Clamp(hold, .22f, duty);
                    foot.Duty = reset || foot.Duty <= 0 ? held : Mathf.Lerp(foot.Duty, held, 1 - Mathf.Exp(-5 * delta));
                    duty = Mathf.Min(duty, foot.Duty);
                }
                foot.Pitch = phase < duty
                    ? Mathf.Lerp(-17, 0, phase / duty / .16f) + 33 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.60f, 1, phase / duty))
                    : Mathf.Lerp(33, -17, Mathf.SmoothStep(0, 1, (phase - duty) / (1 - duty) / .88f));
                Vector3 way = velocity / speed, line = actor.position + actor.right * (side * style.Width) + actor.forward * (heel ? foot.Human.Ahead : 0);
                Vector3 Ideal(float p) => line + way * (length * (duty * .5f - p));
                if (phase < duty)
                {
                    var ideal = Ideal(phase);
                    if (reset) foot.At = ideal;
                    // A sharp turn or a sudden stop carries the body away from its boot. Let it give rather than tear.
                    var off = Vector3.ProjectOnPlane(foot.At - ideal, Vector3.up);
                    if (off.magnitude > .34f) foot.At -= off.normalized * (off.magnitude - .34f);
                    foot.At.y = Floor(foot.At);
                    if (!foot.Planted && !reset) { Landings++; Landed = foot.At; }
                    foot.Planted = true;
                    return;
                }
                float through = (phase - duty) / (1 - duty);
                if (foot.Planted || reset) foot.From = reset ? Ideal(duty) : foot.At;
                foot.Planted = false;
                float left = (1 - phase) * length / speed;
                var landing = line + velocity * left + way * (length * duty * .5f);
                float ease = through * through * (3 - 2 * through);
                var at = Vector3.Lerp(foot.From, landing, ease);
                float from = Floor(foot.From), to = Floor(landing);
                at.y = Mathf.Lerp(from, to, ease) + lift * Mathf.Sin(Mathf.PI * Mathf.Pow(through, .8f)) + Mathf.Abs(to - from) * .5f * Mathf.Sin(Mathf.PI * through);
                foot.At = at;
            }
        }

        /// <summary>Gives the legs back to the clip once the body has stopped.</summary>
        internal void Rest(float contact, float delta)
        {
            if (weight <= 0) return;
            weight = Mathf.MoveTowards(weight, 0, delta * 4);
            Solve(contact, delta);
        }

        /// <summary>
        /// A man standing. Both boots stay where they are, the knees are nearly straight, and he takes a small step
        /// when he has turned or drifted too far from them.
        /// </summary>
        internal void Stand(float width, float rise, float contact, float delta, float over = 0, float slack = .15f)
        {
            if (!hips || !left.Ankle || !right.Ankle || delta <= 0) return;
            flat = over;
            bool fresh = Time.time - last > .2f || (actor.position - root).sqrMagnitude > .36f;
            last = Time.time;
            root = actor.position;
            weight = Mathf.MoveTowards(fresh ? 0 : weight, 1, delta * 5);
            stand = rise;
            heel = Human;
            float yaw = actor.eulerAngles.y;
            Shift(left, right, -1);
            Shift(right, left, 1);
            Solve(contact, delta);

            void Shift(Foot foot, Foot other, float side)
            {
                var home = actor.position + actor.right * (side * width) + actor.forward * ((heel ? foot.Human.Ahead : 0) + side * .045f);
                if (fresh) { foot.At = home; foot.Heading = yaw; foot.Step = 0; }
                if (foot.Step <= 0 && other.Step <= 0 && (!foot.Planted || Vector3.ProjectOnPlane(foot.At - home, Vector3.up).sqrMagnitude > slack * slack ||
                    Mathf.Abs(Mathf.DeltaAngle(foot.Heading, yaw)) > 24))
                {
                    foot.From = foot.At;
                    foot.Turned = foot.Heading;
                    foot.Step = .001f;
                }
                foot.Pitch = Mathf.MoveTowards(foot.Pitch, 0, delta * 130);
                foot.Planted = foot.Step <= 0;
                if (foot.Planted) { foot.At.y = Floor(foot.At); return; }
                foot.Step = Mathf.Min(1, foot.Step + delta / .42f);
                float ease = Mathf.SmoothStep(0, 1, foot.Step);
                foot.At = Vector3.Lerp(foot.From, home, ease);
                foot.At.y = Mathf.Lerp(foot.From.y, Floor(home), ease) + .045f * Mathf.Sin(Mathf.PI * foot.Step);
                foot.Heading = Mathf.LerpAngle(foot.Turned, yaw, ease);
                foot.Pitch = 13 * Mathf.Sin(Mathf.PI * foot.Step) * (1 - foot.Step);
                if (foot.Step < 1) return;
                foot.Step = 0;
                foot.Planted = true;
                Landings++;
                Landed = foot.At;
            }
        }

        void Solve(float contact, float delta)
        {
            float ease = Mathf.SmoothStep(0, 1, weight), need = -1;
            if (heel) HumanLeg.Carry(hips, actor, left.Human, right.Human, ease);
            Vector3 leftGoal = Goal(left), rightGoal = Goal(right);
            // Bend the standing knee rather than lift its boot when a stride is longer than the leg.
            foreach (var (foot, goal) in new[] { (left, leftGoal), (right, rightGoal) })
            {
                if (!foot.Planted) continue;
                float leg = heel ? foot.Human.Reach * 1.02f : ((foot.Shin.position - foot.Thigh.position).magnitude + (foot.Ankle.position - foot.Shin.position).magnitude) * .992f;
                var reach = goal - foot.Thigh.position;
                float across = new Vector2(reach.x, reach.z).magnitude;
                if (across < leg) need = Mathf.Max(need, -reach.y - Mathf.Sqrt(leg * leg - across * across));
            }
            sink = Mathf.Lerp(sink, Mathf.Clamp(need, -stand, .08f), 1 - Mathf.Exp((flat > 0 ? -26 : -14) * delta));
            hips.position -= Vector3.up * (sink * ease);
            Bend(left, leftGoal);
            Bend(right, rightGoal);

            Vector3 Goal(Foot foot)
            {
                if (heel) return foot.At + Vector3.up * foot.Human.Sole + foot.Human.Roll(foot.Pitch, Quaternion.Euler(0, foot.Heading, 0));
                // The clip rolls the boot from heel to toe. Keep the height that roll needs.
                float roll = Mathf.Clamp(foot.Ankle.position.y - actor.position.y - contact - flat, 0, .13f);
                return foot.At + Vector3.up * (contact + roll * (flat > 0 ? 1 : foot.Planted ? .55f : .8f));
            }
            void Bend(Foot foot, Vector3 goal)
            {
                if (heel) foot.Human.Solve(goal, Quaternion.Euler(0, foot.Heading, 0), Quaternion.Euler(foot.Pitch, 0, 0), ease);
                else CraneFootPlant.SolveLimb(foot.Thigh, foot.Shin, foot.Ankle, Vector3.Lerp(foot.Ankle.position, goal, ease), actor.forward);
            }
        }

        float Floor(Vector3 point) =>
            Physics.Raycast(new Vector3(point.x, actor.position.y + .55f, point.z), Vector3.down, out var hit, 1.15f, mask, QueryTriggerInteraction.Ignore) &&
            hit.normal.y > .5f ? hit.point.y : actor.position.y;

        /// <summary>Hangs or raises an arm. Directions are outward, up and forward; the outward axis mirrors for the left.</summary>
        internal static void Hang(Transform actor, Transform upper, Transform lower, Transform wrist, float side, Vector3 arm, Vector3 forearm, float weight)
        {
            if (!upper || !lower || !wrist || weight <= 0) return;
            Vector3 World(Vector3 v) => actor.right * (v.x * side) + actor.up * v.y + actor.forward * v.z;
            upper.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(lower.position - upper.position, World(arm)), weight) * upper.rotation;
            lower.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(wrist.position - lower.position, World(forearm)), weight) * lower.rotation;
        }
    }
}
