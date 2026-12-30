using UnityEngine;

namespace TheLightHouse
{
    // The reach, the hold and the blows on a door. All of it is laid over whatever the body was doing,
    // so a figure that stands frozen under Daniel's eyes can still take hold of him.
    public sealed partial class ShallowsPresentation
    {
        Vector3 graspAt, graspShift, faceAxis = Vector3.forward;
        float graspReach, graspLunge, pound, blow;
        bool grasping, pounding;

        /// <summary>Raises both arms toward a face. Lunge carries the body in until it holds him.</summary>
        internal void Grasp(Vector3 face, float reach, float lunge)
        {
            if (!ready || dawn) return;
            grasping = true;
            graspAt = face;
            graspReach = reach;
            graspLunge = lunge;
            var toward = Vector3.ProjectOnPlane(face - transform.position, Vector3.up);
            if (toward.sqrMagnitude < .01f) return;
            facing = Quaternion.LookRotation(toward);
            turning = false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, (lunge > 0 ? 620 : 190) * Time.deltaTime);
        }

        internal void LetGo() => grasping = false;

        internal Vector3 FacePoint => head ? head.position + transform.up * .08f : transform.position + Vector3.up * 1.5f;

        void ReleaseGrasp()
        {
            if (graspShift != Vector3.zero) transform.position -= graspShift;
            graspShift = Vector3.zero;
        }

        void Attack()
        {
            if (!grasping) graspReach = Mathf.MoveTowards(graspReach, 0, Time.deltaTime * 2.6f);
            if (!grasping) graspLunge = Mathf.MoveTowards(graspLunge, 0, Time.deltaTime * 3.2f);
            if (graspReach > 0) TakeHold();
            pound = Mathf.MoveTowards(pound, pounding && !grasping && !dawn ? 1 : 0, Time.deltaTime * 1.7f);
            if (pound > 0) Pound(Mathf.SmoothStep(0, 1, pound));
        }

        bool Attacking => grasping || graspReach > 0 || pounding || pound > 0;

        void TakeHold()
        {
            float reach = Mathf.SmoothStep(0, 1, graspReach), lunge = Mathf.SmoothStep(0, 1, graspLunge);
            var toward = Vector3.ProjectOnPlane(graspAt - transform.position, Vector3.up);
            float gap = toward.magnitude;
            if (gap > .01f) graspShift = toward / gap * (Mathf.Clamp(gap - .80f, 0, 1.7f) * lunge);
            transform.position += graspShift;
            float shake = Mathf.Sin(Time.time * 27 + phase * 9) * .012f * lunge, drag = Mathf.Sin(Time.time * 5.2f + phase * 7) * lunge;
            Bend(joints[0], new Vector3((build == 4 ? -6 : 9) + 5 * lunge, 5 * drag, 4 * drag), reach);
            // Lift the face to his, whatever the spine is doing.
            if (joints[1] && head)
            {
                var sight = graspAt - head.position;
                float pitch = Mathf.Clamp(Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(sight, transform.right), transform.right), -32, 24);
                Bend(joints[1], new Vector3(pitch - 14 * lunge, 0, leadingShoulder * (9 + 6 * drag)), reach);
                // The eyes stay on his while the skull rocks from side to side.
                var turn = Quaternion.FromToRotation(head.rotation * faceAxis, graspAt - head.position);
                turn = Quaternion.RotateTowards(Quaternion.identity, turn, 75 * reach);
                head.rotation = Quaternion.AngleAxis(leadingShoulder * (7 + 9 * drag) * reach, transform.forward) * turn * head.rotation;
            }
            Take(2, 12, -1);
            Take(4, 13, 1);

            void Take(int arm, int palm, float side)
            {
                var upper = joints[arm]; var lower = joints[arm + 1]; var wrist = joints[palm];
                if (!upper || !lower || !wrist) return;
                // Shoulders are lower than the eyes. One hand always arrives a little ahead of the other.
                float early = Mathf.Clamp01(reach * 1.25f - (side == leadingShoulder ? 0 : .25f));
                var goal = graspAt - Vector3.up * (.27f + .05f * side * leadingShoulder) + transform.right * (side * .19f) - transform.forward * .10f
                    + Vector3.up * shake + transform.right * (.03f * drag);
                var delta = goal - upper.position;
                float length = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, wrist.position);
                goal = upper.position + Vector3.ClampMagnitude(delta, length * .97f);
                var before = wrist.position - lower.position; var turn = wrist.rotation;
                CraneFootPlant.SolveLimb(upper, lower, wrist, Vector3.Lerp(wrist.position, goal, early), transform.right * side - transform.up * .8f);
                wrist.rotation = Quaternion.FromToRotation(before, wrist.position - lower.position) * turn;
                Roll(lower, wrist, side, early * .9f);
            }
        }

        // Three or four blows, then the weight of the body against the wood while the nails come down it.
        void Pound(float weight)
        {
            float beat = elapsed * (.82f + .3f * phase) + phase * 6, inPhrase = Mathf.Repeat(beat, 6);
            bool leaning = inPhrase > 4;
            float lean = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.9f, 4.5f, inPhrase)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.6f, 6, inPhrase)));
            float scrape = Mathf.InverseLerp(4.4f, 5.7f, inPhrase);
            blow = 0;
            Strike(2, 12, -1, Mathf.Repeat(beat, 1));
            Strike(4, 13, 1, Mathf.Repeat(beat + .5f, 1));
            Bend(joints[0], new Vector3(6 + 7 * blow + 9 * lean, 0, 3 * leadingShoulder * lean), weight);
            Bend(joints[1], new Vector3(-8 + 26 * lean, 0, 12 * leadingShoulder * lean), weight);

            if (head)
            {
                // Forehead to the wood when it leans, eyes on the door when it does not.
                var door = transform.forward - transform.up * (.12f + .5f * lean) + transform.right * (.25f * leadingShoulder * Mathf.Sin(beat * 1.7f));
                head.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(head.rotation * faceAxis, door), 80 * weight) * head.rotation;
            }

            void Strike(int arm, int palm, float side, float t)
            {
                var upper = joints[arm]; var lower = joints[arm + 1]; var wrist = joints[palm];
                if (!upper || !lower || !wrist) return;
                // Slow to rise, quick to fall.
                float raised = leaning ? 0 : t < .72f ? Mathf.SmoothStep(0, 1, t / .72f) : 1 - Mathf.Pow((t - .72f) / .28f, 2);
                blow = Mathf.Max(blow, t > .9f && !leaning ? 1 : 0);
                float height = Mathf.Lerp(1.30f + .26f * raised, 1.62f - .52f * scrape, lean) * strideScale;
                var goal = transform.position + transform.up * height + transform.right * (side * (.18f + .09f * raised)) + transform.forward * (.52f - .10f * raised);
                var delta = goal - upper.position;
                float length = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, wrist.position);
                goal = upper.position + Vector3.ClampMagnitude(delta, length * .97f);
                var before = wrist.position - lower.position; var turn = wrist.rotation;
                CraneFootPlant.SolveLimb(upper, lower, wrist, Vector3.Lerp(wrist.position, goal, weight), transform.right * side * .7f - transform.up);
                wrist.rotation = Quaternion.FromToRotation(before, wrist.position - lower.position) * turn;
            }
        }
    }
}
