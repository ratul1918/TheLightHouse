using System;
using UnityEngine;

namespace TheLightHouse
{
    public enum LampState
    {
        Unlit,
        FuelLit,
        CrankPowered,
        Failing,
        Extinguished
    }

    public enum DoorState
    {
        Closed,
        Open,
        Locked,
        Blocked
    }

    public readonly struct NoiseEmittedEvent
    {
        public readonly Vector3 Position;
        public readonly float Loudness;
        public readonly GameObject Source;

        public readonly bool PlayerAction;

        public NoiseEmittedEvent(Vector3 position, float loudness, GameObject source, bool playerAction = false)
        {
            Position = position;
            Loudness = loudness;
            PlayerAction = playerAction;
            Source = source;
        }
    }

    public readonly struct LampStateChangedEvent
    {
        public readonly LampState Previous;
        public readonly LampState Current;
        public readonly float IntensityNormalized;
        public readonly bool IsLit;

        public LampStateChangedEvent(
            LampState previous,
            LampState current,
            float intensityNormalized,
            bool isLit)
        {
            Previous = previous;
            Current = current;
            IntensityNormalized = intensityNormalized;
            IsLit = isLit;
        }
    }

    public readonly struct FuelChangedEvent
    {
        public readonly float Previous;
        public readonly float Current;
        public readonly float Capacity;
        public readonly float Delta;

        public FuelChangedEvent(float previous, float current, float capacity, float delta)
        {
            Previous = previous;
            Current = current;
            Capacity = capacity;
            Delta = delta;
        }
    }

    public readonly struct FigureAdvancedEvent
    {
        public readonly string FigureId;
        public readonly Vector3 From;
        public readonly Vector3 To;
        public readonly int AdvanceIndex;

        public FigureAdvancedEvent(string figureId, Vector3 from, Vector3 to, int advanceIndex)
        {
            FigureId = figureId;
            From = from;
            To = to;
            AdvanceIndex = advanceIndex;
        }
    }

    public readonly struct PlayerHiddenEvent
    {
        public readonly bool IsHidden;
        public readonly string HidingSpotId;

        public PlayerHiddenEvent(bool isHidden, string hidingSpotId)
        {
            IsHidden = isHidden;
            HidingSpotId = hidingSpotId;
        }
    }

    public readonly struct PlayerSpottedEvent
    {
        public readonly string ObserverId;
        public readonly Vector3 PlayerPosition;

        public PlayerSpottedEvent(string observerId, Vector3 playerPosition)
        {
            ObserverId = observerId;
            PlayerPosition = playerPosition;
        }
    }

    public readonly struct StoryBeatTriggeredEvent
    {
        public readonly string Id;

        public StoryBeatTriggeredEvent(string id)
        {
            Id = id;
        }
    }

    public readonly struct ItemCollectedEvent
    {
        public readonly string Id;

        public ItemCollectedEvent(string id)
        {
            Id = id;
        }
    }

    public readonly struct DoorStateChangedEvent
    {
        public readonly string DoorId;
        public readonly DoorState Previous;
        public readonly DoorState Current;

        public DoorStateChangedEvent(string doorId, DoorState previous, DoorState current)
        {
            DoorId = doorId;
            Previous = previous;
            Current = current;
        }
    }

    public readonly struct DawnReachedEvent
    {
        public readonly float NightElapsedSeconds;

        public DawnReachedEvent(float nightElapsedSeconds)
        {
            NightElapsedSeconds = nightElapsedSeconds;
        }
    }

    public readonly struct PageReadEvent
    {
        public readonly string Id;
        public readonly string StoryFlag;
        public PageReadEvent(string id, string storyFlag) { Id = id; StoryFlag = storyFlag; }
    }

    public readonly struct LedgerReadEvent
    {
        public readonly string EntryId;
        public LedgerReadEvent(string entryId) { EntryId = entryId; }
    }

    public readonly struct ReadingStateChangedEvent
    {
        public readonly bool IsReading;
        public readonly float ThreatSpeed;
        public readonly float LampDecayFactor;
        public ReadingStateChangedEvent(bool isReading, float threatSpeed, float lampDecayFactor)
        { IsReading = isReading; ThreatSpeed = threatSpeed; LampDecayFactor = lampDecayFactor; }
    }

