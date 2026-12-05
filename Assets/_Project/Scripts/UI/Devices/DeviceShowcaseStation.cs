using UnityEngine;

namespace TheLightHouse
{
    public sealed class DeviceShowcaseStation : MonoBehaviour
    {
        [SerializeField] public MonoBehaviour device;
        [SerializeField] public Transform viewpoint;
        [SerializeField] public Transform focus;
        [SerializeField] public Inventory inventory;
        [SerializeField] public PlayerStamina stamina;
        [SerializeField] public PlayerMovementSettings movement;
        [SerializeField] public Material timber;
        [SerializeField] public string[] resources;
        [SerializeField] public float viewDistance = 2f;

        internal void Initialize()
        {
            if (inventory) inventory.Restore(resources);
            if (stamina && movement) stamina.Initialize(movement);
            if (device is Generator generator) generator.RestoreDead();
            if (device is RecordedTransmitter tape) tape.StopDemoPlayback();
        }

        void Update()
        {
            if (stamina && movement) stamina.Tick(false, Time.deltaTime);
        }
    }
}
