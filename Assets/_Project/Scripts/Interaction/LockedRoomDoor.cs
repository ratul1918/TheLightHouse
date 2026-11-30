using UnityEngine;

namespace TheLightHouse
{
    public sealed class LockedRoomDoor : Door
    {
        protected override bool StartsLocked => true;
        protected override string UnlockSignal => "crane-room-unlocked";

        protected override void Awake()
        {
            if (doorId == "tower-front-door") doorId = "crane-room-door";
            if (string.IsNullOrEmpty(keyId)) keyId = "CraneRoomKey";
            if (string.IsNullOrEmpty(keyName)) keyName = "Crane's room key";
            base.Awake();
        }
    }
}
