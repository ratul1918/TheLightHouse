using UnityEngine;

namespace TheLightHouse
{
    public enum DanielCue
    {
        Locomotion, Crouch, Jump, Land, Reach, Pickup, DoorOpen, ButtonPress, SwitchToggle,
        ItemInspect, Hide, HoldBreath, FlashlightEquip, FlashlightUnequip, AxeEquip, AxeIdle,
        AxeLightAttack, AxeHeavyAttack, AxeBlock, AxeShove, AxeUnequip, FuelPour,
        GeneratorRepair, HandCrank, RadioTune, JournalInspect, TapeRecorderInteract,
        FuseInsert, FuseRemove, PadlockTurn, KeyInsert, KeyTurn
    }

    public interface IDanielInteractionPose
    {
        DanielCue ViewmodelCue { get; }
        Transform ViewmodelAnchor { get; }
    }

    [DefaultExecutionOrder(140)]
    [DisallowMultipleComponent]
    public sealed partial class DanielViewmodel : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer skin, leftSkin;
        [SerializeField] private Transform leftForearm, rightForearm;
        [SerializeField] private Transform leftHand, rightHand;
        [SerializeField] private Transform leftPalmGuide, rightPalmGuide;
        [SerializeField] private Transform[] leftDigits, rightDigits;
        [SerializeField] private Transform leftSocket, rightSocket, twoHandGripTarget, interactionTarget;
        [SerializeField, Range(0f, 1f)] private float wallConcealment = .58f;
        [SerializeField, Min(0f)] private float gripTravel = .10f;
        [SerializeField, Min(0f)] private float forearmTravel = .38f;
        [SerializeField, Min(0f)] private float dynamoForearmTravel = .48f;
        [SerializeField, Range(0f, 45f)] private float sleeveReachDegrees = 16f;
        [SerializeField, Range(0f, 45f)] private float dynamoSleeveReachDegrees = 34f;
        [SerializeField, Min(.1f)] private float maximumSleeveSpan = .49f;
        [SerializeField, Min(.1f)] private float dynamoSleeveSpan = .64f;
        [SerializeField, Range(0f, 1f)] private float torchCurl = .56f;
        [SerializeField] Vector3 photoSeat = new(.111f,-.107f,.51f);
        [SerializeField] Vector3 torchSeat = new(.028f,.056f,-.181f);
        [SerializeField, Range(-90f, 90f)] float torchRoll = -36f;
        [SerializeField] Vector3 torchBarrelOffset = new(0f, -.002f, .026f);
        [SerializeField] Vector3 axeSeat = new(.052f,-.024f,.065f);
        [SerializeField] Vector3 readyAxis = new(-.18f,.65f,.74f);
        [SerializeField] Vector3 braceAxis = new(-.52f,.68f,.51f);
        [SerializeField, Min(.04f)] float braceSeconds=.12f;
        [SerializeField, Range(-90,90)] float carryRoll = 25f;
        [SerializeField] Vector3 lowCarry = new(.032f,-.046f,0f);
        float brace;
        [SerializeField, Range(0f, 1f)] private float torchPocketDrop = .32f;
        [SerializeField, Range(0f, 1f)] private float toolCurl = .64f;
        [SerializeField, Range(0f, 1f)] private float axeCurl = .84f;
        [SerializeField, Range(0f, 1f)] private float smallGripCurl = .54f;
        [SerializeField, Min(0f)] private float pickupReturnSeconds = .12f;
        [SerializeField, Min(.01f)] private float axePocketSeconds = .28f;
        [SerializeField, Range(0f, 180f)] private float axeGripTurn = 110f;
        [SerializeField, Range(0f, 90f)] private float axeSupportRoll = 55f;
        [SerializeField, Range(0f,.025f)] float strideShift = .009f;
        [SerializeField, Range(0f,.02f)] float strideDrop = .006f;
        float dropLag;
        [SerializeField, Range(0f,.06f)] float sprintLowering = .026f;
        float runWeight;
        [SerializeField, Min(0f)] private float swayStrength = .0018f;
        [SerializeField, Min(0f)] private float poseResponse = 13f;

        private static readonly int Gait = Animator.StringToHash("Gait");
        private static readonly int TorchLocomotion = Animator.StringToHash("Base Layer.Flashlight");
        private static readonly int[] States = BuildStates();

        private FirstPersonController player;
        private PlayerHealthState health;
        private AxeCombat axe;
        private Transform crankRightGrip, axeMainGrip, axeSupportGrip, heldEquipmentSupport;
        private GameObject axePresentation;
        private Quaternion axeRestRotation;
        private Transform collectedAxe, collectedGrip;
        private float collectedReturnSeconds;
        private Vector3 axePickupAxisInView;
        private CrankStation activeCrank;
        private Transform heldSupportContact;
        private float heldSupportBlend;
        private Transform view;
        private Camera poseCamera;
        private Transform authoredAnchor;
        private Transform contactSurface;
        private Vector3 contactPoint;
        private RadioSignalTracker tunedRadio;
        private Quaternion lastCameraRotation;
        [SerializeField, Range(0,.02f)] float handInertia=.009f;
        private float speedLag, strideLag;
        private Vector2 sway;
        private Hand left;
        private Hand right;
        private float draw;
        private float wall;
        private float remaining;
        private float actionDuration;
        [SerializeField, Min(0)] float contactArc = .032f;
        private float reach;
        float CrankReleaseSeconds => Mathf.Max(releaseDuration, .265f);
        float releaseReach;
        private bool releasing;
        private float pickupStarted;
        private float pickupDuration;
        private float pickupProgress;
        private Vector3 pickupTargetInView;
        private Grip pickupGrip;
        private Hold pickupShape;
        private float previousDraw;
        private Vector3 heldGripPoint;
        private float heldGripBlend;
        private bool grounded;
        private bool reading;
        private bool held;
        private bool visible;
        private bool axeWasEquipped;
        private float contactPocket;
        private IInteractable interactionOwner;
        private Interactor interactionSource;
        private int currentState;
        private DanielCue cue;

        public Transform RightHandSocket => rightSocket;
        public Transform LeftHandSocket => leftSocket;
        public Transform TwoHandGripTarget => twoHandGripTarget;
        public Transform InteractionTarget => interactionTarget;
        public bool IsReady => animator && animator.runtimeAnimatorController && animator.avatar &&
            animator.avatar.isValid && skin && skin.sharedMesh && leftSkin && leftSkin.sharedMesh && leftHand && rightHand && rightSocket;
        [SerializeField] GameObject posedTorch;
        [SerializeField] DanielHandPoses handPoses;
        DanielHandPoses poses;
        internal GameObject PosedTorch => posedTorch;
        internal Material Fabric => skin ? skin.sharedMaterial : null;
        internal bool TorchVisible => visible && !EquipmentInteraction && !PresentingAxe && draw > .02f;
        internal bool UsesBothHands => EquipmentInteraction;
        internal bool EquipmentInteraction => heldEquipmentSupport || remaining > 0f &&
            (interactionOwner is PhysicalControl && IsContactCue(cue) || cue is DanielCue.FuelPour or DanielCue.HandCrank or
                DanielCue.RadioTune or DanielCue.KeyTurn);
        private bool AxeEquipped => axe && axe.isActiveAndEnabled && axe.IsEquipped;
        private bool PresentingAxe => AxeEquipped || (remaining > 0f && cue == DanielCue.AxeUnequip);

