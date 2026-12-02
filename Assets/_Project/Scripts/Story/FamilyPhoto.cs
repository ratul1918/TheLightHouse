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
        [SerializeField, Range(.65f,1f)] float inspectionFovFactor = .83f;
        bool held,revealed,inspecting,available;
        DialogueLine recognition;
        DialogueLine revelation;
        Vector3 originalPosition;
        Quaternion originalRotation;
        float originalFov;
        int cancelledFrame = -1;
        internal bool IsInspecting => inspecting;
        internal bool OwnsCancelInput => inspecting || cancelledFrame == Time.frameCount;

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
            ClearDialogue();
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
            if (!inspecting) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                cancelledFrame = Time.frameCount;
                CancelInspection();
            }
            else if (Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                     Gamepad.current?.startButton.wasPressedThisFrame == true)
            {
                StopAllCoroutines();
                ClearDialogue();
                FinishRevelation();
            }
        }

        void ClearDialogue()
        {
            if (!SubtitleUI.Instance) return;
            if (recognition != null) SubtitleUI.Instance.Skip(recognition);
            if (revelation != null) SubtitleUI.Instance.Skip(revelation);
        }

        void RestoreView()
        {
            if (!inspecting) return;
            inspecting = false;
            if (view)
            {
                view.transform.SetLocalPositionAndRotation(originalPosition, originalRotation);
                view.fieldOfView = originalFov;
            }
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
            originalFov = view.fieldOfView;
            if (player) player.LockControls(this, lockLook: true, timed: true);
            var start = view.transform.position;
            var rotation = view.transform.rotation;
            bool reduceMotion = GameSettingsManager.Instance?.CurrentOptions.reducedCameraShake == true ||
                GameSettingsManager.Instance?.CurrentOptions.motionSicknessReduction == true;
            float duration = reduceMotion ? 0f : moveDuration;
            float targetFov = reduceMotion ? originalFov : originalFov * inspectionFovFactor;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, elapsed / duration);
                view.transform.SetPositionAndRotation(Vector3.Lerp(start, inspectionPose.position, progress),
                    Quaternion.Slerp(rotation, inspectionPose.rotation, progress));
                view.fieldOfView = Mathf.Lerp(originalFov, targetFov, progress);
                yield return null;
            }
            view.transform.SetPositionAndRotation(inspectionPose.position, inspectionPose.rotation);
            view.fieldOfView = targetFov;
            recognition = new DialogueLine("Daniel", "That child is me.");
            revelation = new DialogueLine("Daniel", "Crane... the thing in the keeper's coat... is my father.");
            GameEvents.RequestDialogue(recognition);
            GameEvents.RequestDialogue(revelation);
            yield return new WaitForSeconds(inspectDuration);
            while (SubtitleUI.Instance && SubtitleUI.Instance.IsPending(revelation)) yield return null;
            FinishRevelation();
        }

        void FinishRevelation()
        {
            RestoreView();
            recognition = revelation = null;
            GameEvents.RaiseStorySignal("father-son");
            GameEvents.RaiseObjectiveChanged("Read Crane's final entry");
        }
    }
}
