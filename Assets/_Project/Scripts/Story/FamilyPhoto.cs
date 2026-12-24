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
        [SerializeField,Min(.1f)] float recognitionPause=.85f;
        [SerializeField, Range(.65f,1f)] float inspectionFovFactor = .83f;
        [SerializeField, Min(2f)] float recollectionSeconds = 4.4f;
        [SerializeField] Vector3 liftInView = new(.24f,.185f,-.045f);
        [SerializeField] Transform photoPrint;
        [SerializeField, Range(1f,2f)] float inspectionReflectance = 1.45f;
        static readonly int PrintTint = Shader.PropertyToID("_BaseColor");
        Renderer printSurface;
        MaterialPropertyBlock originalBlock, inspectionBlock;
        Color paper;
        Vector3 frameRest, printRest, lift;
        bool held,revealed,inspecting,available;
        CinematicView story;
        CraneMemory memory;

        void Awake()
        {
            memory = gameObject.AddComponent<CraneMemory>();
            // Earlier scenes store the frame at the root and the print under the furnishings.
            if (photoPrint) return;
            var room = GameObject.Find("Keeper Bedroom Quarters Furnishings");
            var face = room ? room.transform.Find("Family Photo Print") : null;
            if (face && (face.position-transform.position).sqrMagnitude<.01f) photoPrint = face;
        }

        void PreparePrint()
        {
            if (!photoPrint || !photoPrint.TryGetComponent<Renderer>(out var surface) ||
                !surface.sharedMaterial || !surface.sharedMaterial.HasProperty(PrintTint)) return;
            printSurface = surface;
            originalBlock ??= new MaterialPropertyBlock();
            inspectionBlock ??= new MaterialPropertyBlock();
            surface.GetPropertyBlock(originalBlock);
            surface.GetPropertyBlock(inspectionBlock);
            paper = originalBlock.HasColor(PrintTint) ? originalBlock.GetColor(PrintTint) : surface.sharedMaterial.GetColor(PrintTint);
        }

        void HoldPrint(float amount)
        {
            if (!photoPrint) return;
            transform.position = frameRest + lift*amount;
            photoPrint.position = printRest + lift*amount;
            if (!printSurface) return;
            if (amount <= 0)
            {
                printSurface.SetPropertyBlock(originalBlock.isEmpty ? null : originalBlock);
                return;
            }
            var tint = paper * Mathf.Lerp(1, inspectionReflectance, amount);
            tint.a = paper.a;
            inspectionBlock.SetColor(PrintTint,tint);
            printSurface.SetPropertyBlock(inspectionBlock);
        }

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
            if (!inspecting || Time.timeScale <= 0) return;
            if (!view || story && !story.OwnedBy(this))
            {
                CancelInspection();
                return;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                cancelledFrame = Time.frameCount;
                CancelInspection();
            }
            else if (story && story.Skipped)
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
            HoldPrint(0);
            printSurface = null;
            if (memory) memory.Restore();
            if (story) story.End(this);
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
            story = player ? player.GetComponent<CinematicView>() : null;
            if (story)
            {
                story.Begin(this,false);
                story.Memory = true;
            }
            originalPosition = view.transform.localPosition;
            originalRotation = view.transform.localRotation;
            originalFov = view.fieldOfView;
            if (player) player.LockControls(this, lockLook: true, timed: true);
            var start = view.transform.position;
            var rotation = view.transform.rotation;
            // Look past the glass bedside lamp, keeping the print centered.
            GameEvents.RaiseAudioCue(new("item.photo",transform.position,.31f));
            PreparePrint();
            frameRest = transform.position;
            if (photoPrint) printRest = photoPrint.position;
            lift = photoPrint ? inspectionPose.rotation*liftInView : Vector3.zero;
            var study = inspectionPose.position + lift;
            var aim = inspectionPose.rotation;
            bool reduceMotion = GameSettingsManager.Instance?.CurrentOptions.reducedCameraShake == true ||
                GameSettingsManager.Instance?.CurrentOptions.motionSicknessReduction == true;
            float duration = reduceMotion ? 0f : moveDuration;
            float targetFov = reduceMotion ? originalFov : originalFov * inspectionFovFactor;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = CinematicView.Ease(elapsed / duration);
                HoldPrint(progress);
                if (story) story.Pose(HandMoment.Photograph,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.95f,progress)));
                view.transform.SetPositionAndRotation(Vector3.Lerp(start, study, progress),
                    Quaternion.Slerp(rotation, aim, progress));
                view.fieldOfView = Mathf.Lerp(originalFov, targetFov, progress);
                yield return null;
            }
            HoldPrint(1);
            view.transform.SetPositionAndRotation(study, aim);
            view.fieldOfView = targetFov;
            recognition = new DialogueLine("Daniel", "That child is me.");
            revelation = new DialogueLine("Daniel", "Crane... the thing in the keeper's coat... is my father.");
            GameEvents.RequestDialogue(recognition);
            if (story)
            {
                GameEvents.RaiseAudioCue(new("movement.hold",view.transform.position,.4f));
                for (float t=0;t<inspectDuration;t+=Time.deltaTime)
                {
                    float mix = Mathf.SmoothStep(0,1,t/inspectDuration);
                    view.transform.SetPositionAndRotation(study + (aim*Vector3.forward) * (reduceMotion ? 0 : .067f*mix),
                        aim);
                    story.Pose(HandMoment.Photograph,reduceMotion ? Mathf.Clamp01(t/.48f) : 1);
                    yield return null;
                }
                yield return story.MoveLids(this,true,.28f);
                story.Pose(HandMoment.None,0);
                bool portrait = memory && memory.Recall(view);
                yield return null;
                yield return story.MoveLids(this,false,.59f);
                for (float settle=0;settle<1.38f;settle+=Time.deltaTime) yield return null;
                GameEvents.RequestDialogue(revelation);
                float hold = portrait ? recollectionSeconds : inspectDuration;
                for (float t=0; t<hold; t+=Time.deltaTime) yield return null;
                while (SubtitleUI.Instance && SubtitleUI.Instance.IsPending(revelation)) yield return null;
                if (portrait) yield return memory.Intercept();
                yield return story.MoveLids(this,true,.21f);
                if (memory) memory.Restore();
                view.transform.SetPositionAndRotation(study,aim);
                story.Pose(HandMoment.Photograph,1);
                yield return null;
                yield return story.MoveLids(this,false,.46f);
                // Let the player see the same photograph with the new context.
                for(float t=0;t<recognitionPause;t+=Time.deltaTime)
                {
                    if(!reduceMotion)
                        view.transform.rotation=aim*Quaternion.Euler(.85f*Mathf.Sin(Mathf.PI*t/recognitionPause),0,0);
                    yield return null;
                }
                for (float t=0;t<moveDuration;t+=Time.deltaTime)
                {
                    float blend = CinematicView.Ease(t/moveDuration);
                    HoldPrint(1-blend);
                    story.Pose(HandMoment.Photograph,1-blend);
                    if (!reduceMotion)
                    {
                        view.transform.SetPositionAndRotation(Vector3.Lerp(study,start,blend),
                            Quaternion.Slerp(aim,rotation,blend));
                        view.fieldOfView = Mathf.Lerp(targetFov,originalFov,blend);
                    }
                    yield return null;
                }
            }
            else
            {
                GameEvents.RequestDialogue(revelation);
                yield return new WaitForSeconds(inspectDuration);
                while (SubtitleUI.Instance && SubtitleUI.Instance.IsPending(revelation)) yield return null;
            }
            FinishRevelation();
        }

        void FinishRevelation()
        {
            RestoreView();
            recognition = revelation = null;
            GameEvents.RaiseStorySignal("father-son");
        }
    }
}