        void SetSkins(bool show, bool replaceRight = false, bool replaceLeft = false)
        {
            if (!show) HandleBounce(false);
            bool showRight = show && !replaceRight;
            if (skin && skin.enabled != showRight) skin.enabled = showRight;
            bool showLeft = show && !replaceLeft;
            if (leftSkin && leftSkin.enabled != showLeft) leftSkin.enabled = showLeft;
            if (poses && !replaceLeft && !replaceRight) poses.Hide();
        }

        private void Awake()
        {
            player = GetComponentInParent<FirstPersonController>();
            if (!player || !IsReady)
            {
                SetSkins(false);
                enabled = false;
                return;
            }
            if (handPoses)
            {
                poses = Instantiate(handPoses, transform, false);
                UseViewmodelRendering(poses.transform);
                poses.Hide();
            }
            // Submesh zero is the bandaged hand. Leave the selected jacket dye alone.
            cotton = new MaterialPropertyBlock();
            skin.GetPropertyBlock(cotton,0);
            cotton.SetColor("_BaseColor", new Color(1.21f,1.18f,1.14f));
            skin.SetPropertyBlock(cotton,0);
            dynamoCotton=new MaterialPropertyBlock();
            skin.GetPropertyBlock(dynamoCotton,0);
            normalProbe=skin.lightProbeUsage;
            KeeperProfile.ApplySleeves(skin);
            jacket = new MaterialPropertyBlock();
            skin.GetPropertyBlock(jacket,1);
            dynamoJacket = new MaterialPropertyBlock();
            skin.GetPropertyBlock(dynamoJacket,1);
            KeeperProfile.ApplySleeves(leftSkin);
            poseCamera = GetComponentInParent<Camera>();
            view = poseCamera.transform;
            health = player.GetComponent<PlayerHealthState>();
            left = new Hand(view, leftForearm, leftHand, leftPalmGuide, leftDigits);
            right = new Hand(view, rightForearm, rightHand, rightPalmGuide, rightDigits);
            lastCameraRotation = view.rotation;
            if (LoadingScreenUI.Instance && LoadingScreenUI.Instance.FullyCovered)
                UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += PrimeSleeve;
        }

        // First draw of the skinned sleeve otherwise compiles the overlay variant at the crank.
        bool primedSkin, savedSkin;
        void PrimeSleeve(UnityEngine.Rendering.ScriptableRenderContext _, Camera camera)
        {
            if (!LoadingScreenUI.Instance || !LoadingScreenUI.Instance.FullyCovered)
            {
                UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= PrimeSleeve;
                return;
            }
            if (!skin || camera.cameraType!=CameraType.Game ||
                (camera.cullingMask & (1<<skin.gameObject.layer))==0) return;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= PrimeSleeve;
            savedSkin=skin.enabled;
            primedSkin=true;
            skin.enabled=true;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += FinishSleeve;
        }
        void FinishSleeve(UnityEngine.Rendering.ScriptableRenderContext _, Camera camera)
        {
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= FinishSleeve;
            if (primedSkin && skin) skin.enabled=savedSkin;
            primedSkin=false;
        }

        MaterialPropertyBlock cotton, dynamoCotton, jacket, dynamoJacket;
        UnityEngine.Rendering.LightProbeUsage normalProbe;
        readonly UnityEngine.Rendering.SphericalHarmonicsL2[] bounce = new UnityEngine.Rendering.SphericalHarmonicsL2[1];
        bool atDynamo;
        void HandleBounce(bool active)
        {
            if (active == atDynamo || !skin) return;
            atDynamo=active;
            if (active)
            {
                // The isolated overlay cannot sample the lantern housing. Approximate
                // reflected brass on the moving hand without a new realtime light.
                bounce[0]=RenderSettings.ambientProbe;
                bounce[0].AddAmbientLight(new Color(.124f,.107f,.089f));
                bounce[0].AddDirectionalLight((view.up-view.forward-view.right).normalized,
                    new Color(.98f,.83f,.68f),.46f);
                dynamoCotton.CopySHCoefficientArraysFrom(bounce);
                // Jacket uses a separate submesh, with its own profile dye.
                bounce[0].AddDirectionalLight((view.up-view.right).normalized,new Color(.82f,.87f,1f),.68f);
                dynamoJacket.CopySHCoefficientArraysFrom(bounce);
            }
            skin.lightProbeUsage=active ? UnityEngine.Rendering.LightProbeUsage.CustomProvided : normalProbe;
            skin.SetPropertyBlock(active ? dynamoCotton : cotton,0);
            skin.SetPropertyBlock(active ? dynamoJacket : jacket,1);
        }

        private void OnEnable()
        {
            GameEvents.ViewmodelInteractionChanged += Interaction;
            GameEvents.ReadingStateChanged += Reading;
            GameEvents.FlashlightToggled += LightSwitch;
            GameEvents.PlayerRespawned += ResetVisual;
        }

        private void OnDisable()
        {
            GameEvents.ViewmodelInteractionChanged -= Interaction;
            GameEvents.ReadingStateChanged -= Reading;
            GameEvents.FlashlightToggled -= LightSwitch;
            GameEvents.PlayerRespawned -= ResetVisual;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= PrimeSleeve;
            FinishSleeve(default, null);
            ClearCollectedAxe();
            SetSkins(false);
        }

        internal void TorchPose(float amount, float obstruction)
        {
            draw = amount;
            wall = obstruction;
        }

        public void AttachProp(Transform prop, Transform grip, bool leftHandGrip, Quaternion rotation)
        {
            var socket = leftHandGrip ? leftSocket : rightSocket;
            if (!prop || !socket || !skin) return;
            prop.SetParent(socket, false);
            AlignProp(prop, grip, rotation);
            UseViewmodelRendering(prop);
        }

