using UnityEngine;

namespace TheLightHouse
{
    public sealed class LockedRoomDoor : Door, IDanielInteractionPose, IInteractionProgress
    {
        [SerializeField] Transform keyway, visibleKey;
        [SerializeField] float unlockSeconds = .7f;
        float insertion;
        bool turning;
        Quaternion keyRest;
        Vector3 keyRestPosition;
        Transform keyGrip;

        public override bool RequiresHold => IsLocked && keyway && visibleKey;
        internal bool CanStartKeyTurn => RequiresHold && FindAnyObjectByType<Inventory>() is { } inventory && inventory.Contains(keyId);
        InteractionProgress? IInteractionProgress.Progress => turning
            ? new InteractionProgress(Mathf.Clamp01(insertion / unlockSeconds), "Turning the key") : null;
        DanielCue IDanielInteractionPose.ViewmodelCue => IsLocked ? DanielCue.KeyTurn : DanielCue.DoorOpen;
        Transform IDanielInteractionPose.ViewmodelAnchor => IsLocked ? keyGrip ? keyGrip : keyway : null;

        public override void InteractFrom(Vector3 opener)
        {
            if (!RequiresHold)
            {
                base.InteractFrom(opener);
                return;
            }
            if (!turning && !CanStartKeyTurn)
            {
                base.InteractFrom(opener);
                return;
            }
            if (!turning)
            {
                turning = true;
                GameEvents.RaiseAudioCue(new("key.turn",keyway.position,.44f));
                visibleKey.gameObject.SetActive(true);
            }
            insertion += Time.deltaTime;
            float progress = Mathf.Clamp01(insertion / unlockSeconds);
            visibleKey.localPosition = keyRestPosition + Vector3.back * (.045f * Mathf.SmoothStep(1, 0, progress * 2f));
            visibleKey.localRotation = keyRest * Quaternion.Euler(0, 0, 80f * Mathf.SmoothStep(0, 1, progress * 2f - 1));
            if (progress < 1f) return;
            base.InteractFrom(opener);
            StopVisual();
        }

        void StopVisual()
        {
            insertion = 0;
            turning = false;
            if (!visibleKey) return;
            visibleKey.localPosition = keyRestPosition;
            visibleKey.localRotation = keyRest;
            visibleKey.gameObject.SetActive(false);
        }

        public override void StopInteract()
        {
            StopVisual();
            base.StopInteract();
        }

        protected override bool StartsLocked => true;
        protected override string UnlockSignal => "crane-room-unlocked";

        protected override void Awake()
        {
            if (doorId == "tower-front-door") doorId = "crane-room-door";
            if (string.IsNullOrEmpty(keyId)) keyId = "CraneRoomKey";
            if (string.IsNullOrEmpty(keyName)) keyName = "Crane's room key";
            base.Awake();
            if (visibleKey)
            {
                keyGrip = visibleKey.Find("Key bow");
                keyRest = visibleKey.localRotation;
                keyRestPosition = visibleKey.localPosition;
            }
        }
    }
}
