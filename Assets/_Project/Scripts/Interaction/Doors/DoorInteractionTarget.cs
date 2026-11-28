using UnityEngine;

namespace TheLightHouse
{
    public sealed class DoorInteractionTarget : MonoBehaviour
    {
        public Door Door { get; private set; }
        internal void Initialize(Door owner) => Door = owner;
    }
}