        private void UseViewmodelRendering(Transform prop)
        {
            foreach (var renderer in prop.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = skin.gameObject.layer;
                renderer.renderingLayerMask = skin.renderingLayerMask;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        internal static void AlignProp(Transform prop, Transform grip, Quaternion rotation)
        {
            prop.SetLocalPositionAndRotation(Vector3.zero, rotation);
            if (grip) prop.position += prop.parent.position - grip.position;
        }

        internal void BeginEquipmentPose(Transform support)
        {
            player.FpvHands?.HolsterForHands();
            heldEquipmentSupport = support;
            heldSupportContact = null;
            heldSupportBlend = 0f;
        }

        internal void AimEquipmentSupport(Transform contact, float weight)
        {
            heldSupportContact = contact;
            heldSupportBlend = weight;
        }

        internal void AimHeldGrip(Vector3 point, float weight)
        {
            heldGripPoint = point;
            heldGripBlend = weight;
        }

        internal void EndEquipmentPose(Transform support)
        {
            if (heldEquipmentSupport != support) return;
            heldEquipmentSupport = null;
            heldSupportContact = null;
            heldSupportBlend = 0f;
            heldGripBlend = 0f;
        }

        internal void BindAxe(AxeCombat owner, GameObject presentation, Transform mainGrip, Transform supportGrip)
        {
            axe = owner;
            axePresentation = presentation;
            axeMainGrip = mainGrip;
            axeSupportGrip = supportGrip;
            axeRestRotation = presentation.transform.localRotation;
        }

        internal void CollectAxeVisual(Transform prop, Transform grip, float duration)
        {
            ClearCollectedAxe();
            if (!IsReady || !leftSocket) return;
            collectedAxe = prop;
            collectedGrip = grip;
            collectedReturnSeconds = duration;
            prop.SetParent(leftSocket, true);
            UseViewmodelRendering(prop);
        }

        private void ClearCollectedAxe()
        {
            if (collectedAxe)
            {
                collectedAxe.gameObject.SetActive(false);
                Destroy(collectedAxe.gameObject);
            }
            collectedAxe = collectedGrip = null;
        }

        internal void AxePose(DanielCue action, float duration)
        {
            if (AxeEquipped && visible) Play(action, duration);
        }

        internal void CancelAxeBlock()
        {
            if (cue == DanielCue.AxeBlock) Cancel();
        }

        private void ResetVisual()
        {
            Cancel();
            heldEquipmentSupport = null;
            heldSupportContact = null;
            heldSupportBlend = 0f;
            heldGripBlend = 0f;
            tunedRadio = null;
            reading = false;
            grounded = player && player.Grounded;
            if (view) lastCameraRotation = view.rotation;
            sway = Vector2.zero;
            speedLag=strideLag=dropLag=0;
            currentState = 0;
        }

        private void LightSwitch(bool on)
        {
            if (!posedTorch && visible && !AxeEquipped && draw > .98f && remaining <= 0f) Play(DanielCue.SwitchToggle,.22f);
        }

        private void Reading(ReadingStateChangedEvent change)
        {
            reading = change.IsReading;
            if (reading) Cancel();
        }

        private void Interaction(Interactor source, IInteractable target, bool started)
        {
            if (!source || !source.transform.IsChildOf(player.transform)) return;
            if (!started)
            {
                if (!ReferenceEquals(target, interactionOwner)) return;
                // The full-screen starter already hid the reach. Do not replay it
                // against the old world anchor as the player turns to escape.
                if (target is Generator && cue == DanielCue.GeneratorRepair) Cancel();
                else if (held && target is CrankStation)
                {
                    held = false;
                    releaseReach=reach;
                    Play(DanielCue.HandCrank, CrankReleaseSeconds);
                    releasing=true;
                }
                else if (held && cue == DanielCue.Pickup)
                {
                    held = false;
                    Play(DanielCue.Pickup, collectedAxe ? collectedReturnSeconds : pickupReturnSeconds);
                }
                else if (held && IsContactCue(cue) && !EquipmentInteraction)
                {
                    held=false;
                    releaseReach = reach;
                    Play(cue,releaseDuration);
                    releasing=true;
                }
                else if (held) Cancel();
                return;
            }

            if (target is CrankStation { CanUse: false } ||
                target is LockedRoomDoor { IsLocked: true, CanStartKeyTurn: false }) return;
            interactionOwner = target;
            interactionSource = source;
            var authored = target as IDanielInteractionPose;
            authoredAnchor = authored?.ViewmodelAnchor;
            (contactSurface, contactPoint) = source.Contact;
            if(target is Door leaf && contactSurface)
            {
                // The interaction trigger stays in the doorway. Follow the actual swinging leaf.
                contactPoint=leaf.transform.InverseTransformPoint(contactSurface.TransformPoint(contactPoint));
                contactSurface=leaf.transform;
            }
            if (target is LogbookPickup page)
            {
                contactSurface = page.transform;
                contactPoint = Vector3.up * .5f;
            }
            tunedRadio = target as RadioSignalTracker;
            var station = target as CrankStation;
            crankRightGrip = station ? station.RightGrip : null;
            activeCrank = station;
            var action = authored?.ViewmodelCue ?? (target switch
            {
                Door => DanielCue.DoorOpen,
                MealTable => DanielCue.ItemInspect,
                HidingSpot => DanielCue.Hide,
                IWorldPickup => DanielCue.Pickup,
                CrankStation => DanielCue.HandCrank,
                Generator => DanielCue.GeneratorRepair,
                LanternInteract => DanielCue.FuelPour,
                Radio => DanielCue.RadioTune,
                RadioSignalTracker => DanielCue.RadioTune,
                ReelToReelRecording => DanielCue.TapeRecorderInteract,
                LogbookPickup or Ledger => DanielCue.JournalInspect,
                WetFootprints => DanielCue.ItemInspect,
                _ => DanielCue.Reach
            });
            held = target.RequiresHold || target is IReachInteraction;
            if (action == DanielCue.Pickup && target is IReachInteraction)
            {
                pickupStarted = Time.time;
                pickupDuration = source.ReachDuration;
                pickupProgress = 0f;
                pickupGrip = target is KeyItem ? Grip.Pinch : Grip.Palm;
                pickupShape = target switch
                {
                    KeyItem => Hold.Key,
                    FuelCan => Hold.Can,
                    _ => Hold.Relaxed
                };
                axePickupAxisInView = Vector3.zero;
                if (target is Pickup { IsFireAxe: true } axePickup && axePickup.AxeVisual &&
                    axePickup.AxeVisual.Anchor("SupportGrip") is { } support && authoredAnchor)
                {
                    pickupGrip = Grip.Axe;
                    axePickupAxisInView = view.InverseTransformDirection(support.position - authoredAnchor.position);
                }
            }
            Play(action, held ? float.PositiveInfinity : .42f);
        }

        internal void BracePush()
        {
            if(!view || held)return;
            authoredAnchor=null;
            contactSurface=view;
            contactPoint=new Vector3(-.13f,-.12f,.57f);
            Play(DanielCue.Reach,.46f);
        }

        private void Play(DanielCue action, float duration)
        {
            releasing=false;
            cue = action;
            remaining = duration;
            actionDuration = duration;
        }

        private void Cancel()
        {
            held = false;
            authoredAnchor = null;
            crankRightGrip = null;
            activeCrank = null;
            remaining = 0f;
            interactionOwner = null;
            tunedRadio = null;
            interactionSource = null;
            ClearCollectedAxe();
        }

        bool CinematicHands(CinematicView story)
        {
            if (!story || story.Hands == HandMoment.None || story.Weight <= 0f || reading ||
                player.IsHidden || health && health.IsCaught || !story.Busy && (held || EquipmentInteraction ||
                AxeEquipped || draw > .02f || remaining > 0f)) return false;
            visible = false;
            SetSkins(story.Closure < .95f);
            if (leftSocket.gameObject.activeSelf) leftSocket.gameObject.SetActive(false);
            if (rightSocket.gameObject.activeSelf) rightSocket.gameObject.SetActive(false);
            if (axePresentation && axePresentation.activeSelf) axePresentation.SetActive(false);
            lastCameraRotation = view.rotation;
            sway = Vector2.zero;
            transform.localPosition = Vector3.zero;
            float breath = story.Reduced ? 0 : Mathf.Sin(Time.time*1.63f);
            bool frame = story.Hands == HandMoment.Photograph;
            bool reachOut = story.Hands is HandMoment.Reach or HandMoment.Ignite;
            bool seated = story.Hands is HandMoment.Rest or HandMoment.Answer;
            float spread = frame ? photoSeat.x : seated ? .174f : .143f;
            float amount = story.Weight;
            float answer = story.Hands == HandMoment.Answer ? story.Gesture : 0;
            float startle = story.Hands == HandMoment.Flinch ? .057f : 0;
            float height = (frame ? photoSeat.y : -.205f) + breath*.004f - (1-amount)*.18f;
            float depth = frame ? photoSeat.z : .395f;
            float curl = (frame ? .33f : .045f) + .055f*breath - .13f*answer;
            Vector3 a = new(-spread, height + startle + answer*.046f,depth);
            Vector3 b = new(spread, height + startle,depth);
            if (seated)
            {
                a += new Vector3(.018f*answer,-.034f,.035f);
                b += new Vector3(-.012f,-.055f-.095f*answer,.01f);
            }
            if(frame)
            {
                float pause=story.Reduced ? 0 : 4*amount*(1-amount);
                a+=new Vector3(-.009f,-.022f,-.015f)*pause;
                b.y+=.006f*breath;
                curl+=.13f*amount;
            }
            if (!story.Reduced && story.Hands==HandMoment.Flinch)
            {
                b+=new Vector3(.01f,-.035f,.026f)*amount;
                a.z-=.024f*amount;
            }
            if (reachOut)
            {
                a.y -= .36f;
                b = new Vector3(Mathf.Lerp(.21f,.087f,amount),height+.099f*amount,depth+.12f*amount);
                if (!story.Reduced && story.Hands==HandMoment.Reach)
                    b+=new Vector3(.037f,-.028f+breath*.004f,-.016f)*amount;
                curl = .32f * (1-amount) + .075f;
            }
            if(reachOut && story.Hands==HandMoment.Reach)
            {
                float hesitate=story.Reduced ? 0 : Mathf.Sin(amount*Mathf.PI);
                b+=new Vector3(.023f,-.036f,-.047f)*hesitate;
                curl+=hesitate*.11f-.055f*Mathf.SmoothStep(0,1,amount);
                b.y-=.012f*hesitate;
            }
            left.Pose(curl,view.TransformPoint(a),1,gripTravel,forearmTravel,sleeveReachDegrees,Grip.Palm,frame ? Hold.Paper : Hold.Relaxed);
            right.Pose(curl,view.TransformPoint(b),1,gripTravel,forearmTravel,sleeveReachDegrees,Grip.Palm,frame ? Hold.Paper : Hold.Relaxed);
            left.LowerSleeveEdge(poseCamera,maximumSleeveSpan);
            right.LowerSleeveEdge(poseCamera,maximumSleeveSpan);
            return true;
        }

        float breathCycle;
        private void LateUpdate()
        {
            if (!player || !IsReady) return;
            if(Time.timeScale<=0) return;
            if(player.Escape && player.Escape.Active && player.Escape.Reach>0 && poses)
            {
                SetSkins(false,true,true);
                poses.Climb(player.Escape);
                return;
            }
            if (CinematicHands(CinematicView.Current)) { unfold=0; return; }
            float dt = Time.deltaTime;
            var options = GameSettingsManager.Instance ? GameSettingsManager.Instance.CurrentOptions : null;
            bool accessible = options != null && (options.motionSicknessReduction || options.disableBobAndFov || !options.cameraBob);
            bool hasAxe = AxeEquipped;
            bool presentationAllowed = !player.InteractionBlocked ||
                MiniGameScreen.AllowsPose(player) || DevicePopup.AllowsPose(player);
            bool canPresent = !reading && !player.IsHidden && presentationAllowed && !(health && health.IsCaught);
            if (!canPresent) Cancel();
            if (canPresent && !held && hasAxe != axeWasEquipped && !collectedAxe)
                Play(hasAxe ? DanielCue.AxeEquip : DanielCue.AxeUnequip, axePocketSeconds);
            if (canPresent && !hasAxe && previousDraw >= .99f && draw < .99f && remaining <= 0f)
                Play(DanielCue.FlashlightUnequip, .45f);
            if (canPresent && !hasAxe && previousDraw <= .01f && draw > .01f && remaining <= 0f)
                Play(DanielCue.FlashlightEquip, .45f);
            previousDraw = draw;
            axeWasEquipped = hasAxe;

            remaining -= dt;
            if (collectedAxe && (cue != DanielCue.Pickup || remaining <= 0f)) ClearCollectedAxe();
            if (canPresent && tunedRadio && tunedRadio.IsTuning && interactionSource &&
                interactionSource.IsFocusedOn(tunedRadio) && remaining < .10f)
                Play(DanielCue.RadioTune, .20f);
            bool touching = remaining > 0f && IsContactCue(cue) && (!activeCrank || activeCrank.PresentsTo(view.position));
            bool carry = heldEquipmentSupport;
            bool equipped = hasAxe || draw > .02f;
            bool equipping = remaining > 0f && cue is DanielCue.FlashlightEquip or DanielCue.FlashlightUnequip or DanielCue.AxeEquip or DanielCue.AxeUnequip;
            visible = canPresent && !MiniGameScreen.CoversHands && (touching || carry || ((equipped || equipping) && wall < wallConcealment));
            unfold = visible ? Mathf.MoveTowards(unfold, 1f, dt / raiseSeconds) : 0f;
            if (!visible) SetSkins(false);
            if (rightSocket.gameObject.activeSelf != visible) rightSocket.gameObject.SetActive(visible);
            if (leftSocket.gameObject.activeSelf != visible) leftSocket.gameObject.SetActive(visible);

            if (!accessible && visible && remaining <= 0f)
            {
                if (grounded && !player.Grounded && player.VerticalSpeed > 0f) Play(DanielCue.Jump, .24f);
                if (!grounded && player.Grounded) Play(DanielCue.Land, .25f);
            }
            grounded = player.Grounded;

            var stance = hasAxe ? DanielCue.AxeIdle : player.IsCrouching ? DanielCue.Crouch : DanielCue.Locomotion;
            int desired = remaining > 0f ? States[(int)cue] : draw > .98f && !hasAxe && stance == DanielCue.Locomotion
                ? TorchLocomotion : States[(int)stance];
            if (desired != currentState)
            {
                animator.CrossFadeInFixedTime(desired, .09f);
                currentState = desired;
            }
            float gait = player.IsSprinting ? 2f : Mathf.Clamp01(player.Speed / player.Settings.walkSpeed);
            animator.SetFloat(Gait, accessible ? 0f : gait, .10f, dt);

            var angle = (Quaternion.Inverse(lastCameraRotation) * view.rotation).eulerAngles;
            lastCameraRotation = view.rotation;
            float blend = 1f - Mathf.Exp(-poseResponse * dt);
            var delta = new Vector2(Mathf.DeltaAngle(0f, angle.y), Mathf.DeltaAngle(0f, angle.x));
            sway = Vector2.Lerp(sway, accessible ? Vector2.zero : Vector2.ClampMagnitude(delta / Mathf.Max(dt * 60f,.1f), 1.85f), blend);
            bool pickingUp = touching && cue == DanielCue.Pickup;
            reach = Mathf.Lerp(reach, touching && !pickingUp ? 1f : 0f, blend);
            breathCycle = Mathf.Repeat(breathCycle + dt * Mathf.Lerp(2.35f, 1.34f, player.Stamina.Normalized), 2*Mathf.PI);
            float breath = accessible ? 0f : Mathf.Sin(breathCycle) *
                Mathf.Lerp(.001f,.003f,1f-player.Stamina.Normalized);
            bool free = equipped && !accessible && !touching && !carry && !hasAxe && remaining <= 0f;
            runWeight = free ? Mathf.Lerp(runWeight,player.IsSprinting && player.Grounded ? 1 : 0,blend) : 0;
            float speed=Mathf.Clamp01(gait*.5f);
            speedLag=Mathf.Lerp(speedLag,speed,1-Mathf.Exp(-dt*8));
            strideLag=Mathf.Lerp(strideLag,player.VisualStride,1-Mathf.Exp(-dt*17));
            // Arms carry weight: they swing across with the hips and arrive a beat after the eye.
            var walk=player.GaitClock;
            dropLag=Mathf.Lerp(dropLag,walk ? Mathf.Cos(walk.Phase*2f)*walk.Weight : 0,1-Mathf.Exp(-dt*15));
            float stride=free ? strideLag*strideShift : 0;
            float drop=free ? dropLag*strideDrop : 0;
            float settle=free ? handInertia*(speedLag-speed) : 0;
            transform.localPosition = new Vector3(stride-sway.x*swayStrength,
                breath+drop+settle-sway.y*swayStrength-runWeight*sprintLowering-(touching ? 0f : wall*.12f),
                touching ? 0f : settle-wall*.12f);
            if(!visible)
            {
                brace=0f;
                if(axePresentation && axePresentation.activeSelf) axePresentation.SetActive(false);
                return;
            }
            bool turningCrank = touching && cue == DanielCue.HandCrank && crankRightGrip;
            HandleBounce(turningCrank);
            // The handle is on the world camera, the sleeve on its matched-FOV
            // overlay. Preserve the exact sightline without pulling the cuff out.
            // Release only the visual grip. Camera and movement already belong to the player.
            float letGo = turningCrank && releasing ? Mathf.Clamp01(1 - remaining / CrankReleaseSeconds) : 0;
            float withdraw = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,1f,letGo));
            float contactWeight = turningCrank && releasing ? releaseReach*(1-withdraw) : reach;
            float extension = turningCrank ? 0f : forearmTravel;
            float sleeveTurn = turningCrank ? dynamoSleeveReachDegrees : sleeveReachDegrees;
            float sleeveSpan = turningCrank ? Mathf.Min(maximumSleeveSpan,dynamoSleeveSpan) : maximumSleeveSpan;
            float torchContact = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.06f, .40f, draw));
            bool grippingAxe = PresentingAxe && axeMainGrip && axeSupportGrip && !carry && !turningCrank;
            float rightCurl = grippingAxe ? axeCurl : PresentingAxe || turningCrank || carry ? toolCurl :
                Mathf.Lerp(.05f, Mathf.Sqrt(torchCurl), torchContact);
            if(turningCrank)
            {
                float grip = Mathf.SmoothStep(0,1,contactWeight);
                rightCurl = Mathf.Lerp(.16f,Mathf.Min(.72f,toolCurl+.085f),grip*(1-Mathf.SmoothStep(0,1,letGo/.46f)));
            }
            right.Pose(rightCurl,
                turningCrank ? crankRightGrip.position : heldGripPoint,
                turningCrank ? 0 : carry ? heldGripBlend : 0f, gripTravel, extension, sleeveTurn, grippingAxe ? Grip.Axe : Grip.Palm,
                grippingAxe ? Hold.Haft : turningCrank ? Hold.Crank : carry ? Hold.Can : Hold.Torch);
            if(turningCrank)
            {
                right.TurnHandle(poseCamera,crankRightGrip.position,activeCrank.GripFacing,
                    activeCrank.PresentationAngle*Mathf.Deg2Rad,contactWeight,letGo);
                right.Lower(view.up,.48f*(1-contactWeight));
            }
            bool rightVisible = equipped || turningCrank || carry || equipping;
            if (!rightVisible || equipping && !equipped && !PresentingAxe) right.Lower(view.up);
            else if (carry && !turningCrank) right.LowerSleeveEdge(poseCamera, sleeveSpan);
            contactPocket = Mathf.MoveTowards(contactPocket, EquipmentInteraction ? 1f : 0f, dt / axePocketSeconds);
            if (rightVisible && equipped && !carry && !turningCrank)
            {
                float pocket = PresentingAxe ? 0f : (1f - draw) * torchPocketDrop;
                right.Lower(view.up, Mathf.Max(pocket, Mathf.SmoothStep(0f, 1f, contactPocket)));
            }
            if (remaining > 0f && cue is DanielCue.AxeEquip or DanielCue.AxeUnequip)
            {
                float lowered = remaining / actionDuration;
                if (cue == DanielCue.AxeUnequip) lowered = 1f - lowered;
                right.Lower(view.up, Mathf.SmoothStep(0f, 1f, lowered));
            }
            if (!PresentingAxe && equipped && !carry && !turningCrank)
            {
                // Index toward the tail cap, fingertips over the barrel. The beam still faces forward.
                right.Seat(view, Vector3.back, torchSeat, torchContact, torchRoll);
                right.OffsetGrip(view.TransformVector(torchBarrelOffset) * torchContact);
                right.LowerSleeveEdge(poseCamera,maximumSleeveSpan);
            }
            bool bracing = grippingAxe && !touching && remaining > 0f &&
                cue is DanielCue.AxeBlock or DanielCue.AxeLightAttack or DanielCue.AxeHeavyAttack or DanielCue.AxeShove;
            brace = grippingAxe ? Mathf.MoveTowards(brace, bracing ? 1f : 0f, dt / braceSeconds) : 0f;
            UpdateRightSocket(hasAxe, grippingAxe);
            bool showAxe = canPresent && PresentingAxe && !carry && !turningCrank && contactPocket < 1f;
            if (axePresentation && axePresentation.activeSelf != showAxe)
                axePresentation.SetActive(showAxe);
            bool supportAxe = brace > 0f && !touching;
            var aim = carry ? heldEquipmentSupport : supportAxe ? (axeSupportGrip ? axeSupportGrip : twoHandGripTarget) : authoredAnchor;
            Vector3 contact = contactSurface ? contactSurface.TransformPoint(contactPoint) : left.GripPoint;
            Vector3 leftTarget = aim ? aim.position : contact;
            if (carry && heldSupportContact)
                leftTarget = Vector3.Lerp(leftTarget, heldSupportContact.position, heldSupportBlend);
            Grip leftGrip = supportAxe && grippingAxe ? Grip.Axe :
                supportAxe || turningCrank || carry && heldSupportBlend < .5f ? Grip.Palm :
                carry || cue is DanielCue.KeyInsert or DanielCue.FuseInsert or DanielCue.FuseRemove or DanielCue.PadlockTurn or DanielCue.RadioTune or DanielCue.KeyTurn
                    ? Grip.Pinch : cue is DanielCue.ButtonPress or DanielCue.SwitchToggle or DanielCue.TapeRecorderInteract or DanielCue.JournalInspect
                        ? Grip.Index : Grip.Palm;
            float curl = leftGrip == Grip.Axe ? axeCurl : supportAxe || turningCrank || carry && leftGrip == Grip.Palm ? toolCurl :
                leftGrip == Grip.Pinch ? smallGripCurl :
                cue is DanielCue.DoorOpen or DanielCue.FuelPour or DanielCue.GeneratorRepair ? toolCurl :
                leftGrip == Grip.Index ? smallGripCurl : .23f;
            float leftReach = supportAxe || carry ? 1f : reach;
            if(touching && !pickingUp && !turningCrank && !carry && !held && !EquipmentInteraction)
            {
                float phase=1-Mathf.Clamp01(remaining/Mathf.Max(.001f,actionDuration));
                float lead=releasing ? releaseReach : Mathf.SmoothStep(0,1,phase/.38f);
                float release=Mathf.SmoothStep(0,1,releasing ? phase : (phase-.58f)/.42f);
                leftReach=lead*(1-release);
                leftTarget-=view.up*(contactArc*Mathf.Sin(leftReach*Mathf.PI));
                curl=Mathf.Lerp(.09f,curl,releasing ? 1 : Mathf.SmoothStep(0,1,phase/.48f))*(1-.45f*release);
            }
            if (pickingUp && !carry)
            {
                if (held)
                {
                    pickupProgress = pickupDuration > 0f ? (Time.time - pickupStarted) / pickupDuration : 1f;
                    pickupTargetInView = view.InverseTransformPoint(leftTarget);
                }
                float recovery = held ? 1f : Mathf.SmoothStep(0f, 1f, remaining / actionDuration);
                leftReach = Mathf.SmoothStep(0f, 1f, pickupProgress / .65f) * recovery;
                float closure = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, .80f, pickupProgress));
                leftTarget = view.TransformPoint(pickupTargetInView);
                if (!collectedAxe && pickupGrip != Grip.Axe)
                    leftTarget -= view.up * (contactArc * Mathf.Sin(leftReach * Mathf.PI));
                leftGrip = pickupGrip;
                float closed = leftGrip == Grip.Axe ? axeCurl : leftGrip == Grip.Pinch ? smallGripCurl : toolCurl;
                curl = Mathf.Lerp(curl, closed, closure * recovery);
            }
            Hold shape = leftGrip == Grip.Axe ? Hold.Support : carry && leftGrip==Grip.Palm ? Hold.Can :
                pickingUp ? pickupShape : Shape(cue);
            left.Pose(curl, leftTarget, leftReach, gripTravel, extension, sleeveTurn, leftGrip, shape);
            if (supportAxe && grippingAxe)
                left.AlignAxeGrip(axeMainGrip.position - axeSupportGrip.position, leftTarget, 1f,
                    axeGripTurn, float.PositiveInfinity, view.right, axeSupportRoll);
            if (supportAxe) left.Lower(view.up, Mathf.SmoothStep(1,0,brace));
            if (pickingUp && leftGrip == Grip.Axe)
                left.AlignAxeGrip(-view.TransformDirection(axePickupAxisInView), leftTarget, leftReach,
                    axeGripTurn, gripTravel);
            if (!touching && !carry && !supportAxe) left.Lower(view.up);
            else
            {
                if (!carry && !supportAxe && !pickingUp && !turningCrank && (held || EquipmentInteraction))
                    left.Lower(view.up, Mathf.SmoothStep(.48f,0f,unfold));
                if (touching && !held && !pickingUp && !carry && !turningCrank && !EquipmentInteraction)
                    left.Lower(view.up,.48f*(1-leftReach));
                if (pickingUp && !carry) left.Lower(view.up, Mathf.SmoothStep(1f, 0f, leftReach / .7f));
                left.LowerSleeveEdge(poseCamera, sleeveSpan);
            }
            leftSocket.SetPositionAndRotation(left.Contact(leftGrip), leftHand.rotation);
            bool rigidAxe = poses && showAxe && grippingAxe;
            bool rigidBrace = rigidAxe && supportAxe;
            bool contactPose = poses && touching && !carry && !turningCrank && leftGrip != Grip.Axe;
            bool pinch = contactPose && (leftGrip == Grip.Pinch || cue is DanielCue.SwitchToggle or DanielCue.ButtonPress);
            bool open = contactPose && !pinch && (pickingUp || cue is DanielCue.DoorOpen or DanielCue.Reach
                or DanielCue.JournalInspect or DanielCue.ItemInspect or DanielCue.TapeRecorderInteract);
            SetSkins(true, rigidAxe || (posedTorch && TorchVisible), turningCrank || rigidBrace || pinch || open);
            if (poses)
                poses.Present(view, axeMainGrip, axeSupportGrip, rigidAxe, rigidBrace, leftSocket.position,
                    pinch, open, leftTarget, leftReach);
            if (collectedAxe && collectedGrip)
            {
                float follow = 1f - Mathf.Exp(-poseResponse * dt);
                collectedAxe.position += (leftSocket.position - collectedGrip.position) * follow;
            }
        }

        private static bool IsContactCue(DanielCue action) =>
            action is >= DanielCue.Reach and <= DanielCue.ItemInspect or >= DanielCue.FuelPour;

        private void UpdateRightSocket(bool hasAxe, bool grippingAxe)
        {
            Vector3 swing = Vector3.zero;
            if (hasAxe && remaining > 0f)
            {
                float arc = float.IsPositiveInfinity(actionDuration) ? 1f :
                    Mathf.Sin(Mathf.PI*Mathf.Clamp01(1f-remaining/Mathf.Max(.01f,actionDuration)));
                // Preserve the clip's contact frame but ease the initial lift and settling wrist.
                if (cue is DanielCue.AxeHeavyAttack or DanielCue.AxeLightAttack or DanielCue.AxeShove)
                    arc = Mathf.Lerp(arc, Mathf.SmoothStep(0,1,arc), .63f);
                swing = cue switch
                {
                    DanielCue.AxeLightAttack => new Vector3(22f,-47f,26f)*arc,
                    DanielCue.AxeHeavyAttack => new Vector3(-40f,-57f,54f)*arc,
                    DanielCue.AxeBlock => new Vector3(-18f,-16f,31f)*arc,
                    DanielCue.AxeShove => new Vector3(12f,-16f,7f)*arc,
                    _ => Vector3.zero
                };
            }
            if (grippingAxe)
            {
                Vector3 axis = Vector3.Slerp(readyAxis,braceAxis,Mathf.SmoothStep(0,1,brace));
                right.Seat(view, Quaternion.Euler(swing)*axis, axeSeat + lowCarry*(1-brace), 1f);
                right.LowerSleeveEdge(poseCamera,maximumSleeveSpan);
            }
            else if (swing != Vector3.zero) right.Twist(Quaternion.Euler(swing));
            bool aimed = grippingAxe || draw > .02f && !heldEquipmentSupport && !EquipmentInteraction;
            rightSocket.SetPositionAndRotation(right.GripPoint, aimed ? view.rotation : right.GripFrame);
            if (grippingAxe)
            {
                var prop = axePresentation.transform;
                prop.localRotation = axeRestRotation;
                Vector3 haft = axeSupportGrip.position - axeMainGrip.position;
                prop.rotation = Quaternion.AngleAxis(carryRoll*(1-brace),-right.AcrossPalm) *
                    Quaternion.FromToRotation(haft, -right.AcrossPalm) * prop.rotation;
                prop.position += rightSocket.position - axeMainGrip.position;
            }
            if (grippingAxe) twoHandGripTarget.SetPositionAndRotation(axeSupportGrip.position,axeSupportGrip.rotation);
            else if (hasAxe) twoHandGripTarget.SetPositionAndRotation(
                rightSocket.TransformPoint(new Vector3(-.075f,-.11f,.025f)),rightSocket.rotation);
        }

        private static int[] BuildStates()
        {
            var names = System.Enum.GetNames(typeof(DanielCue));
            var hashes = new int[names.Length];
            for (int i = 0; i < names.Length; i++) hashes[i] = Animator.StringToHash("Base Layer." + names[i]);
            return hashes;
        }

        private enum Grip { Palm, Pinch, Index, Axe }

        private sealed class Hand
        {
            private readonly Transform forearm;
            private readonly Transform hand;
            private readonly Transform guide;
            private readonly Transform[] digits;
            private readonly Quaternion[] rest;
            readonly float side;
            private readonly Quaternion armRest;
            private readonly Vector3 armPosition;
            private readonly Quaternion handRest, wristRest;
            private readonly Quaternion sleeveRotation;
            private readonly Vector3 sleeveRest;
            private readonly Quaternion restInView;

            internal Hand(Transform camera, Transform forearm, Transform hand, Transform guide, Transform[] digits)
            {
                this.forearm = forearm;
                this.hand = hand;
                this.guide = guide;
                this.digits = digits;
                armRest = forearm.localRotation;
                armPosition = forearm.localPosition;
                handRest = hand.localRotation;
                wristRest = hand.parent.localRotation;
                sleeveRotation = forearm.parent.localRotation;
                sleeveRest = forearm.parent.localPosition;
                restInView = Quaternion.Inverse(camera.rotation) * hand.rotation;
                rest = new Quaternion[digits.Length];
                side = hand.InverseTransformPoint(digits[12].position).x > 0 ? 1 : -1;
                for (int i = 0; i < digits.Length; i++) rest[i] = digits[i].localRotation;
            }

            Vector3 seatOffset;
            internal Vector3 GripPoint => guide.TransformPoint(seatOffset);
            internal void OffsetGrip(Vector3 delta) => seatOffset += guide.InverseTransformVector(delta);
            internal Quaternion GripFrame => hand.rotation * Quaternion.Inverse(restInView);
            internal void Twist(Quaternion rotation) => hand.rotation = GripFrame * rotation * restInView;
            internal void Place(Vector3 target,float weight) =>
                forearm.parent.position+=(target-GripPoint)*weight;

            internal void Lower(Vector3 up, float weight = 1f) => forearm.parent.position -= .70f * weight * up;

            internal Vector3 AcrossPalm => digits[12].position - digits[3].position;

            // Resolve roll around the tool separately so the cuff follows the elbow below the frame.
            internal void Seat(Transform view, Vector3 axis, Vector3 offset, float weight, float rollBias = 0f)
            {
                Vector3 pivot = GripPoint;
                Vector3 shaft = view.TransformDirection(axis).normalized;
                var turn = Quaternion.FromToRotation(-AcrossPalm,shaft);
                var sleeve = forearm.parent;
                Vector3 reach = Vector3.ProjectOnPlane(turn * (pivot - sleeve.position),shaft);
                Vector3 aim = Vector3.ProjectOnPlane(view.up - view.right*.68f,shaft);
                float roll = Vector3.SignedAngle(reach,aim,shaft) + rollBias;
                turn = Quaternion.AngleAxis(roll,shaft)*turn;
                sleeve.rotation = Quaternion.Slerp(Quaternion.identity,turn,weight)*sleeve.rotation;
                sleeve.position += pivot - GripPoint + view.TransformVector(offset)*weight;
            }

            internal void AlignAxeGrip(Vector3 axis, Vector3 target, float weight, float degrees, float travel,
                Vector3 approach = default, float rollLimit = 0f)
            {
                Vector3 contact = Contact(Grip.Axe);
                var turn = Quaternion.FromToRotation(AcrossPalm, axis);
                var rotation = Quaternion.RotateTowards(Quaternion.identity, turn, degrees * weight);
                if (rollLimit > 0f)
                {
                    Vector3 across = rotation * AcrossPalm;
                    Vector3 reach = Vector3.ProjectOnPlane(rotation * (contact - hand.position), across);
                    Vector3 aim = Vector3.ProjectOnPlane(approach, across);
                    float roll = Vector3.SignedAngle(reach, aim, across);
                    rotation = Quaternion.AngleAxis(Mathf.Clamp(roll, -rollLimit, rollLimit), across) * rotation;
                }
                Vector3 correction = Vector3.ClampMagnitude(target - contact, travel) * weight;
                forearm.rotation = rotation * forearm.rotation;
                forearm.position += contact + correction - Contact(Grip.Axe);
            }

            // The scan starts just below the elbow. Solve a virtual upper arm,
            // then rotate the entire skinned forearm without translating its joints.
            static readonly Unity.Profiling.ProfilerMarker HandleCost=new("Keeper.CrankArm");
            internal void TurnHandle(Camera camera, Vector3 knob, Vector3 axis, float phase, float weight, float letGo)
            {
                using var sample=HandleCost.Auto();
                Transform eye = camera.transform;
                Transform sleeve = forearm.parent;
                Transform wrist = hand.parent;
                Vector3 start = GripPoint;
                Vector3 ray = eye.InverseTransformDirection(knob-eye.position).normalized;
                float lift = Mathf.Sin(phase-.28f);
                float drive = Mathf.Cos(phase);
                // Choose viewmodel depth along the same ray as the world knob.
                float depth = Mathf.Lerp(.461f,.365f,Mathf.InverseLerp(55,85,camera.fieldOfView));
                Vector3 target = eye.position + eye.TransformDirection(ray)*(depth+.009f*drive);
                Vector3 shoulder = eye.TransformPoint(.215f+.012f*drive,-.185f+.015f*lift,-.057f+.017f*lift);
                Vector3 pole = eye.TransformDirection(new Vector3(.70f,-.91f,-.36f));
                Vector3 shaft = axis.normalized;
                Vector3 atRest = wrist.position-sleeve.position;
                Quaternion seat = Quaternion.FromToRotation(-AcrossPalm,shaft);
                Vector3 bearing = Vector3.ProjectOnPlane(seat*atRest,shaft);
                float roll = Vector3.SignedAngle(bearing,Vector3.ProjectOnPlane(-pole,shaft),shaft);
                // Keep the grip axis seated on the spindle. The wrist loads on
                // the downstroke and unwinds slightly behind the handle.
                bool still=CinematicView.Current && CinematicView.Current.Reduced;
                float torque=still?0f:(2.7f*lift-1.5f*drive)*weight*(1-letGo);
                seat = Quaternion.AngleAxis(roll+torque,shaft)*seat;
                Vector3 joint = target + seat*(wrist.position-start);
                Vector3 reach = joint-shoulder;
                const float upper=.303f, lower=.257f;
                float span = Mathf.Clamp(reach.magnitude,.08f,upper+lower-.002f);
                float along = (span*span+upper*upper-lower*lower)/(2*span);
                Vector3 elbow = shoulder + reach.normalized*along +
                    Vector3.ProjectOnPlane(pole,reach).normalized*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                Quaternion bend = Quaternion.FromToRotation(seat*atRest,joint-elbow);
                // Limit the arc to the elbow cone of a tucked arm. The body is
                // outside the overlay, so the scan must end below the lower frustum.
                Vector3 tucked = eye.TransformDirection(new Vector3(-.54f+.08f*drive,.55f-.09f*lift,.68f));
                Vector3 direction = Vector3.Slerp(tucked.normalized,bend*seat*atRest.normalized,.23f);
                Quaternion arm = Quaternion.FromToRotation(seat*atRest,direction)*seat;
                Quaternion grip = Quaternion.RotateTowards(arm,seat,22f+Mathf.Max(0,drive)*3f*weight);
                Vector3 cuff = arm*(sleeve.position-wrist.position)+grip*(wrist.position-start);
                float tangent = Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
                Vector3 plane = eye.up + eye.forward*tangent;
                float room = (-Vector3.Dot(cuff,plane)-.028f)/Mathf.Max(.12f,ray.y+ray.z*tangent);
                target=eye.position+eye.TransformDirection(ray)*Mathf.Clamp(room,.342f,depth);
                float peel = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.60f,letGo));
                grip = Quaternion.AngleAxis(-16f*peel,eye.forward)*grip;
                target += eye.TransformDirection(new Vector3(.036f,-.012f,-.042f))*peel;
                Quaternion original = wrist.rotation;
                sleeve.rotation = Quaternion.Slerp(Quaternion.identity,arm,weight)*sleeve.rotation;
                wrist.rotation = Quaternion.Slerp(Quaternion.identity,grip,weight)*original;
                sleeve.position += Vector3.Lerp(start,target,weight)-GripPoint;
                sleeve.position += eye.TransformDirection(new Vector3(.08f,-.28f,-.055f))*
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.96f,letGo));
            }

            internal void LowerSleeveEdge(Camera camera, float maximumSpan)
            {
                var sleeve = forearm.parent;
                Vector3 edge = camera.WorldToViewportPoint(sleeve.position);
                Vector3 forearmPosition = forearm.position;
                Quaternion forearmRotation = forearm.rotation;
                Vector3 rear = sleeve.position;
                if (edge.z > camera.nearClipPlane && edge.y > -.18f)
                {
                    float depth = Mathf.Max(camera.nearClipPlane + .035f, edge.z - .07f);
                    rear = camera.ViewportToWorldPoint(new Vector3(edge.x, -.18f, depth));
                }
                sleeve.position = forearmPosition + Vector3.ClampMagnitude(rear - forearmPosition, maximumSpan);
                forearm.SetPositionAndRotation(forearmPosition, forearmRotation);
            }

            internal Vector3 Contact(Grip grip) => grip switch
            {
                Grip.Index => FingerTip(5),
                Grip.Pinch => (FingerTip(2) + FingerTip(5)) * .5f,
                _ => GripPoint
            };

            private Vector3 FingerTip(int joint) => Vector3.LerpUnclamped(digits[joint - 1].position, digits[joint].position, 1.55f);

            internal void Pose(float curl, Vector3 target, float reach, float travel, float extension, float sleeveReach, Grip grip, Hold shape)
            {
                seatOffset = shape switch
                {
                    Hold.Crank => new Vector3(0,-.003f,-.005f),
                    Hold.Torch => new Vector3(0,-.003f,-.0074f),
                    Hold.Haft or Hold.Support => new Vector3(0,-.004f,-.008f),
                    _ => Vector3.zero
                };
                var sleeve = forearm.parent;
                sleeve.SetLocalPositionAndRotation(sleeveRest, sleeveRotation);
                forearm.SetLocalPositionAndRotation(armPosition, armRest);
                hand.parent.localRotation = wristRest;
                hand.localRotation = handRest;
                for (int i = 0; i < digits.Length; i++)
                {
                    digits[i].localRotation = rest[i] * FingerTurn(shape,grip,i,curl,side);
                }
                if (reach > .001f)
                {
                    Vector3 contact = Contact(grip);
                    Vector3 destination = Vector3.Lerp(contact, target, reach);
                    var shoulderTurn = Quaternion.FromToRotation(contact - sleeve.position, destination - sleeve.position);
                    sleeve.rotation = Quaternion.RotateTowards(Quaternion.identity, shoulderTurn, sleeveReach * reach) * sleeve.rotation;
                    Vector3 from = Contact(grip) - forearm.position;
                    Vector3 to = destination - forearm.position;
                    var rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(from,to),
                        64f*reach);
                    forearm.rotation = rotation*forearm.rotation;
                    sleeve.position += Vector3.ClampMagnitude(destination - Contact(grip), travel);
                    forearm.position += Vector3.ClampMagnitude(destination - Contact(grip), extension * reach);
                }
            }
        }
    }
}
