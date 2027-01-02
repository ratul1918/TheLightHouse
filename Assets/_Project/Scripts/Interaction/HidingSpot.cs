using UnityEngine;
using UnityEngine.InputSystem;
namespace TheLightHouse
{
    public sealed class HidingSpot : MonoBehaviour,IInteractable
    {
        [SerializeField] string spotId="wardrobe";
        [SerializeField] Transform hidingPose;
        [SerializeField] string prompt="Hide";
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] Transform stalker;
        [SerializeField] PlayerHealthState player;
        [SerializeField,Range(-30,0)] float approachYaw=-22;
        float openYaw;
        // Some cabinets face a wall. He looks out through the side where there is a room to see.
        void FindView()
        {
            openYaw=0;
            if(gameObject.scene.name!="Act4")return;
            var eye=Pose.position+Vector3.up*1.35f;
            float best=-1;
            for(int i=-5;i<=5;i++)
            {
                float seen=6;
                foreach(var hit in Physics.RaycastAll(eye,Pose.rotation*Quaternion.Euler(4,i*15,0)*Vector3.forward,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(transform) && !(player && hit.transform.IsChildOf(player.transform)))seen=Mathf.Min(seen,hit.distance);
                seen-=Mathf.Abs(i)*.16f;
                if(seen<=best)continue;
                best=seen;
                openYaw=i*15;
            }
        }
        internal Quaternion EntryRotation
        {
            get
            {
                // The tower prefab faces open water. Aim the interior slats
                // at the landing, keeping inspection left of the centre stile.
                float yaw=Id switch
                {
                    "lantern-cabinet" when gameObject.scene.name=="Act3" => -83f,
                    "generator-locker" when gameObject.scene.name=="Act2" => approachYaw,
                    _ => openYaw
                };
                return Pose.rotation*Quaternion.Euler(0,yaw,0);
            }
        }
        [SerializeField] float peekYaw=18;
        [SerializeField] float peekPitch=12;
        [SerializeField] float dangerRadius=6;
        [SerializeField] float calmBreathLoudness=1;
        [SerializeField] float scaredBreathLoudness=5;
        [SerializeField] float breathInterval=2;
        [SerializeField] float breathCapacity=5;
        [SerializeField] float breathDrainRate=1;
        [SerializeField] float breathRegen=1;
        [SerializeField] float heldBreathLoudness=.1f;
        [SerializeField] float breathRecoveryDelay=2;
        [SerializeField, Min(0)] float breathEffort=3;
        LockerInterior interior;
        internal bool EmittingBreath {get;private set;}
        float breath;float nextNoise;bool occupied;bool released;
        float breathReadyAt;
        bool rearmed=true;
        StalkerAI investigator;
        bool actTwoReady, hideReported;
        float hiddenSinceKnock;
        internal bool CloseBreathing => stalker && stalker.gameObject.activeInHierarchy &&
            Vector3.Distance(stalker.position,Pose.position)<dangerRadius;
        internal bool BeingChecked => investigator && investigator.InspectingDoor(this);
        internal bool EntrySeen => investigator && investigator.SawEntry(this);
        internal bool Approaching => investigator && investigator.Inspects(this) && !BeingChecked;
        internal bool AfterKnocks => actTwoReady;
        internal bool Listened => hideReported;
        internal float QuietInterval => breathInterval;
        internal float QuietElapsed => hiddenSinceKnock;
        internal bool RecoveringBreath => Time.time < breathReadyAt;
        internal bool HoldingBreath => hold != null && hold.IsPressed() && breath > 0 && !RecoveringBreath;
        InputAction interact,hold;
        public Transform Pose=>hidingPose?hidingPose:transform;
        public float PeekYaw => Id=="generator-locker" && gameObject.scene.name=="Act2" ? Mathf.Max(26f,peekYaw) : gameObject.scene.name=="Act4" ? Mathf.Max(34f,peekYaw) : peekYaw;
        public float PeekPitch=>peekPitch;
        public string Id=>spotId;
        public string Prompt=>prompt;
        public bool RequiresHold=>false;
        public bool Occupied=>occupied;
        /// <summary>Two cabinets in the lantern room kept a pose from an older, shorter tower and hid the player in mid-air sixteen metres below.</summary>
        void Settle()
        {
            if(!hidingPose||Mathf.Abs(hidingPose.position.y-transform.position.y)<2f)return;
            float floor=float.NegativeInfinity;
            foreach(var hit in Physics.RaycastAll(transform.position+Vector3.up*.3f,Vector3.down,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform)&&hit.point.y>floor)floor=hit.point.y;
            if(floor>float.NegativeInfinity)hidingPose.position=new(transform.position.x,floor+.08f,transform.position.z);
        }
        void Awake(){Settle();breath=breathCapacity;if(inputActions){interact=inputActions.FindAction("Player/Interact");hold=inputActions.FindAction("Player/HoldBreath");}}
        void OnEnable(){GameEvents.HidingExited+=Exited;GameEvents.ActTwoKnockingFinished+=KnockingFinished;interact?.Enable();hold?.Enable();}
        void OnDisable(){GameEvents.HidingExited-=Exited;GameEvents.ActTwoKnockingFinished-=KnockingFinished;if(occupied)GameEvents.RaiseHidingExited();Exited();}
        void KnockingFinished(){actTwoReady=true;hiddenSinceKnock=0f;}
        void Exited(){if(interior)interior.Open();if(occupied)rearmed=false;occupied=false;released=false;hiddenSinceKnock=0f;}
        public void Interact()
        {
            if(occupied || !rearmed) return;
            if(!investigator)
            {
                investigator=FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
                if(investigator && investigator.gameObject.scene==gameObject.scene) stalker=investigator.transform;
            }
            FindView();
            occupied=true;
            released=false;
            nextNoise=Time.time+breathInterval;
            GameEvents.RaiseHidingEntered(this);
            if(player && player.CurrentSpot==this && player.GetComponentInChildren<Camera>() is { } eye)
            {
                if(!interior) interior=gameObject.AddComponent<LockerInterior>();
                interior.Enter(eye,EntryRotation,this,stalker);
            }
            interact?.Enable();
        }
        public void StopInteract(){}
        void Update()
        {
            if(Time.timeScale<=0)return;
            if(!occupied){if(interact!=null&&!interact.IsPressed())rearmed=true;return;}
            if(!player || player.IsCaught || player.CurrentSpot!=this){Exited();return;}
            if(interact!=null&&!interact.IsPressed())released=true;
            if(released && interact!=null && interact.WasPressedThisFrame()){GameEvents.RaiseHidingExited();return;}
            bool holding=HoldingBreath;
            if(holding && player.TryGetComponent<FirstPersonController>(out var pc) && pc.Stamina!=null)
            {
                pc.Stamina.Spend(breathEffort*Time.deltaTime,breathRecoveryDelay);
                if(pc.Stamina.Current<=0){breathReadyAt=Time.time+breathRecoveryDelay;holding=false;}
            }
            breath=Mathf.Clamp(breath+(holding?-breathDrainRate:breathRegen)*Time.deltaTime,0,breathCapacity);
            if(holding&&breath<=0)breathReadyAt=Time.time+breathRecoveryDelay;
            GameEvents.RaiseBreathChanged(breath/breathCapacity);
            if (actTwoReady && !hideReported)
            {
                if(investigator && investigator.Inspects(this) || CloseBreathing && !holding)
                    hiddenSinceKnock=0;
                else hiddenSinceKnock += Time.deltaTime;
                if (hiddenSinceKnock >= breathInterval)
                {
                    hideReported = true;
                    GameEvents.RaiseStorySignal("hide-success");
                }
            }
            if(Time.time<nextNoise)return;nextNoise=Time.time+breathInterval;
            float loudness=CloseBreathing?scaredBreathLoudness:calmBreathLoudness;
            EmittingBreath=true;
            try { player.GetComponent<NoiseEmitter>().Emit(holding?heldBreathLoudness:loudness); }
            finally { EmittingBreath=false; }
        }
    }
}
