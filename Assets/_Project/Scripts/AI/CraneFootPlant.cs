using UnityEngine;

namespace TheLightHouse
{
    internal sealed class CraneFootPlant
    {
        private const float GroundProbeHeight = .24f;
        private const float GroundProbeLength = .50f;
        private const float ReleaseHeight = .055f;
        private const float BlendSpeed = 15f;
        private const float MinimumStanceMotion = .12f;
        private const float SwingMotion = .08f;

        private readonly Transform actor;
        private readonly Foot left;
        private readonly Foot right;

        internal CraneFootPlant(Transform actor, Animator rig)
        {
            this.actor = actor;
            left = new Foot(rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg), rig.GetBoneTransform(HumanBodyBones.LeftFoot));
            right = new Foot(rig.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                rig.GetBoneTransform(HumanBodyBones.RightLowerLeg), rig.GetBoneTransform(HumanBodyBones.RightFoot));
        }

        internal void GatherStride(Vector3 velocity,float weight)
        {
            Vector3 axis=Vector3.ProjectOnPlane(velocity,Vector3.up).normalized;
            left.Gather(axis,weight);
            right.Gather(axis,weight);
        }

        internal void Clear()
        {
            left.Reset();
            right.Reset();
        }

        internal void Release(float maximumCorrection, float delta)
        {
            left.Release(maximumCorrection, delta);
            right.Release(maximumCorrection, delta);
        }

        internal void Fit(Vector3 velocity, float contactHeight, float maximumCorrection, float delta, bool brace=false)
        {
            velocity.y = 0f;
            if (delta <= 0f) return;
            if (!brace && velocity.sqrMagnitude < .01f)
            {
                Release(maximumCorrection, delta);
                return;
            }
            var localTravel = actor.InverseTransformDirection(velocity.normalized);
            left.Fit(actor, localTravel, contactHeight, maximumCorrection, delta, brace);
            right.Fit(actor, localTravel, contactHeight, maximumCorrection, delta, brace);
        }

        internal static void SolveLimb(Transform upper, Transform lower, Transform end, Vector3 destination, Vector3 kneePole = default)
        {
            Vector3 root = upper.position;
            Vector3 reach = destination - root;
            Vector3 joint = lower.position - root;
            float upperLength = joint.magnitude;
            float lowerLength = Vector3.Distance(lower.position, end.position);
            if (upperLength < .01f || lowerLength < .01f || reach.sqrMagnitude < .0001f) return;

            Vector3 axis = reach.normalized;
            float length = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + .002f,
                upperLength + lowerLength - .002f);
            Vector3 side = Vector3.ProjectOnPlane(kneePole == Vector3.zero ? joint : kneePole, axis);
            if (side.sqrMagnitude < .0001f) return;

            float along = (upperLength * upperLength - lowerLength * lowerLength + length * length) / (2f * length);
            float across = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Quaternion endRotation = end.rotation;
            upper.rotation = Quaternion.FromToRotation(joint, axis * along + side.normalized * across) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position,
                root + axis * length - lower.position) * lower.rotation;
            end.rotation = endRotation;
        }

        private sealed class Foot
        {
            readonly int groundMask=CollisionLayers.PlayerClearanceMask;
            private readonly Transform upper;
            private readonly Transform lower;
            private readonly Transform ankle;
            private Vector3 lastLocal;
            private Vector3 anchor;
            private bool hasSample;
            private bool planted;
            private bool waitingForSwing;
            private float weight;
            private Quaternion sole = Quaternion.identity;

            internal Foot(Transform upper, Transform lower, Transform ankle)
            {
                this.upper = upper;
                this.lower = lower;
                this.ankle = ankle;
            }

            internal void Gather(Vector3 axis,float weight)
            {
                // The captain's long running clip splits both legs in flight.
                // Preserve floor contact and shorten only the end of the swing.
                if(!ankle || !upper || !lower || planted)return;
                float travel=Vector3.Dot(ankle.position-upper.position,axis);
                float excess=Mathf.Max(0,Mathf.Abs(travel)-.38f);
                if(excess<=0)return;
                var target=ankle.position-axis*(Mathf.Sign(travel)*excess*weight*.72f);
                SolveLimb(upper,lower,ankle,target,axis);
            }

            internal void Reset()
            {
                hasSample = planted = waitingForSwing = false;
                weight = 0f;
                sole = Quaternion.identity;
            }

            internal void Release(float maxCorrection, float delta)
            {
                if (weight <= 0f || !ankle) { Reset(); return; }
                hasSample = planted = waitingForSwing = false;
                weight = Mathf.MoveTowards(weight, 0f, BlendSpeed * delta);
                ApplyContact(anchor - ankle.position, maxCorrection);
            }

            internal void Fit(Transform actor, Vector3 localTravel, float contactHeight, float maxCorrection, float delta, bool brace)
            {
                if (!upper || !lower || !ankle) return;

                Vector3 animated = ankle.position;
                Vector3 local = actor.InverseTransformPoint(animated);
                float stride = hasSample ? Vector3.Dot(local - lastLocal, localTravel) / delta : 0f;
                hasSample = true;
                lastLocal = local;
                bool hasGround = Physics.Raycast(animated + Vector3.up * GroundProbeHeight, Vector3.down,
                    out var hit, GroundProbeLength, groundMask, QueryTriggerInteraction.Ignore) &&
                    !hit.transform.IsChildOf(actor) && hit.normal.y >= .55f;
                float height = hasGround ? animated.y - hit.point.y : float.PositiveInfinity;

                Vector3 correction = anchor - animated;
                bool swinging = height > contactHeight + ReleaseHeight || stride > SwingMotion;
                if (swinging) waitingForSwing = false;
                if (planted && (swinging || correction.sqrMagnitude > maxCorrection * maxCorrection))
                {
                    planted = false;
                    waitingForSwing = !swinging;
                }

                if (!planted && !waitingForSwing && height <= contactHeight + (brace ? .035f : 0) && (brace || stride < -MinimumStanceMotion))
                {
                    planted = true;
                    // Correct a small hover or penetration at the start of stance.
                    anchor = animated;
                    anchor.y+=Mathf.Clamp(contactHeight-height,-.04f,.055f);
                    correction = anchor - animated;
                    // Preserve the authored boot pitch and add only a bounded grade adjustment.
                    sole = Quaternion.RotateTowards(Quaternion.identity,
                        Quaternion.FromToRotation(Vector3.up,hit.normal),11f);
                }

                weight = Mathf.MoveTowards(weight, planted ? 1f : 0f, BlendSpeed * delta);
                ApplyContact(correction, maxCorrection);
            }

            void ApplyContact(Vector3 correction, float maxCorrection)
            {
                if (weight > 0f)
                {
                    float settle = Mathf.SmoothStep(0,1,weight);
                    SolveLimb(upper, lower, ankle, ankle.position + Vector3.ClampMagnitude(correction, maxCorrection) * settle);
                    ankle.rotation = Quaternion.Slerp(Quaternion.identity,sole,settle) * ankle.rotation;
                }
            }
        }
    }
}
