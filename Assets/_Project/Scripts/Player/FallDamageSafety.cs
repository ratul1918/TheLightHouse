using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    public sealed class FallDamageSafety : MonoBehaviour
    {
        Vector3 lastSafe;
        float groundedTime;

        public void Initialize() => lastSafe = transform.position;

        public bool Tick(CharacterController controller, bool grounded, PlayerMovementSettings settings, float deltaTime)
        {
            groundedTime = grounded ? groundedTime + deltaTime : 0f;
            if (groundedTime >= settings.safeGroundSeconds && HasClearance(transform.position, settings))
                lastSafe = transform.position;
            if (transform.position.y >= settings.killPlaneY) return false;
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
            groundedTime = 0f;
        }
    }
}
