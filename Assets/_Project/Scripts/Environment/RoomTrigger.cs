using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class RoomTrigger : MonoBehaviour
    {
        [SerializeField] string roomId;
        [SerializeField] string displayName;
        [SerializeField] int floorLevel;

        BoxCollider volume;

        public string RoomId => roomId;

        public bool Contains(Vector3 position, out float size)
        {
            if (!volume) volume = GetComponent<BoxCollider>();
            Vector3 extents = volume.size * .5f;
            Vector3 point = transform.InverseTransformPoint(position) - volume.center;
            Vector3 bounds = volume.bounds.size;
            size = bounds.x * bounds.y * bounds.z;
            return volume.enabled && Mathf.Abs(point.x) <= extents.x &&
                Mathf.Abs(point.y) <= extents.y && Mathf.Abs(point.z) <= extents.z;
        }

        void Reset()
        {
            GetComponent<BoxCollider>().isTrigger=true;
        }

        void OnTriggerEnter(Collider other)
        {
            if(!other.CompareTag("Player")&&!other.GetComponentInParent<FirstPersonController>())return;
            GameEvents.RaiseRoomEntered(new(roomId,roomId=="crane-room" ? "Keeper’s Quarters" : displayName,floorLevel) /* as it is painted over its door */);
        }
    }
}
