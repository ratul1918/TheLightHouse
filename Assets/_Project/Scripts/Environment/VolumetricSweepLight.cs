using UnityEngine;

namespace TheLightHouse
{
    public sealed class VolumetricSweepLight : MonoBehaviour
    {
        [SerializeField, Range(1f, 60f)] private float sweepSpeed = 18f;
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField] private LampController lamp;
        [SerializeField] private Light radiantLight;
        [SerializeField] private Light spotlight;
        [SerializeField] private Renderer beam;

        private void LateUpdate()
        {
            if (lamp)
            {
                bool lit = lamp.CurrentState is not (LampState.Unlit or LampState.Extinguished);
                if (radiantLight) radiantLight.enabled = lit;
                if (spotlight) spotlight.enabled = lit;
                if (beam) beam.enabled = lit;
                if (!lit) return;
            }

            transform.Rotate(rotationAxis, sweepSpeed * Time.deltaTime, Space.World);
        }
    }
}
