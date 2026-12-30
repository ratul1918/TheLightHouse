using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// The clips were authored at different heights, so the same actor hovered in one and sank in another.
    /// Lowers or lifts the hips until the lowest boot of the current stride meets the floor below it.
    /// </summary>
    internal sealed class CraneGround
    {
        const float Highest = .11f, Deepest = .06f;
        readonly int mask = CollisionLayers.PlayerClearanceMask;
        readonly Transform actor, hips, left, right;
        Vector3 neutral, held;
        float level;
        bool applied, sampled;

        internal CraneGround(Transform actor, Animator rig)
        {
            this.actor = actor;
            hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            left = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            right = rig.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        // A paused or culled rig keeps last frame's bones. Take back only what was added here.
        internal void Release()
        {
            if (applied && hips && hips.localPosition == held) hips.localPosition = neutral;
            applied = false;
        }

        internal void Clear() { Release(); sampled = false; }

        internal void Settle(float ankle, float delta)
        {
            if (!hips || !left || !right || delta <= 0) return;
            float low = Mathf.Min(Height(left), Height(right)) - ankle;
            if (!float.IsInfinity(low) && low < .3f)
            {
                // Follow a landing boot down at once. Rise slowly, so a flight phase stays a flight.
                level = !sampled ? low : low < level ? Mathf.Lerp(level, low, 1 - Mathf.Exp(-22 * delta))
                    : Mathf.MoveTowards(level, low, .035f * delta);
                level = Mathf.Clamp(level, -Deepest, Highest);
                sampled = true;
            }
            if (!sampled) return;
            neutral = hips.localPosition;
            hips.position -= Vector3.up * level;
            held = hips.localPosition;
            applied = true;
        }

        float Height(Transform foot) =>
            Physics.Raycast(foot.position + Vector3.up * .3f, Vector3.down, out var hit, .9f, mask, QueryTriggerInteraction.Ignore) &&
            !hit.transform.IsChildOf(actor) && hit.normal.y > .55f ? foot.position.y - hit.point.y : float.PositiveInfinity;
    }
}