    public enum FinalePhase { Flood, Hold, CraneIntervenes, DawnCountdown, Escape }
    public readonly struct FinalePhaseChangedEvent
    {
        public readonly FinalePhase Phase;
        public readonly float Progress;
        public FinalePhaseChangedEvent(FinalePhase phase,float progress){Phase=phase;Progress=progress;}
    }
    public readonly struct DrownedLureEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public DrownedLureEvent(Vector3 position,float radius){Position=position;Radius=radius;}
    }
    public readonly struct CheckpointReachedEvent
    {
        public readonly string Id;
        public readonly Vector3 Position;
        public CheckpointReachedEvent(string id,Vector3 position){Id=id;Position=position;}
    }

    public readonly struct RoomEnteredEvent
    {
        public readonly string RoomId;
        public readonly string DisplayName;
        public readonly int FloorLevel;
        public RoomEnteredEvent(string roomId,string displayName,int floorLevel)
        { RoomId=roomId;DisplayName=displayName;FloorLevel=floorLevel; }
    }

    public static class GameEvents
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetSessionEvents()
        {
            AudioCueRequested = null;
            DrownedPressureChanged = null;
            StormAudioChanged = null;
            LightningAudioRequested = null;
            AudioSubmersionChanged = null;
            NoiseHeard = null;
            NoiseRegistered = null;
            Thunder = null;
            LampChargeChanged = null;
            LampPulse = null;
            CrankActiveChanged = null;
            StaminaChanged = null;
            CatchRequested = null;
            CraneAnimationRequested = null;
            PlayerDeath = null;
            MiniGameLifecycle = null;
            BreathChanged = null;
            PlayerRespawned = null;
            CheckpointRetry = null;
            HidingEntered = null;
            HidingExited = null;
            ActTwoKnockingFinished = null;
            FigureAtDoor = null;
            FrontDoorTried = null;
            StalkerStateChanged = null;
            GameStateChanged = null;
            LampNotLitInTime = null;
            StorySignal = null;
            ObjectiveChanged = null;
            DialogueRequested = null;
            BoatmanPresentationChanged = null;
            FlashlightToggled = null;
            ViewmodelInteractionChanged = null;
            TorchEquippedChanged = null;
            NoiseEmitted = null;
            LampStateChanged = null;
            FuelChanged = null;
            FigureAdvanced = null;
            PlayerHidden = null;
            PlayerSpotted = null;
            StoryBeatTriggered = null;
            ItemCollected = null;
            ItemConsumed = null;
            DoorStateChanged = null;
            DawnReached = null;
            PageRead = null;
            LedgerRead = null;
            ReadingStateChanged = null;
            FinalePhaseChanged = null;
            DrownedLureRequested = null;
            CheckpointReached = null;
            LedgerEndingRead = null;
            DawnThresholdReached = null;
            ServerStormState = null;
            KeeperProfileSelected = null;
            ServerConnectionChanged = null;
            RoomEntered = null;
        }
        public static event Action<AudioCueEvent> AudioCueRequested;
        public static event Action<float> DrownedPressureChanged;
        public static event Action<Transform, float, float, float, float> StormAudioChanged;
        public static event Action<float> LightningAudioRequested;
        public static void RaiseLightningAudio(float delay) => LightningAudioRequested?.Invoke(delay);
        public static void RaiseDrownedPressureChanged(float value) => DrownedPressureChanged?.Invoke(value);
        public static void RaiseStormAudioChanged(Transform owner, float rain, float wind, float ocean, float daylight) =>
            StormAudioChanged?.Invoke(owner, rain, wind, ocean, daylight);
        public static event Action<bool> AudioSubmersionChanged;
        public static void RaiseAudioCue(AudioCueEvent cue) => AudioCueRequested?.Invoke(cue);
        public static void RaiseAudioSubmersionChanged(bool submerged) => AudioSubmersionChanged?.Invoke(submerged);
        public static event Action<NoiseEmittedEvent> NoiseHeard;
        public static event Action<NoiseEmittedEvent> NoiseRegistered;
        public static void RaiseNoiseRegistered(NoiseEmittedEvent e) => NoiseRegistered?.Invoke(e);
        public static event Action Thunder;
        public static event Action<float> LampChargeChanged;
        public static event Action LampPulse;
        public static event Action<bool> CrankActiveChanged;
        public static void RaiseCrankActiveChanged(bool active) => CrankActiveChanged?.Invoke(active);
        public static void RaiseNoiseHeard(NoiseEmittedEvent e) => NoiseHeard?.Invoke(e);
        public static void RaiseThunder() => Thunder?.Invoke();
        public static void RaiseLampChargeChanged(float value) => LampChargeChanged?.Invoke(value);
        public static void RaiseLampPulse() => LampPulse?.Invoke();
        public static event Action<StaminaChangedEvent> StaminaChanged;
        public static event Action CatchRequested;
        public static event Action<Transform, CraneAnimationCue> CraneAnimationRequested;
        public static event Action PlayerDeath;
        internal static event Action<MiniGameResult> MiniGameLifecycle;
        internal static void RaiseMiniGameLifecycle(MiniGameResult result) => MiniGameLifecycle?.Invoke(result);
        public static event Action<float> BreathChanged;
        public static void RaiseBreathChanged(float normalized) => BreathChanged?.Invoke(normalized);
        public static event Action PlayerRespawned;
        internal static event Action CheckpointRetry;
        internal static void RaiseCheckpointRetry() => CheckpointRetry?.Invoke();
        public static event Action<HidingEnteredEvent> HidingEntered;
        public static event Action HidingExited;
        public static event Action ActTwoKnockingFinished;
        public static event Action<FigureAtDoorEvent> FigureAtDoor;
        public static event Action FrontDoorTried;
        public static event Action<StalkerAI.StalkerState> StalkerStateChanged;
        public static void RaiseCatchRequested() => CatchRequested?.Invoke();
        public static void RaiseCraneAnimationRequested(Transform owner, CraneAnimationCue cue) => CraneAnimationRequested?.Invoke(owner, cue);
        public static void RaisePlayerDeath() => PlayerDeath?.Invoke();
        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        public static void RaiseHidingEntered(HidingSpot spot) => HidingEntered?.Invoke(new(spot));
        public static void RaiseHidingExited() => HidingExited?.Invoke();
        public static void RaiseActTwoKnockingFinished() => ActTwoKnockingFinished?.Invoke();
        public static void RaiseFigureAtDoor(DrownedFigure figure) => FigureAtDoor?.Invoke(new(figure));
        public static void RaiseFrontDoorTried() => FrontDoorTried?.Invoke();
        public static void RaiseStalkerStateChanged(StalkerAI.StalkerState state) => StalkerStateChanged?.Invoke(state);
        public static void RaisePlayerSpotted(PlayerSpottedEvent e) => PlayerSpotted?.Invoke(e);
        public static void RaiseFigureAdvanced(FigureAdvancedEvent e) => FigureAdvanced?.Invoke(e);
        public static void RaiseStaminaChanged(StaminaChangedEvent e) => StaminaChanged?.Invoke(e);
        public static void RaisePlayerHidden(PlayerHiddenEvent e) => PlayerHidden?.Invoke(e);
        public static event Action<GameStateChangedEvent> GameStateChanged;
        public static event Action LampNotLitInTime;
        public static event Action<string> StorySignal;
        public static event Action<string> ObjectiveChanged;
        public static event Action<DialogueLine> DialogueRequested;
        public static event Action<Boatman, BoatmanPose> BoatmanPresentationChanged;
        public static void RaiseBoatmanPresentationChanged(Boatman actor, BoatmanPose pose) =>
            BoatmanPresentationChanged?.Invoke(actor, pose);
        public static event Action<TheLightHouse.Voice.VoiceLine> VoiceLineStarted;
        public static event Action<TheLightHouse.Voice.VoiceLine> VoiceLineEnded;
        public static event Action<bool> FlashlightToggled;
        internal static event Action<Interactor, IInteractable, bool> ViewmodelInteractionChanged;
        internal static void RaiseViewmodelInteractionChanged(Interactor source, IInteractable target, bool started) =>
            ViewmodelInteractionChanged?.Invoke(source, target, started);
        public static event Action<bool> TorchEquippedChanged;
        public static void RaiseTorchEquippedChanged(bool equipped) => TorchEquippedChanged?.Invoke(equipped);
        public static void RaiseGameStateChanged(GameStateChangedEvent e) => GameStateChanged?.Invoke(e);
        public static void RaiseLampNotLitInTime() => LampNotLitInTime?.Invoke();
        public static void RaiseStorySignal(string id) { if (!DeviceShowcase.Active) StorySignal?.Invoke(id); }
        public static void RaiseObjectiveChanged(string text) { if (!DeviceShowcase.Active) ObjectiveChanged?.Invoke(text); }
        public static void RequestDialogue(DialogueLine line) => DialogueRequested?.Invoke(line);
        public static void RaiseVoiceLineStarted(TheLightHouse.Voice.VoiceLine line) => VoiceLineStarted?.Invoke(line);
        public static void RaiseVoiceLineEnded(TheLightHouse.Voice.VoiceLine line) => VoiceLineEnded?.Invoke(line);
        public static void RaiseFlashlightToggled(bool isOn) => FlashlightToggled?.Invoke(isOn);
        public static void RaiseStoryBeatTriggered(StoryBeatTriggeredEvent e) => StoryBeatTriggered?.Invoke(e);
        public static void RaiseItemCollected(ItemCollectedEvent e) => ItemCollected?.Invoke(e);
        public static void RaiseDoorStateChanged(DoorStateChangedEvent e) => DoorStateChanged?.Invoke(e);
        public static event Action<NoiseEmittedEvent> NoiseEmitted;
        public static event Action<LampStateChangedEvent> LampStateChanged;
        public static event Action<FuelChangedEvent> FuelChanged;
        public static event Action<FigureAdvancedEvent> FigureAdvanced;
        public static event Action<PlayerHiddenEvent> PlayerHidden;
        public static event Action<PlayerSpottedEvent> PlayerSpotted;
        public static event Action<StoryBeatTriggeredEvent> StoryBeatTriggered;
        public static event Action<ItemCollectedEvent> ItemCollected;
        public static event Action<string> ItemConsumed;
        public static void RaiseItemConsumed(string id) => ItemConsumed?.Invoke(id);
        public static event Action<DoorStateChangedEvent> DoorStateChanged;
        public static event Action<DawnReachedEvent> DawnReached;
        public static event Action<PageReadEvent> PageRead;
        public static event Action<LedgerReadEvent> LedgerRead;
        public static event Action<ReadingStateChangedEvent> ReadingStateChanged;
        public static event Action<FinalePhaseChangedEvent> FinalePhaseChanged;
        public static event Action<DrownedLureEvent> DrownedLureRequested;
        public static event Action<CheckpointReachedEvent> CheckpointReached;
        public static event Action LedgerEndingRead;
        public static event Action<float> DawnThresholdReached;
        public static event Action<ServerStormStateEvent> ServerStormState;
        internal static event Action KeeperProfileSelected;
        internal static void RaiseKeeperProfileSelected() => KeeperProfileSelected?.Invoke();
        public static event Action<ServerConnectionChangedEvent> ServerConnectionChanged;
        public static event Action<RoomEnteredEvent> RoomEntered;
        public static void RaisePageRead(PageReadEvent e) => PageRead?.Invoke(e);
        public static void RaiseLedgerRead(LedgerReadEvent e) => LedgerRead?.Invoke(e);
        public static void RaiseReadingStateChanged(ReadingStateChangedEvent e) => ReadingStateChanged?.Invoke(e);
        public static void RaiseFinalePhaseChanged(FinalePhaseChangedEvent e)=>FinalePhaseChanged?.Invoke(e);
        public static void RaiseDrownedLureRequested(DrownedLureEvent e)=>DrownedLureRequested?.Invoke(e);
        public static void RaiseCheckpointReached(CheckpointReachedEvent e)=>CheckpointReached?.Invoke(e);
        public static void RaiseLedgerEndingRead()=>LedgerEndingRead?.Invoke();
        public static void RaiseDawnThresholdReached(float elapsed)=>DawnThresholdReached?.Invoke(elapsed);
        public static void RaiseServerStormState(ServerStormStateEvent e)=>ServerStormState?.Invoke(e);
        public static void RaiseServerConnectionChanged(ServerConnectionChangedEvent e)=>ServerConnectionChanged?.Invoke(e);
        public static void RaiseRoomEntered(RoomEnteredEvent e)=>RoomEntered?.Invoke(e);
        public static void RaiseDawnReached(DawnReachedEvent e)=>DawnReached?.Invoke(e);

        public static void RaiseNoiseEmitted(NoiseEmittedEvent eventData)
        {
            if (!DeviceShowcase.Active) NoiseEmitted?.Invoke(eventData);
        }

        public static void RaiseLampStateChanged(LampStateChangedEvent eventData)
        {
            if (!DeviceShowcase.Active) LampStateChanged?.Invoke(eventData);
        }

        public static void RaiseFuelChanged(FuelChangedEvent eventData)
        {
            FuelChanged?.Invoke(eventData);
        }
    }
    public readonly struct GameStateChangedEvent
    {
        public readonly GameState Previous;
        public readonly GameState Current;
        public GameStateChangedEvent(GameState previous, GameState current) { Previous=previous; Current=current; }
    }
    public readonly struct StaminaChangedEvent
    {
        public readonly float Current;
        public readonly float Capacity;
        public readonly bool Exhausted;
        public StaminaChangedEvent(float current, float capacity, bool exhausted)
        {
            Current = current; Capacity = capacity; Exhausted = exhausted;
        }
    }
    public readonly struct HidingEnteredEvent
    {
        public readonly HidingSpot Spot;
        public HidingEnteredEvent(HidingSpot spot) { Spot=spot; }
    }
    public readonly struct FigureAtDoorEvent
    {
        public readonly DrownedFigure Figure;
        public FigureAtDoorEvent(DrownedFigure figure) { Figure=figure; }
    }
    public readonly struct ServerStormStateEvent
    {
        public readonly float Intensity;
        public readonly long Sequence;
        public ServerStormStateEvent(float intensity,long sequence){Intensity=intensity;Sequence=sequence;}
    }
    public readonly struct ServerConnectionChangedEvent
    {
        public readonly string Status;
        public readonly bool Connected;
        public ServerConnectionChangedEvent(string status,bool connected){Status=status;Connected=connected;}
    }
}
