using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public sealed class FamilyPhoto : MonoBehaviour, IReachInteraction, IDanielInteractionPose
    {
        [SerializeField] Camera view;
        [SerializeField] FirstPersonController player;
        [SerializeField] Transform inspectionPose;
        [SerializeField] float moveDuration=1.2f;
        [SerializeField] float inspectDuration=4f;
        bool held,revealed,inspecting,available;
        Vector3 originalPosition;
        Quaternion originalRotation;
        internal bool IsInspecting => inspecting;

        void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.PlayerRespawned += CancelInspection;
            GameEvents.PlayerDeath += CancelInspection;
        }

        void CancelInspection()
        {
            if (!inspecting) return;
            StopAllCoroutines();
            RestoreView();
            revealed = held = false;
        }
        void Beat(StoryBeatTriggeredEvent beat){if(beat.Id=="A4-B04")available=true;}

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.PlayerRespawned -= CancelInspection;
            GameEvents.PlayerDeath -= CancelInspection;
            CancelInspection();
        }

        void Update()
        {
            if (inspecting && Keyboard.current?.escapeKey.wasPressedThisFrame == true) CancelInspection();
        }

        void RestoreView()
        {
            if (!inspecting) return;
            inspecting = false;
            if (view) view.transform.SetLocalPositionAndRotation(originalPosition, originalRotation);
            if (player) player.UnlockControls(this);
        }
        internal void Restore(bool canInspect, bool alreadyRevealed)
        {
            available = canInspect;
            revealed = alreadyRevealed;
        }
        public string Prompt=>available && !revealed && view && inspectionPose ? "Inspect the family photograph" : null;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.ItemInspect;
        Transform IDanielInteractionPose.ViewmodelAnchor => null;
        public bool RequiresHold=>false;
        public bool CanReach => isActiveAndEnabled && !held && Prompt != null;
        public void Interact(){if(held||Prompt==null)return;held=true;revealed=true;StartCoroutine(Reveal());}
        public void StopInteract()=>held=false;
        IEnumerator Reveal()
        {
            inspecting = true;
            originalPosition = view.transform.localPosition;
            originalRotation = view.transform.localRotation;
            if (player) player.LockControls(this, lockLook: true, timed: true);
            Vector3 start=view.transform.position;Quaternion rotation=view.transform.rotation;float t=0;
            while(t<moveDuration){t+=Time.deltaTime;float p=Mathf.SmoothStep(0,1,t/moveDuration);view.transform.SetPositionAndRotation(Vector3.Lerp(start,inspectionPose.position,p),Quaternion.Slerp(rotation,inspectionPose.rotation,p));yield return null;}
            GameEvents.RequestDialogue(new("Daniel","That child is me."));
            GameEvents.RequestDialogue(new("Daniel","Crane... the thing in the keeper's coat... is my father."));
            yield return new WaitForSeconds(inspectDuration);
            RestoreView();
            GameEvents.RaiseStorySignal("father-son");GameEvents.RaiseObjectiveChanged("Read Crane's final entry");
        }
    }
}
