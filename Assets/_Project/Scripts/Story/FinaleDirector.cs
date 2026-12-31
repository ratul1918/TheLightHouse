using UnityEngine;

namespace TheLightHouse
{
    public sealed class FinaleDirector : MonoBehaviour
    {
        [SerializeField] FinaleSettings settings;
        [SerializeField] LampController lamp;
        [SerializeField] DrownedManager drowned;
        [SerializeField] PlayerStamina stamina;
        [SerializeField] PlayerHealthState player;
        FinalePhase phase;float phaseTime,extinguishedTime;bool active;
        float crankApproachTime;
        [SerializeField,Min(1)] float darknessDamage=25;
        bool restored;
        internal FinalePhase CurrentPhase => phase;
        internal bool DawnCanAdvance => !CourtyardIntervention.Showing && !KeeperChoice.Pending && active && phase == FinalePhase.DawnCountdown && HoldingLight && player && !player.IsCaught;
        internal float HealthySeconds => phaseTime;
        internal float ApproachRemaining => crankApproachTime;
        internal bool HoldingLight => lamp && lamp.CurrentState is LampState.CrankPowered or LampState.FuelLit;
        internal bool Breaching => active && extinguishedTime>0 && phase!=FinalePhase.Escape;
        internal string BreachWarning => $"Gate breach in {Mathf.CeilToInt(settings.extinguishedGrace-extinguishedTime)}s · −{darknessDamage:0} HP";
        DawnController sunrise;
        void Awake()=>sunrise=FindAnyObjectByType<DawnController>();
        internal string HoldTime => settings ? $"{Mathf.Max(0,Mathf.CeilToInt(settings.holdDuration-phaseTime))}s of steady light left" : "";
        internal string SunriseTime => sunrise && settings ? $"Dawn in {Mathf.Max(0,Mathf.CeilToInt(settings.dawnDuration-sunrise.Seconds))} s" : "Hold until dawn";
        internal float HoldProgress => settings ? Mathf.Clamp01(phaseTime / settings.holdDuration) : 0;
        internal bool ThreatActive => active && phase is FinalePhase.Hold or FinalePhase.CraneIntervenes or FinalePhase.DawnCountdown;
        void OnEnable(){GameEvents.GameStateChanged+=State;GameEvents.StoryBeatTriggered+=Beat;GameEvents.LampStateChanged+=OnLampState;GameEvents.LampPulse+=Pulse;GameEvents.RoomEntered+=EnterRoom;GameEvents.StorySignal+=OnStorySignal;}
        void OnDisable(){GameEvents.GameStateChanged-=State;GameEvents.StoryBeatTriggered-=Beat;GameEvents.LampStateChanged-=OnLampState;GameEvents.LampPulse-=Pulse;GameEvents.RoomEntered-=EnterRoom;GameEvents.StorySignal-=OnStorySignal;}
        void State(GameStateChangedEvent e){if(e.Current==GameState.Finale&&!restored)Begin();}
        void Begin(){active=true;phase=FinalePhase.Flood;phaseTime=0;GameEvents.RaiseFinalePhaseChanged(new(phase,0));GameEvents.RaiseObjectiveChanged("Reach the courtyard and hold the light");}
        void Beat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A5-B01")SetPhase(FinalePhase.Hold);
            if(e.Id=="A5-B02")SetPhase(FinalePhase.CraneIntervenes);
            if(e.Id=="A5-B03")SetPhase(FinalePhase.DawnCountdown);
            if(e.Id=="A5-B04")SetPhase(FinalePhase.Escape);
        }
        void SetPhase(FinalePhase next)
        {
            phase = next;
            phaseTime = extinguishedTime = 0f;
            crankApproachTime = next == FinalePhase.Hold && settings ? settings.crankApproachGrace : 0f;
            GameEvents.RaiseFinalePhaseChanged(new(phase,0));
        }
        void OnStorySignal(string id)
        {
            if (phase == FinalePhase.Hold && id == "first-crank") crankApproachTime = 0f;
        }
        void OnLampState(LampStateChangedEvent e){if(e.Current!=TheLightHouse.LampState.Extinguished)extinguishedTime=0;}
        void Pulse(){if(active&&stamina&&settings)stamina.Spend(settings.pulseStaminaCost,settings.extinguishedGrace);}
        void EnterRoom(RoomEnteredEvent room)
        {
            if (active && phase == FinalePhase.Flood && room.RoomId == "courtyard")
                GameEvents.RaiseStorySignal("courtyard-floods");
        }

        internal void Restore(FinalePhase savedPhase, float healthySeconds = 0, float approachRemaining = -1)
        {
            restored = true;
            active = true;
            SetPhase(savedPhase);
            if (settings && savedPhase == FinalePhase.Hold)
            {
                phaseTime = Mathf.Min(healthySeconds, settings.holdDuration);
                if (approachRemaining >= 0) crankApproachTime = Mathf.Min(settings.crankApproachGrace, approachRemaining);
            }
        }
        void Update()
        {
            if (CourtyardIntervention.Showing || KeeperChoice.Pending) return;
            if (player && (ThreatActive)) player.Danger();
            if(!active||!settings||phase is FinalePhase.Flood or FinalePhase.Escape||!player||player.IsCaught)return;
            crankApproachTime = Mathf.Max(0f, crankApproachTime - Time.deltaTime);
            if(!player.IsRecoveringFromCheckpoint&&crankApproachTime<=0f&&lamp&&lamp.CurrentState==TheLightHouse.LampState.Extinguished&&drowned&&drowned.FiguresAtDoor>=settings.figuresAtDoorForFailure)
            {
                extinguishedTime+=Time.deltaTime;if(extinguishedTime>=settings.extinguishedGrace){extinguishedTime=0;if(player && !player.IsRecoveringFromCheckpoint && !player.Suspended)
                    {
                        GameEvents.RaisePlayerSpotted(new("drowned-at-door",player.transform.position));
                        player.SiegeDamage(darknessDamage,drowned.BreachOrigin(player.transform.position));
                    }}
            }
            else extinguishedTime=0f;
            if(phase==FinalePhase.Hold)
            {
                if (HoldingLight)
                    phaseTime += Time.deltaTime;
                float progress=Mathf.Clamp01(phaseTime/settings.holdDuration);GameEvents.RaiseFinalePhaseChanged(new(phase,progress));
                if(progress>=1)GameEvents.RaiseStorySignal("hold-light");
            }
        }
    }
}
