using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    [DefaultExecutionOrder(150)]
    public sealed class ShorelineEnding : MonoBehaviour
    {
        [SerializeField] private FinaleSettings settings;
        [SerializeField] private LullabyAsset lullaby;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform crane;
        [SerializeField] private Transform waterPose;
        [SerializeField] private Transform beam;
        [SerializeField] private AudioSource craneAudioSource;
        [SerializeField] private AudioClip farewellClip;

        [SerializeField, Min(1)] float shorelineVoiceRadius = 6f;
        [SerializeField, Range(0,1)] float shorelineVoiceLevel = .86f;
        float previousRadius, previousVolume;
        private bool available;
        private bool played, staged;
        [SerializeField, Range(.1f,.8f)] float kneelPortion = .40f;
        [SerializeField] float kneelAlongDock = -.78f;
        [SerializeField, Min(0f)] float docksideKneelOffset = 4.26f;
        [SerializeField, Min(0f)] float dockEdgeClearance = 2.24f;
        [SerializeField, Min(0f)] float coveEntryDistance = 2.03f;
        [SerializeField, Min(0f)] float coveEntryBend = 1.05f;
        [SerializeField, Min(0f)] float kneelingKneeClearance = .055f;
        [SerializeField, Min(0f)] float kneelingAnkleClearance = .052f;
        [SerializeField, Min(0f)] float kneelCorrectionSpeed = 1.8f;
        [SerializeField, Range(.05f, .4f)] float entryPortion = .39f;
        [SerializeField, Range(.5f, 1f)] float sinkStartOnEntry = .52f;
        [SerializeField, Range(.3f, .85f)] float submersionPortion = .70f;
        [SerializeField, Min(0f)] float waterMaskRadius = 1.6f;
        [SerializeField, Min(.1f)] float shorelineGroundSearch = .85f;
        [SerializeField, Min(0f)] float kneelViewHeight = 1.03f;
        [SerializeField, Min(0f)] float seatedViewHeight = .82f;
        [SerializeField] Vector3 coatContactFromChest = new(-.055f, -.025f, .125f);
        [SerializeField, Min(0f)] float maximumHandCorrection = .16f;
        private static readonly int WaterMask = Shader.PropertyToID("_FarewellSubmersion");
        private Vector3 dockOut;
        private Vector3 dockForward;
        private Vector3 farewellPosition;
        private Transform leftKnee, rightKnee, leftAnkle, rightAnkle;
        private Transform chest, rightUpperArm, rightForearm, rightHand, rightKnuckle;
        private float handContactWeight;
        private float dockSupportWeight;
        private float dockSupportLift;
        private DoorwayBlock doorway;
        internal bool IsPresenting { get; private set; }

        [SerializeField, Min(0)] float quietSeconds = 1.65f;
        [SerializeField, Range(0,2.5f)] float hesitationSeconds = 1.45f;
        CinematicView story;
        DialogueLine daniel, hum, farewellLine;
        bool SkipRequested() => story && story.Skipped;

        private void Awake()
        {
            doorway = FindAnyObjectByType<DoorwayBlock>();
            if (crane && !craneAudioSource)
            {
                craneAudioSource = crane.GetComponent<AudioSource>() ?? crane.gameObject.AddComponent<AudioSource>();
                craneAudioSource.spatialBlend = 1.0f; // 3D spatial on Crane
                craneAudioSource.minDistance = 2.0f;
                craneAudioSource.maxDistance = 25.0f;
                craneAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
                craneAudioSource.playOnAwake = false;
            }

            SpatialAudio.Route(craneAudioSource,"Voice","Shanty",true);
            if (!farewellClip) farewellClip = LoadAudio("Voice_Crane_ShorelineFarewell.wav");

            if (lullaby)
            {
                lullaby.finalLine = "Time for us to leave her...";
                if (farewellClip) lullaby.finalLineClip = farewellClip;
            }
        }

        private void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.PlayerDeath += Interrupt;
            GameEvents.PlayerRespawned += Interrupt;
        }
        void Interrupt()
        {
            if (!IsPresenting) return;
            StopAllCoroutines();
            ClearVoice();
            Shader.SetGlobalVector(WaterMask,Vector4.zero);
            played = IsPresenting = staged = false;
            ReleaseControls();
        }

        void ClearVoice()
        {
            if (!SubtitleUI.Instance) return;
            if (daniel!=null) SubtitleUI.Instance.Skip(daniel);
            if (hum!=null) SubtitleUI.Instance.Skip(hum);
            if (farewellLine!=null) SubtitleUI.Instance.Skip(farewellLine);
        }
        private void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.PlayerDeath -= Interrupt;
            GameEvents.PlayerRespawned -= Interrupt;
            Interrupt();
        }

        private void ReleaseControls()
        {
            if (craneAudioSource && previousRadius > 0)
            {
                craneAudioSource.volume = previousVolume;
                craneAudioSource.minDistance = previousRadius;
                previousRadius = 0;
            }
            if (story) story.End(this);
            if (!player) return;
            player.UnlockControls(this);
            player.ReleasePeek();
        }

        private void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A5-B04") available = true;
        }

        internal void RestoreAvailability() => available = true;

        private void OnTriggerStay(Collider other)
        {
            if (available && !played && (!doorway || !doorway.IsBlocking) && other.GetComponent<FirstPersonController>())
            {
                StartCoroutine(Sequence());
            }
        }

        private IEnumerator Sequence()
        {
            played = IsPresenting = true;
            if (player)
            {
                story = player.GetComponent<CinematicView>();
                if (story) story.Begin(this,false);
                player.LockControls(this, timed: true);
                if(story) yield return story.MoveLids(this,true,.16f);
                player.SetPeekLimits(settings ? settings.shorelineLookYaw : 30f, settings ? settings.shorelineLookPitch : 15f);
                if(doorway) doorway.ReleaseForShore();
                FrameFarewell();
                PrepareDockSupport(crane ? crane.position : Vector3.zero);
                staged=true;
                if(story)
                {
                    yield return null;
                    yield return story.MoveLids(this,false,.36f);
                }
            }

            if (craneAudioSource)
            {
                previousRadius = craneAudioSource.minDistance;
                previousVolume = craneAudioSource.volume;
                craneAudioSource.minDistance = shorelineVoiceRadius;
                craneAudioSource.volume = shorelineVoiceLevel;
            }
            daniel = new DialogueLine("Daniel", "You kept me from the water.");
            hum = new DialogueLine("Thomas Crane", "(Crane hums, steady now)") { voiceEmitter = craneAudioSource };
            GameEvents.RequestDialogue(daniel);
            GameEvents.RequestDialogue(hum);

            AudioClip clipToPlay = (lullaby && lullaby.finalLineClip) ? lullaby.finalLineClip : farewellClip;
            string speechText = (lullaby && !string.IsNullOrEmpty(lullaby.finalLine)) ? lullaby.finalLine : "Time for us to leave her...";

            farewellLine = new DialogueLine("Thomas Crane", speechText)
            {
                clip = clipToPlay,
                voiceEmitter = craneAudioSource,
                duration = clipToPlay != null ? clipToPlay.length : 5.0f
            };
            GameEvents.RequestDialogue(farewellLine);

            Vector3 start = farewellPosition;
            var wake=FindAnyObjectByType<ShoreWake>();
            bool wet=false;
            float duration = settings ? settings.shorelineSequenceDuration : 9f;
            float t = 0;

            for (float pause=0; pause<hesitationSeconds && !SkipRequested(); pause+=Time.deltaTime) yield return null;
            if (crane) GameEvents.RaiseCraneAnimationRequested(crane, CraneAnimationCue.Farewell);
            bool skipped = false;
            while (t < duration && !(skipped = SkipRequested()))
            {
                // Hold at the top of the kneel until the singer takes over from the hum.
                bool waiting = t>=duration*kneelPortion && SubtitleUI.Instance &&
                    (SubtitleUI.Instance.IsPending(hum) || SubtitleUI.Instance.IsPending(daniel));
                if (!waiting) t += Time.deltaTime;
                float p = t / duration;
                if (story)
                {
                    float reach = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,kneelPortion,p)) *
                        (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(kneelPortion,.79f,p)));
                    story.Pose(HandMoment.Reach,reach);
                    // Keep the face and hand visible through the last line.
                    if(!story.Reduced && GameSettingsManager.Instance?.CurrentOptions.reducedFlashing!=true)
                        story.Close(.78f*CinematicView.Pulse(t,duration*kneelPortion-.82f,.147f,.024f,.28f));
                }
                float descent = Mathf.InverseLerp(kneelPortion, 1f, p);
                handContactWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, kneelPortion, p));
                if (waterPose && crane && descent > 0f)
                {
                    float across = CinematicView.Ease(descent/entryPortion);
                    float sink = Mathf.InverseLerp(entryPortion * sinkStartOnEntry, 1f, descent);
                    float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, submersionPortion, sink));
                    float drift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(submersionPortion, 1f,
                        Mathf.InverseLerp(entryPortion, 1f, descent)));
                    Vector3 entry = start - dockOut * (dockEdgeClearance * across) +
                        dockForward * (coveEntryDistance * across - coveEntryBend * Mathf.Sin(across * Mathf.PI));
                    // Stay in the cove until concealed. Only then settle at the saved underwater marker.
                    float below=CinematicView.Ease(Mathf.InverseLerp(.72f,1f,drift));
                    Vector3 position = Vector3.Lerp(entry, waterPose.position, below);
                    position.y = Mathf.Lerp(start.y, waterPose.position.y, down);
                    farewellPosition = position;
                    if(!wet && wake && position.y<=wake.Level)
                    {
                        wet=true;
                        wake.Contact(position,true,false,true);
                    }
                    dockSupportWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1f, across));
                    Shader.SetGlobalVector(WaterMask, new(entry.x, entry.z, waterMaskRadius, across));
                    if (player)
                        player.FollowPeek(new Vector3(entry.x, Mathf.Lerp(start.y + seatedViewHeight,
                            waterPose.position.y + seatedViewHeight, down * .50f), entry.z));
                }
                else if (player && crane)
                    player.FollowPeek(start + Vector3.up * Mathf.SmoothStep(kneelViewHeight, seatedViewHeight,
                        Mathf.InverseLerp(0f, kneelPortion, p)));
                if (beam && !waiting) beam.Rotate(Vector3.up, (settings ? settings.finalBeamSweepDegrees : 360f) * Time.deltaTime / duration);
                yield return null;
            }

            while (!skipped && SubtitleUI.Instance && SubtitleUI.Instance.IsPending(farewellLine))
            {
                skipped = SkipRequested();
                yield return null;
            }
            if (skipped)
            {
                ClearVoice();
                if(story) yield return story.MoveLids(this,true,.09f);
            }
            if (waterPose && crane) crane.position = waterPose.position;
            if (crane) crane.gameObject.SetActive(false);
            Shader.SetGlobalVector(WaterMask, Vector4.zero);
            if(skipped && story) yield return story.MoveLids(this,false,.24f);
            for (float silence=0; !skipped && !SkipRequested() && silence<quietSeconds; silence+=Time.deltaTime)
                yield return null;
            IsPresenting = false;
            ReleaseControls();
            GameEvents.RaiseStorySignal("last-line");
        }

        private void PrepareDockSupport(Vector3 position)
        {
            farewellPosition = position;
            dockSupportLift = 0f;
            dockSupportWeight = 1f;
            handContactWeight = 0f;
            var rig = crane ? crane.GetComponentInChildren<Animator>() : null;
            if (!rig || !rig.isHuman) return;
            leftKnee = rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightKnee = rig.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            leftAnkle = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightAnkle = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            chest = rig.GetBoneTransform(HumanBodyBones.Chest);
            rightUpperArm = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightForearm = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = rig.GetBoneTransform(HumanBodyBones.RightHand);
            rightKnuckle = rig.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        }

        private void LateUpdate()
        {
            if (!staged || !IsPresenting || !crane || Time.deltaTime<=0) return;

            float lift = 0f;
            if (dockSupportWeight > 0f && leftKnee && rightKnee && leftAnkle && rightAnkle)
            {
                float knee = Mathf.Min(leftKnee.position.y, rightKnee.position.y) - kneelingKneeClearance;
                float ankle = Mathf.Min(leftAnkle.position.y, rightAnkle.position.y) - kneelingAnkleClearance;
                lift = Mathf.Max(0f, crane.position.y - Mathf.Min(knee, ankle)) * dockSupportWeight;
            }
            dockSupportLift = Mathf.MoveTowards(dockSupportLift, lift, kneelCorrectionSpeed * Time.deltaTime);
            crane.position = farewellPosition + Vector3.up * dockSupportLift;
            FitFarewellHand();
        }

        [SerializeField,Range(0,25)] float wristSettle=12;
        private void FitFarewellHand()
        {
            if (handContactWeight <= 0f || !chest || !rightUpperArm || !rightForearm || !rightHand || !rightKnuckle)
                return;

            var along=rightKnuckle.position-rightHand.position;
            var tangent=Vector3.ProjectOnPlane(along,crane.forward);
            if(tangent.sqrMagnitude>.0001f)
            {
                var turn=Quaternion.FromToRotation(along,tangent);
                rightHand.rotation=Quaternion.RotateTowards(Quaternion.identity,turn,wristSettle*handContactWeight)*rightHand.rotation;
            }
            Vector3 palm = Vector3.Lerp(rightHand.position, rightKnuckle.position, .72f);
            Vector3 target = chest.position + crane.TransformDirection(coatContactFromChest);
            Vector3 correction = Vector3.ClampMagnitude(target - palm, maximumHandCorrection) * handContactWeight;
            CraneFootPlant.SolveLimb(rightUpperArm, rightForearm, rightHand, rightHand.position + correction);
        }

        private void FrameFarewell()
        {
            if (!crane || !waterPose || !TryGetComponent<Collider>(out var shoreline)) return;

            Bounds bounds = shoreline.bounds;
            Vector3 waterDirection = Vector3.ProjectOnPlane(waterPose.position - bounds.center, Vector3.up).normalized;
            dockForward = waterDirection;
            dockOut = Vector3.Cross(waterDirection, Vector3.up);
            Vector3 kneelGround = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) +
                waterDirection * kneelAlongDock - dockOut * docksideKneelOffset;
            if (Physics.Raycast(kneelGround + Vector3.up * shorelineGroundSearch, Vector3.down, out var deck,
                    shorelineGroundSearch * 2f, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore) &&
                deck.normal.y > .7f)
                kneelGround = deck.point;
            else if (NavMesh.SamplePosition(kneelGround, out var ground, shorelineGroundSearch, NavMesh.AllAreas))
                kneelGround = ground.position;
            else return;

            Vector3 facing = Vector3.ProjectOnPlane(kneelGround - player.transform.position, Vector3.up);
            if (facing.sqrMagnitude > .01f)
            {
                crane.SetPositionAndRotation(kneelGround, Quaternion.LookRotation(-facing));
                player.FramePeek(kneelGround + Vector3.up * kneelViewHeight);
            }
            else crane.position = kneelGround;
        }

        private static AudioClip LoadAudio(string filename)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(filename);
            var res = Resources.Load<AudioClip>($"Audio/{name}") ?? Resources.Load<AudioClip>(name);
            if (res != null) return res;
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/{filename}")
                ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/Voice/{filename}");
#else
            return null;
#endif
        }
    }
}
