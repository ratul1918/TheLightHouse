using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    public sealed class FallDamageSafety : MonoBehaviour
    {
        Vector3 lastSafe;
        float groundedTime;

        [SerializeField, Min(0)] float minimumImpact = 5f;
        [SerializeField, Min(12)] float fatalDrop = 13f;
        PlayerHealthState health;
        TidalFooting tide;
        float drop, previousY;
        int sampleFrame;

        public void Initialize()
        {
            lastSafe = transform.position;
            health = GetComponent<PlayerHealthState>();
        }

        internal void TrackLanding(float startY, bool grounded, bool movingAllowed, float impact)
        {
            if (!health) health = GetComponent<PlayerHealthState>();
            if (sampleFrame != Time.frameCount - 1 || Mathf.Abs(startY - previousY) > .1f) drop = 0;
            sampleFrame = Time.frameCount;
            previousY = transform.position.y;
            if (!health || !movingAllowed || health.Suspended || health.IsRecoveringFromCheckpoint)
            {
                drop = 0;
                return;
            }
            drop = Mathf.Max(0, drop + startY - previousY);
            if (!grounded) return;
            float distance = drop;
            drop = 0;
            if (distance < 2 || impact < minimumImpact) return;
            float damage = distance >= fatalDrop ? health.MaxHealth :
                distance < 4 ? Mathf.Lerp(5, 15, (distance - 2) / 2) :
                distance < 7 ? Mathf.Lerp(15, 35, (distance - 4) / 3) :
                distance < 12 ? Mathf.Lerp(35, 75, (distance - 7) / 5) :
                Mathf.Lerp(75, health.MaxHealth, Mathf.InverseLerp(12, fatalDrop, distance));
            health.TakeDamage(damage);
        }

        public bool Tick(CharacterController controller, bool grounded, PlayerMovementSettings settings, float deltaTime)
        {
            groundedTime = grounded ? groundedTime + deltaTime : 0f;
            if (!tide) tide = GetComponent<TidalFooting>();
            if (groundedTime >= settings.safeGroundSeconds && (!tide || tide.Dry(transform.position)) && HasClearance(transform.position, settings))
                lastSafe = transform.position;
            if (transform.position.y >= settings.killPlaneY && !(tide && tide.Sunk(transform.position))) return false;
            Relocate(controller, lastSafe);
            return true;
        }

        public void Unstuck(CharacterController controller, PlayerMovementSettings settings)
        {
            Vector3 origin = transform.position;
            Vector3 best = lastSafe;
            float nearest = float.PositiveInfinity;
            void Consider(Vector3 sample)
            {
                if (!NavMesh.SamplePosition(sample, out var hit, settings.capsuleRadius, NavMesh.AllAreas) ||
                    Mathf.Abs(hit.position.y - origin.y) > settings.stepOffset ||
                    !HasClearance(hit.position, settings)) return;
                Vector3 torso = Vector3.up * (settings.standingHeight * .5f);
                if (Physics.Linecast(origin + torso, hit.position + torso, CollisionLayers.PlayerClearanceMask,
                    QueryTriggerInteraction.Ignore)) return;
                float distance = (hit.position - origin).sqrMagnitude;
                if (distance >= nearest) return;
                nearest = distance;
                best = hit.position;
            }

            Consider(origin);
            for (float radius = settings.capsuleRadius; radius <= settings.unstuckRadius; radius += settings.capsuleRadius)
                for (int bearing = 0; bearing < 8; bearing++)
                    Consider(origin + Quaternion.Euler(0f, bearing * 45f, 0f) * Vector3.forward * radius);
            Relocate(controller, best);
        }

        private static bool HasClearance(Vector3 feet, PlayerMovementSettings settings)
        {
            float radius = settings.capsuleRadius - settings.skinWidth;
            return !Physics.CheckCapsule(feet + Vector3.up * settings.capsuleRadius,
                feet + Vector3.up * (settings.standingHeight - settings.capsuleRadius),
                radius, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore);
        }

        private void Relocate(CharacterController controller, Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            drop = 0;
            if (health) health.Danger();
            groundedTime = 0f;
        }
    }
}
