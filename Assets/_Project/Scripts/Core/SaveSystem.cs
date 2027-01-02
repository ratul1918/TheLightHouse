using System.Collections;
using System.Globalization;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [Serializable] public sealed class GameOptionsData
    {
        // General / Display
        public bool reducedStorm = true;
        public bool disableBobAndFov;
        public float sensitivity = 1f;
        public float volume = 1f;
        [Range(.7f, 1f)] public float renderScale = 1f;
        public bool telemetryEnabled = true;
        public bool vSync = true;
        public int frameRateLimit = 60;
        public int qualityPreset = 0; // -1 is Auto. Values 0–3 select Low through Ultra.
        public int shadowQuality = 1;
        public int textureQuality = 0;
        public float fov = 65f;
        public float brightness = 1f;

        // Audio Channels
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float ambienceVolume = 0.9f;
        public float sfxVolume = 1f;
        public float dialogueVolume = 1f;
        public float voiceVolume = 1f;
        public float radioVolume = 1f;
        public float uiVolume = 1f;
        public float footstepsVolume = 0.85f;
        public float horrorVolume = 1f;
        public bool nightListening;

        // Gameplay
        public bool invertY;
        public float headBobIntensity = 1f;
        public bool cameraBob = true;
        public bool motionSicknessReduction;
        public bool highContrastHud;
        public bool fullHud; // Off keeps readings hidden until they matter.
        public int guidanceLevel; // Standard, Guided, Immersive
        public bool chartEnabled = true;
        public int chartSize = 1;
        public float chartOpacity = .94f;
        public bool objectiveAssistance = true;
        public int difficulty = 1; // 0: Story, 1: Survival, 2: Nightmare

        // Accessibility
        public bool subtitlesEnabled = true;
        public float subtitleSize = 1f;
        public float subtitleBackgroundOpacity = 0.75f;
        public bool reducedFlashing;
        public bool reducedCameraShake;
        public bool toggleInteraction;

        // Controls
        public string inputBindingOverrides = "";

        internal static GameOptionsData Parse(string json)
        {
            var options = new GameOptionsData();
            if (!string.IsNullOrWhiteSpace(json)) JsonUtility.FromJsonOverwrite(json, options);
            return options;
        }

        internal void CopyAudioFrom(GameOptionsData source)
        {
            masterVolume = source.masterVolume;
            volume = source.volume;
            voiceVolume = source.voiceVolume;
            dialogueVolume = source.dialogueVolume;
            radioVolume = source.radioVolume;
            sfxVolume = source.sfxVolume;
            ambienceVolume = source.ambienceVolume;
            musicVolume = source.musicVolume;
            uiVolume = source.uiVolume;
            footstepsVolume = source.footstepsVolume;
            horrorVolume = source.horrorVolume;
            nightListening = source.nightListening;
            subtitlesEnabled = source.subtitlesEnabled;
        }
    }
    [Serializable] public sealed class GameSaveData
    {
        public string act = "Act1";
        public string checkpointId = "start";
        public string rankedRunId;
        public Vector3 checkpoint;
        public bool checkpointUsesTallTower;
        public List<string> items = new();
        public List<string> pages = new();
        public List<string> flags = new();
        public GameOptionsData options = new();
        public int version = -1;
        public string updatedAt;
        public string cloudAccount;
        public int cloudRevision;
        public int cloudLocalVersion = -1;
        public int slotIndex = 1;
        public int highestUnlockedAct = 1;
        internal const int MissionVersion = 1;
        [SerializeField] internal MissionCheckpoint mission;
    }

    internal enum HeldTool { None, TorchOff, TorchOn, Axe }

    [Serializable] internal sealed class MissionCheckpoint
    {
        public int schema;
        public int captureVersion, slot;
        public string profile, task, run, location;
        public float pitch, stamina, exhaustion;
        public bool hasMovement;
        public HeldTool heldTool;
        public float stormSeconds, playSeconds;
        public bool hasSiege, stormBlocked;
        public int stormTurns;
        public float holdSeconds, dawnSeconds, approachSeconds;
        public bool hasFinaleClock;
        public string capturedAt;
        public string act, id, objective;
        public List<string> items, pages, flags;
        public bool hasSpawn, hasLamp, ignited, chargeMode, generatorDead;
        public Vector3 position;
        public Quaternion rotation;
        public float fuel, charge;
        public float hp, bleed;
        public bool ateMeal;

        public bool IsValid(string expectedAct) =>
            schema == GameSaveData.MissionVersion && SaveSystem.IsAct(act) && act == expectedAct &&
            items != null && pages != null && flags != null &&
            (id == "start" || (SaveSystem.IsStableBeat(act, id) && flags.Contains(id))) &&
            captureVersion is >= 0 and <= 2 && float.IsFinite(stormSeconds) && stormSeconds >= 0 && stormTurns is >= 0 and <= 99 &&
            (!hasFinaleClock || float.IsFinite(holdSeconds) && holdSeconds >= 0 &&
                float.IsFinite(dawnSeconds) && dawnSeconds >= 0 && float.IsFinite(approachSeconds) && approachSeconds >= 0) &&
            float.IsFinite(playSeconds) && playSeconds >= 0 && playSeconds < 1e10f &&
            (uint)heldTool <= (uint)HeldTool.Axe &&
            (!hasMovement || float.IsFinite(pitch) && stamina is >= 0 and <= 1 && exhaustion is >= 0 and <= 60) &&
            float.IsFinite(hp) && hp >= 0 && float.IsFinite(bleed) && bleed >= 0 &&
            float.IsFinite(fuel) && float.IsFinite(charge) &&
            (!hasSpawn || (float.IsFinite(position.sqrMagnitude) &&
                float.IsFinite(Quaternion.Dot(rotation, rotation)) && Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .01f));
    }

    public sealed class SaveSystem : MonoBehaviour
    {
        [SerializeField] string fileName = "thelighthouse-save.json";
        [SerializeField] int currentSlot = 1;
        GameSaveData data = new();
        HashSet<string> items = new(), pages = new(), flags = new();
        CloudSaveClient cloud;
        sealed class SlotUpload
        {
            internal CloudSavePayload pending;
            internal bool active;
            internal int attempts;
        }

        readonly SlotUpload[] uploads = { new(), new(), new() };
        string pendingActEntry;
        string objective;
        internal static event Action<string> PersistenceReceipt;
        float playSeconds;
        void Update()
        {
            if (scenePlayer && pendingActEntry == null && !DeviceShowcase.Active)
                playSeconds += Time.deltaTime;
        }

        Transform scenePlayer;
        Vector3 entryPosition;
        static readonly Vector3 TowerFoot = new(.5f, .17f, -2.6f);
        const float TowerFootYaw = 31;
        // The sea threw him here at the end of Act IV. The whole yard lies between him and the lamp.
        static readonly Vector3 PierHead = new(-3.1f, .3f, -24.5f);
        const float PierHeadYaw = 8;
        Quaternion entryRotation;
        internal string CommittedAct => data.mission?.act;
        public GameSaveData Data => data;
        internal bool KnowsChartEntry(string key) => flags.Contains(key);
        internal void DiscoverChartEntry(string key)
        {
            if (flags.Add(key) && data.mission != null && !data.mission.flags.Contains(key))
                data.mission.flags.Add(key);
        }
        WatchLog log;
        internal string WatchRead(string key)
        {
            foreach(var flag in flags)
                if(flag!=null && flag.StartsWith(key,StringComparison.Ordinal))return flag.Substring(key.Length);
            return "";
        }
        internal void WatchValue(string key,string value)
        {
            flags.RemoveWhere(f=>f!=null && f.StartsWith(key,StringComparison.Ordinal));
            data.mission?.flags.RemoveAll(f=>f!=null && f.StartsWith(key,StringComparison.Ordinal));
            DiscoverChartEntry(key+value);
        }
        internal string ChartObjective => objective;
        internal bool HasCommittedStoryFlag(string beatId) => data.mission?.flags?.Contains(beatId) == true;
        public int CurrentSlot => currentSlot;
        public int HighestUnlockedAct => Mathf.Max(1, data.highestUnlockedAct);

        string prefix = "";
        string SlotName(int slot) => slot == 1 ? fileName : $"thelighthouse-save-slot{slot}.json";
        string GetSlotFileName(int slot) => prefix + SlotName(slot);
        string Fallback(int slot) => prefix + $"fallback-save-slot{slot}.json";
        public bool HasSave => HasSlotSave(currentSlot);

        void SelectProfile()
        {
            string name = KeeperProfile.Account;
            string next = "guest-";
            if (!string.IsNullOrEmpty(name))
            {
                using var hash = System.Security.Cryptography.SHA256.Create();
                next = "user-" + BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(name))).Replace("-", "") + "-";
            }
            if (next == prefix) return;
            prefix = next;
            for (int i = 0; i < uploads.Length; i++) uploads[i] = new();
            objective = null;
            ApplyParsedSave(new GameSaveData());
            ImportLegacySlots(name);
            currentSlot = 1;
            GameSaveData latest = null;
            for (int i = 1; i <= 3; i++)
                if (TryPreviewSlot(i, out var candidate) && Newer(candidate, latest))
                {
                    currentSlot = i;
                    latest = candidate;
                }
            if (latest != null) ApplyParsedSave(latest);
        }

        void ImportLegacySlots(string name)
        {
            string root = Application.persistentDataPath;
            string marker = Path.Combine(root, prefix + "slots-v1");
            if (File.Exists(marker)) return;
            try
            {
                for (int slot = 1; slot <= 3; slot++)
                {
                    if (HasSlotSave(slot)) continue;
                    string file = SlotName(slot);
                    foreach (string source in new[] {file, file + ".bak", $"fallback-save-slot{slot}.json"})
                    {
                        var path = Path.Combine(root, source);
                        if (!TryLoadFile(path, out var old)) continue;
                        // The first valid save identifies the owner. Never expose another user's backup.
                        if ((old.cloudAccount ?? "") == (name ?? ""))
                            File.Copy(path, Path.Combine(root, GetSlotFileName(slot)), false);
                        break;
                    }
                }
                File.WriteAllText(marker, "1");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Legacy checkpoint import deferred. Original files retained.");
            }
        }

        public bool HasSlotSave(int slot)
        {
            string baseFile = GetSlotFileName(slot);
            string primary = Path.Combine(Application.persistentDataPath, baseFile);
            string backup = primary + ".bak";
            string fallback = Path.Combine(Application.persistentDataPath, Fallback(slot));
            return File.Exists(primary) || File.Exists(backup) || File.Exists(fallback);
        }

        public bool TryPreviewSlot(int slot, out GameSaveData preview)
        {
            string primary = Path.Combine(Application.persistentDataPath, GetSlotFileName(slot));
            preview = null;
            var emergency = Path.Combine(Application.persistentDataPath, Fallback(slot));
            foreach (var file in new[] { primary, emergency, primary + ".bak" })
                if (TryLoadFile(file, out var saved) && (saved.slotIndex == slot || file == emergency && (saved.mission?.schema ?? 0) == 0) &&
                    (string.IsNullOrEmpty(saved.cloudAccount) || saved.cloudAccount == KeeperProfile.Account) &&
                    Newer(saved, preview)) preview = saved;
            if (preview != null) preview.slotIndex = slot;
            return preview != null;
        }

        static bool Newer(GameSaveData candidate, GameSaveData previous)
        {
            if (previous == null) return true;
            DateTimeOffset.TryParse(candidate.mission?.capturedAt ?? candidate.updatedAt, out var a);
            DateTimeOffset.TryParse(previous.mission?.capturedAt ?? previous.updatedAt, out var b);
            return a > b || a == b && candidate.version > previous.version;
        }

        bool Matches(MissionCheckpoint m, int slot, string id) =>
            m.id == id && (m.captureVersion == 0 || m.slot == slot && m.profile == prefix);

        void Awake()
        {
            var existing = FindObjectsByType<SaveSystem>();
            if (existing.Length > 1) { Destroy(gameObject); return; }
            DontDestroyOnLoad(gameObject);
            // Continue can reach a timed watch before the first save. Initialize
            // the round-trip formatter here without writing or dating a checkpoint.
            _ = DateTime.UtcNow.ToString("O");
            log=gameObject.AddComponent<WatchLog>();
            cloud = FindAnyObjectByType<CloudSaveClient>();
        }

        void OnEnable()
        {
            GameEvents.KeeperProfileSelected += SelectProfile;
            if (KeeperProfile.Ready) SelectProfile();
            GameEvents.ServerConnectionChanged += CloudConnection;
            GameEvents.ItemCollected += Item;
            GameEvents.DoorStateChanged += RoomLock;
            GameEvents.ItemConsumed += ConsumeItem;
            GameEvents.PageRead += Page;
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.CheckpointReached += Checkpoint;
            GameEvents.ObjectiveChanged += TrackObjective;
            GameEvents.PlayerRespawned += RestoreDoors;
        }

        void OnDisable()
        {
            GameEvents.KeeperProfileSelected -= SelectProfile;
            GameEvents.ServerConnectionChanged -= CloudConnection;
            GameEvents.ItemCollected -= Item;
            GameEvents.DoorStateChanged -= RoomLock;
            GameEvents.ItemConsumed -= ConsumeItem;
            GameEvents.PageRead -= Page;
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.CheckpointReached -= Checkpoint;
            GameEvents.ObjectiveChanged -= TrackObjective;
            GameEvents.PlayerRespawned -= RestoreDoors;
        }

        void TrackObjective(string text) => objective = text;

        void Item(ItemCollectedEvent e)
        {
            if(e.Id==CampaignAxeEquipment.ItemId)return;
            if (items.Add(e.Id) && e.Id == "CraneRoomKey") SaveRoomProgress();
        }

        void RoomLock(DoorStateChangedEvent change)
        {
            if (change.DoorId == "crane-room-door" && change.Previous == DoorState.Locked &&
                change.Current != DoorState.Locked) SaveRoomProgress();
        }

        void SaveRoomProgress()
        {
            if (Application.isPlaying && data.mission?.id == "A4-B04" && !flags.Contains("A4-B05"))
                StartCoroutine(CommitBeat("Act4", "A4-B04"));
        }
        static string PickupFlag(string act, string id) => $"pickup/{act}/{id}";
        void ConsumeItem(string id)
        {
            items.Remove(id);
            flags.Add(PickupFlag(SceneManager.GetActiveScene().name, id));
        }

        void Page(PageReadEvent e) => pages.Add(e.Id);
        void Beat(StoryBeatTriggeredEvent e)
        {
            flags.Add(e.Id);
            log?.Beat(e.Id);
            string act = SceneManager.GetActiveScene().name;
            if (Application.isPlaying && data.mission?.act == act && pendingActEntry == null && IsStableBeat(act, e.Id))
                StartCoroutine(CommitBeat(act, e.Id));
            int unlocked = e.Id switch
            {
                "A1-B06" => 2,
                "A2-B07" => 3,
                "A3-B09" => 4,
                "A4-B06" => 5,
                _ => 1
            };
            if (unlocked > data.highestUnlockedAct)
            {
                data.highestUnlockedAct = unlocked;
                Save();
            }
        }

        void Checkpoint(CheckpointReachedEvent e)
        {
            if (Application.isPlaying && data.mission != null) return;
            string activeAct = SceneManager.GetActiveScene().name;
            if (pendingActEntry != null && activeAct != pendingActEntry) return;
            data.checkpointId = e.Id;
            data.checkpoint = e.Position;
            data.checkpointUsesTallTower = true;
            data.act = activeAct;
            Save();
        }

        (Vector3 position, Quaternion rotation) CheckpointPose(string id)
        {
            if (id == "A5-B05" && FindAnyObjectByType<ShorelineEnding>() is { } shore &&
                shore.TryGetComponent<Collider>(out var trigger) && FindAnyObjectByType<BoatEnding>() is { } boat)
            {
                // A rail can obstruct the original footprint. Search the deck toward the ferry.
                Bounds dock = trigger.bounds;
                Vector3 toward = Vector3.ProjectOnPlane(boat.transform.position - dock.center, Vector3.up);
                float spacing = scenePlayer.GetComponent<CharacterController>().radius;
                for (float d = dock.extents.x - spacing; d > 0 && spacing > 0; d -= spacing)
                {
                    var sample = dock.center + Vector3.right * (Mathf.Sign(toward.x) * d);
                    if (!Physics.Raycast(sample, Vector3.down, out var deck, dock.extents.y,
                        CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore) || deck.normal.y < .9f) continue;
                    var safe = deck.point + Vector3.up * .05f;
                    if (CheckpointHasClearance(safe))
                        return (safe, Quaternion.LookRotation(Vector3.ProjectOnPlane(boat.transform.position - safe, Vector3.up)));
                }
            }
            string roomId = id switch
            {
                "A1-B03" or "A1-B05" => "entry-hall",
                "A4-B03" => "hidden-room",
                "A4-B05" => "crane-room",
                _ => null
            };
            if (roomId != null)
            {
                foreach (var room in FindObjectsByType<RoomTrigger>())
                {
                    if (room.RoomId != roomId || room.gameObject.scene != scenePlayer.gameObject.scene) continue;
                    var bounds = room.GetComponent<BoxCollider>().bounds;
                    if (id == "A4-B05")
                    {
                        var floor = new Vector3(bounds.center.x, bounds.min.y + .25f, bounds.center.z);
                        if (NavMesh.SamplePosition(floor, out var stand, 1.5f, NavMesh.AllAreas) &&
                            Mathf.Abs(stand.position.y - bounds.min.y) < 1.25f)
                        {
                            Vector3 foot = stand.position + Vector3.up * .06f;
                            if (CheckpointHasClearance(foot)) return (foot, room.transform.rotation);
                        }
                    }
                    if (Physics.Raycast(bounds.center, Vector3.down, out var ground, bounds.extents.y + .5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                        Vector3.Dot(ground.normal, Vector3.up) > .9f)
                    {
                        Vector3 foot = ground.point + Vector3.up * .04f;
                        if (CheckpointHasClearance(foot)) return (foot, room.transform.rotation);
                    }
                }
            }
            return (entryPosition, entryRotation);
        }

        bool CheckpointHasClearance(Vector3 foot)
        {
            float radius = scenePlayer.GetComponent<CharacterController>().radius;
            float height = scenePlayer.GetComponent<FirstPersonController>().Settings.standingHeight;
            return !Physics.CheckCapsule(foot + Vector3.up * radius,
                foot + Vector3.up * (height - radius), radius,
                CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore);
        }

        internal string ManualSaveBlockReason(bool physicalCommit = false)
        {
            if (!Application.isPlaying || !IsAct(SceneManager.GetActiveScene().name)) return null;
            if (pendingActEntry != null) return "Wait for the scene to finish loading.";
            if (!physicalCommit && DevicePopup.IsOpen) return "Finish using the equipment before saving.";
            if (!physicalCommit && CinematicView.Current && CinematicView.Current.Busy) return "Wait for the scene to finish.";
            var health = scenePlayer ? scenePlayer.GetComponent<PlayerHealthState>() : FindAnyObjectByType<PlayerHealthState>();
            if (!health || health.IsCaught) return "Continue from a checkpoint before saving.";
            if ((scenePlayer && scenePlayer.GetComponent<FirstPersonController>().IsHidden) ||
                data.act == "Act2" && flags.Contains("A2-B03"))
                return "Finish the escape before saving.";
            if (data.mission?.id == "start" && IsAct(data.act))
                return "Wait for the first safe checkpoint.";
            if (scenePlayer && !SafeFoot(out _)) return "Stand on clear ground to save.";
            var stalker = FindAnyObjectByType<StalkerAI>();
            if (stalker && stalker.isActiveAndEnabled && !stalker.PostRevealMode &&
                stalker.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.Climb or
                    StalkerAI.StalkerState.CheckHidingSpot)
                return "Lose Crane before saving.";
            if (FindAnyObjectByType<FinaleDirector>() is { ThreatActive: true })
                return "Hold the light until dawn before saving.";
            return null;
        }

        internal bool SaveToSlot(int slot)
        {
            if (ManualSaveBlockReason() != null) return false;
            int destination = Mathf.Clamp(slot, 1, 3);
            var previousData = data;
            int previousSlot = currentSlot;
            data = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            if (destination != currentSlot)
            {
                data.cloudAccount = null;
                data.cloudRevision = 0;
                data.cloudLocalVersion = -1;
            }
            currentSlot = destination;
            if (scenePlayer && data.mission?.act == scenePlayer.gameObject.scene.name)
                CaptureLive(data.act, data.checkpointId);
            if (PersistCheckpoint()) return true;
            data = previousData;
            currentSlot = previousSlot;
            return false;
        }

        public void SetCurrentSlot(int slot)
        {
            currentSlot = Mathf.Clamp(slot, 1, 3);
            if (!Load()) ApplyParsedSave(new GameSaveData { slotIndex = currentSlot });
        }

        public bool Save() => Save(captureDoors: true);

        internal static bool IsAct(string name) =>
            name != null && name.Length == 4 && name.StartsWith("Act", StringComparison.Ordinal) &&
            name[3] >= '1' && name[3] <= '5';

        internal static bool IsStableBeat(string act, string id) => act switch
        {
            "Act1" => id is "A1-B02" or "A1-B03" or "A1-B04" or "A1-B05",
            "Act2" => id is "A2-B01" or "A2-B02" or "A2-B03",
            "Act3" => id is "A3-B02" or "A3-B03" or "A3-B04",
            "Act4" => id is "A4-B01" or "A4-B02" or "A4-B03" or "A4-B04" or "A4-B05",
            "Act5" => id is "A5-B01" or "A5-B03" or "A5-B04" or "A5-B05" or "A5-B06",
            _ => false
        };

        MissionCheckpoint Snapshot(string act, string id, bool fresh = false)
        {
            var snapshot = new MissionCheckpoint
            {
                schema = GameSaveData.MissionVersion,
                captureVersion = 2, slot = currentSlot, profile = prefix, playSeconds = playSeconds,
                capturedAt = DateTime.UtcNow.ToString("O"),
                act = act,
                id = id,
                items = new(items),
                pages = new(pages),
                flags = new(flags)
            };
            if (!fresh && scenePlayer && scenePlayer.TryGetComponent<PlayerHealthState>(out var health))
                health.CaptureVitals(snapshot);
            return snapshot;
        }

        internal void RecordFirstIgnition(LampController lamp)
        {
            var mission = data.mission;
            // First Light may already have saved the next act synchronously.
            if (pendingActEntry != null || mission?.act != lamp.gameObject.scene.name || !lamp.Ignited) return;
            mission.hasLamp = true;
            mission.fuel = lamp.CurrentFuel;
            mission.ignited = true;
            Save(captureDoors: false);
        }

        public void SaveActEntry(string destination, StoryBeatTriggeredEvent? completedBeat = null)
        {
            CaptureDoors();
            if (Application.isPlaying && IsAct(destination))
            {
                ClearActFlags(destination);
                // ActFlow may receive the event before our Beat listener.
                if (completedBeat is { } beat) { flags.Add(beat.Id); log?.Beat(beat.Id); }
                data.mission = Snapshot(destination, "start");
                if (completedBeat?.Id == "A1-B06" && FindAnyObjectByType<LampController>() is
                    { FirstWatch: true, CurrentState: LampState.FuelLit } lamp)
                {
                    data.mission.hasLamp = true;
                    data.mission.fuel = lamp.CurrentFuel;
                    data.mission.ignited = true;
                }
            }
            pendingActEntry = destination;
            data.act = destination;
            data.checkpointId = "start";
            data.checkpoint = Vector3.zero;
            PersistCheckpoint();
        }

        void ClearActFlags(string act)
        {
            string beats = $"A{act[3]}-B";
            string doors = DoorPrefix(act);
            flags.RemoveWhere(flag => flag != null &&
                (flag.StartsWith(beats, StringComparison.Ordinal) || flag.StartsWith(doors, StringComparison.Ordinal) ||
                    flag.StartsWith(PickupFlag(act, ""), StringComparison.Ordinal) ||
                    flag.StartsWith($"physical/{act}/", StringComparison.Ordinal)));
        }

        IEnumerator CommitBeat(string act, string id)
        {
            var owner = data;
            var player = scenePlayer;
            // The beat publishes its objective after subscribers run.
            yield return null;
            if (data != owner || !scenePlayer || scenePlayer != player || SceneManager.GetActiveScene().name != act ||
                pendingActEntry != null || !flags.Contains(id) || id == "A4-B04" && flags.Contains("A4-B05")) yield break;
            CaptureLive(act, id);
            PersistCheckpoint();
        }

        /// <summary>Each finished turn of the crank, and each answer to what it brought, is kept.</summary>
        internal void CommitSiege() => Commit("Act3");
        /// <summary>Whom Daniel gave the light to is kept the moment it is decided.</summary>
        internal void CommitFinale() => Commit("Act5");

        void Commit(string act)
        {
            var mission = data.mission;
            if (pendingActEntry != null || !scenePlayer || mission?.act != act || !IsStableBeat(act, mission.id) ||
                scenePlayer.TryGetComponent<PlayerHealthState>(out var health) && health.IsCaught) return;
            CaptureLive(act, mission.id);
            PersistCheckpoint();
        }

        bool SafeFoot(out Vector3 foot)
        {
            foot = scenePlayer.TryGetComponent<GalleryEscape>(out var ladder) && ladder.Active ? ladder.SafePosition : scenePlayer.position;
            if (!Physics.Raycast(foot + Vector3.up * .25f, Vector3.down, out var hit, .55f,
                CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .7f) return false;
            foot.y = Mathf.Max(foot.y, hit.point.y + .025f);
            return CheckpointHasClearance(foot);
        }

        void CaptureLive(string act, string id)
        {
            CaptureDoors();
            var mission = Snapshot(act, id);
            if (scenePlayer.TryGetComponent<GalleryEscape>(out var ladder) && ladder.CarryingTorch)
                mission.heldTool = ladder.Lit ? HeldTool.TorchOn : HeldTool.TorchOff;
            else if (scenePlayer.GetComponentInChildren<FPVFlashlightHandsController>() is { IsEquipped: true } torch)
                mission.heldTool = torch.IsOn ? HeldTool.TorchOn : HeldTool.TorchOff;
            mission.task = IslandChart.SavedTask;
            if (act == "Act5" && FindAnyObjectByType<FinaleDirector>() is { } finale)
            {
                mission.hasFinaleClock = true;
                mission.holdSeconds = finale.HealthySeconds;
                mission.approachSeconds = finale.ApproachRemaining;
                mission.dawnSeconds = FindAnyObjectByType<DawnController>()?.Seconds ?? 0;
            }
            var controller = scenePlayer.GetComponent<FirstPersonController>();
            if (controller && controller.Stamina)
            {
                mission.hasMovement = true;
                mission.pitch = controller.ViewPitch;
                mission.stamina = controller.Stamina.Normalized;
                mission.exhaustion = controller.Stamina.RemainingLock;
            }
            if (act == "Act3" && FindAnyObjectByType<StormEndCondition>() is { } storm)
            {
                mission.stormSeconds = storm.LegacySeconds;
                mission.hasSiege = true;
                mission.stormTurns = storm.TurnsDone;
                mission.stormBlocked = storm.Blocked;
            }
            mission.objective = objective;
            mission.hasSpawn = true;
            if (SafeFoot(out var foot))
            {
                mission.position = foot;
                mission.rotation = scenePlayer.rotation;
            }
            else (mission.position, mission.rotation) = CheckpointPose(id);
            mission.location = IslandChart.RoomAt(mission.position);
            var lamp = FindAnyObjectByType<LampController>();
            if (lamp)
            {
                mission.hasLamp = true;
                mission.fuel = lamp.CurrentFuel;
                mission.charge = lamp.Charge;
                mission.ignited = lamp.Ignited;
                mission.chargeMode = lamp.ChargeMode;
            }
            var generator = FindAnyObjectByType<Generator>();
            mission.generatorDead = generator && generator.IsDead;
            data.mission = mission;
            data.act = act;
            data.checkpointId = id;
            data.checkpoint = mission.position;
            data.checkpointUsesTallTower = true;
        }

        bool PersistCheckpoint()
        {
            bool ok = Save(captureDoors: false);
            PersistenceReceipt?.Invoke(!ok ? "Unable to save" : string.IsNullOrEmpty(KeeperProfile.Account)
                ? "Checkpoint saved" : online ? "Checkpoint saved · sending to the server"
                : "No connection · saved on this computer");
            return ok;
        }

        internal string ReadPhysicalState(string id)
        {
            if (DeviceShowcase.Active) return null;
            string prefix = id == "fuel-pour" ? "physical/fuel-pour/" : $"physical/{SceneManager.GetActiveScene().name}/{id}/";
            foreach (string flag in flags)
                if (flag?.StartsWith(prefix, StringComparison.Ordinal) == true) return flag.Substring(prefix.Length);
            return null;
        }

        internal void WritePhysicalState(string id, string value, string inventoryItem = null, LampController lamp = null)
        {
            if (DeviceShowcase.Active) return;
            string act = SceneManager.GetActiveScene().name;
            string prefix = id == "fuel-pour" ? "physical/fuel-pour/" : $"physical/{act}/{id}/";
            flags.RemoveWhere(flag => flag?.StartsWith(prefix, StringComparison.Ordinal) == true);
            flags.Add(prefix + value);
            if (!Application.isPlaying || data.mission?.act != act) return;
            if (scenePlayer && ManualSaveBlockReason(physicalCommit: true) == null)
            {
                CaptureLive(act, data.checkpointId);
                PersistCheckpoint();
                return;
            }
            var mission = data.mission;
            mission.flags.RemoveAll(flag => flag?.StartsWith(prefix, StringComparison.Ordinal) == true);
            mission.flags.Add(prefix + value);
            if (id == FusePanel.SaveKey) mission.objective = objective;
            // Gear Factory can finish between the generator and darkness checkpoints.
            if (id == "generator-restart" && flags.Contains("A3-B05") && !mission.flags.Contains("A3-B05"))
                mission.flags.Add("A3-B05");
            if (!string.IsNullOrEmpty(inventoryItem))
            {
                mission.items.Remove(inventoryItem);
                if (items.Contains(inventoryItem)) mission.items.Add(inventoryItem);
                string consumed = PickupFlag(act, inventoryItem);
                if (flags.Contains(consumed) && !mission.flags.Contains(consumed)) mission.flags.Add(consumed);
            }
            if (lamp)
            {
                mission.hasLamp = true;
                mission.fuel = lamp.CurrentFuel;
                mission.charge = lamp.Charge;
                mission.ignited = lamp.Ignited;
                mission.chargeMode = lamp.ChargeMode;
            }
            Save(captureDoors: false);
        }

        static readonly Unity.Profiling.ProfilerMarker SaveSample = new("Keeper.SaveSnapshot");
        static readonly Unity.Profiling.ProfilerMarker DiskSample = new("Keeper.AtomicWrite");
        private bool Save(bool captureDoors)
        {
            using var sample=SaveSample.Auto();
            log?.Snapshot();
            if (captureDoors && data.mission == null) CaptureDoors();
            data.items = new(data.mission?.items ?? (IEnumerable<string>)items);
            data.pages = new(data.mission?.pages ?? (IEnumerable<string>)pages);
            data.flags = new(data.mission?.flags ?? (IEnumerable<string>)flags);
            data.slotIndex = currentSlot;
            if (data.mission != null)
            {
                data.mission.run = data.rankedRunId;
                data.mission.slot = currentSlot;
            }
            data.version++;
            data.updatedAt = DateTime.UtcNow.ToString("O");

            bool written = WriteLocalSave();
            if (written) PushCloud();
            return written;
        }

        bool WriteLocalSave()
        {
            // Radio/map events may arrive between the local commit and the cloud receipt.
            var snapshot = data;
            if (data.mission?.captureVersion == 2 && !SameList(data.flags, data.mission.flags))
            {
                snapshot = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
                snapshot.mission.flags = snapshot.flags;
            }
            // Keep the synchronous checkpoint small. Older indented saves use the same schema.
            string json = JsonUtility.ToJson(snapshot);
            string primaryPath = Path.Combine(Application.persistentDataPath, GetSlotFileName(currentSlot));
            string tmpPath = primaryPath + ".tmp";
            string bakPath = primaryPath + ".bak";
            string fallbackPath = Path.Combine(Application.persistentDataPath, Fallback(currentSlot));

            string emergencyTemp = fallbackPath + ".tmp";
            bool writeSuccess = false;
            try
            {
                using var write=DiskSample.Auto();
                File.WriteAllText(tmpPath, json);

                if (File.Exists(primaryPath))
                {
                    File.Replace(tmpPath, primaryPath, TryLoadFile(primaryPath, out _) ? bakPath : null);
                }
                else File.Move(tmpPath, primaryPath);
                writeSuccess = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed writing primary save file: {ex.Message}. Attempting emergency fallback write.");
                try
                {
                    File.WriteAllText(emergencyTemp, json);
                    if (File.Exists(fallbackPath)) File.Replace(emergencyTemp, fallbackPath, null);
                    else File.Move(emergencyTemp, fallbackPath);
                    writeSuccess = true;
                    Debug.LogWarning($"[SaveSystem] Emergency fallback save succeeded at: {fallbackPath}");
                }
                catch (Exception fallbackEx)
                {
                    Debug.LogError($"[SaveSystem] Emergency fallback save failed: {fallbackEx.Message}");
                }
            }
            finally
            {
                if (File.Exists(emergencyTemp))
                {
                    try { File.Delete(emergencyTemp); } catch {}
                }
                if (File.Exists(tmpPath))
                {
                    try { File.Delete(tmpPath); } catch {}
                }
            }

            return writeSuccess;
        }

        bool online;
        void CloudConnection(ServerConnectionChangedEvent connection)
        {
            if (!connection.Connected)
            {
                if (online && !string.IsNullOrEmpty(KeeperProfile.Account))
                    PersistenceReceipt?.Invoke("Connection lost. Your game is still saved on this computer");
                online = false;
                return;
            }
            online = true;
            foreach (var upload in uploads)
            {
                upload.attempts = 0;
                SendCloudSave(upload);
            }
        }

        CloudSavePayload SnapshotForCloud() => new()
        {
            act = data.act,
            checkpoint = data.checkpointId,
            slotIndex = currentSlot,
            localVersion = data.version,
            localData = data,
            itemsJson = JsonUtility.ToJson(new StringList { values = data.items }),
            pagesJson = JsonUtility.ToJson(new StringList { values = data.pages }),
            flagsJson = JsonUtility.ToJson(new StringList { values = data.flags, mission = data.mission }),
            optionsJson = JsonUtility.ToJson(data.options),
            version = cloud && data.cloudAccount == cloud.Username ? data.cloudRevision : 0
        };

        void PushCloud()
        {
            if (!cloud) cloud = FindAnyObjectByType<CloudSaveClient>();
            if (!cloud || string.IsNullOrEmpty(cloud.SessionToken) || cloud.Username != KeeperProfile.Account) return;
            var upload = uploads[currentSlot - 1];
            upload.pending = SnapshotForCloud();
            upload.attempts = 0;
            SendCloudSave(upload);
        }

        void SendCloudSave(SlotUpload upload)
        {
            if (upload.active || upload.pending == null || !cloud ||
                string.IsNullOrEmpty(cloud.SessionToken) || cloud.Username != KeeperProfile.Account) return;
            var payload = upload.pending;
            if (uploads[payload.slotIndex - 1] != upload) return;
            string token = cloud.SessionToken;
            int localVersion = payload.localVersion;
            upload.active = true;
            cloud.PutSave(payload, (remote, error) =>
            {
                upload.active = false;
                if (uploads[payload.slotIndex - 1] != upload) return;
                if (!cloud || cloud.SessionToken != token) { SendCloudSave(upload); return; }

                bool accepted = remote != null && remote.slotIndex == payload.slotIndex &&
                    remote.version > payload.version && SameCheckpoint(payload, remote) &&
                    (error == null || error == "conflict");
                if (accepted)
                {
                    if (currentSlot == payload.slotIndex && data.slotIndex == payload.slotIndex && ReferenceEquals(data, payload.localData))
                    {
                        SetCloudAnchor(remote.version, localVersion);
                        if (WriteLocalSave() && data.version == localVersion)
                            PersistenceReceipt?.Invoke("Cloud synchronized");
                    }
                    if (ReferenceEquals(upload.pending, payload)) upload.pending = null;
                    else if (upload.pending != null && upload.pending.version == payload.version && ReferenceEquals(upload.pending.localData, payload.localData))
                        upload.pending.version = remote.version;
                    NetworkRuntimeState.SetCloudStatus("Synced", remote.version);
                    SendCloudSave(upload);
                }
                else if (error == "conflict")
                {
                    upload.pending = null;
                    NetworkRuntimeState.SetCloudStatus("Conflict · choose from Continue", remote?.version ?? 0);
                }
                else if (error == "invalid" || error == null)
                {
                    NetworkRuntimeState.SetCloudStatus("Invalid reply · local checkpoint retained", payload.version);
                }
                else if (error == "unavailable" && ++upload.attempts <= 3)
                {
                    NetworkRuntimeState.SetCloudStatus("Offline · checkpoint saved locally", payload.version);
                    StartCoroutine(RetryCloud(upload, token, upload.attempts));
                }
            });
        }

        System.Collections.IEnumerator RetryCloud(SlotUpload upload, string token, int attempt)
        {
            yield return new WaitForSecondsRealtime(2f * attempt);
            if (cloud && cloud.SessionToken == token) SendCloudSave(upload);
        }

        void SetCloudAnchor(int revision, int localVersion)
        {
            data.cloudAccount = cloud.Username;
            data.cloudRevision = revision;
            data.cloudLocalVersion = localVersion;
        }

        internal static string CloudTask(CloudSavePayload payload)
        {
            if (string.IsNullOrWhiteSpace(payload?.flagsJson)) return null;
            try
            {
                var mission = JsonUtility.FromJson<StringList>(payload.flagsJson)?.mission;
                return mission != null && mission.act == payload.act && mission.id == payload.checkpoint
                    ? mission.task : null;
            }
            catch (ArgumentException) { return null; }
        }

        static bool SameCheckpoint(CloudSavePayload left, CloudSavePayload right) =>
            left.act == right.act && left.checkpoint == right.checkpoint && left.itemsJson == right.itemsJson &&
            left.pagesJson == right.pagesJson && left.flagsJson == right.flagsJson && left.optionsJson == right.optionsJson;

        public bool Load()
        {
            if (!TryPreviewSlot(currentSlot, out var parsed)) return false;
            ApplyParsedSave(parsed);
            return true;
        }

        static bool LocalFlagsMatch(GameSaveData saved)
        {
            var mission = saved.mission;
            if (SameList(mission.flags, saved.flags)) return true;
            if (mission.captureVersion != 2 || mission.flags == null || saved.flags == null) return false;
            static bool Required(string flag) => flag == null ||
                !(flag.StartsWith("watch/", StringComparison.Ordinal) || flag.StartsWith("chart/", StringComparison.Ordinal));
            if (!SameList(mission.flags.FindAll(Required), saved.flags.FindAll(Required))) return false;
            mission.flags = new List<string>(saved.flags);
            return true;
        }

        private bool TryLoadFile(string path, out GameSaveData result)
        {
            result = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;

            try
            {
                string text = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(text)) return false;
                result = JsonUtility.FromJson<GameSaveData>(text);
                if (result?.options != null)
                {
                    if (!text.Contains("\"radioVolume\"", StringComparison.Ordinal)) result.options.radioVolume = 1f;
                    if (!text.Contains("\"uiVolume\"", StringComparison.Ordinal)) result.options.uiVolume = 1f;
                }
                if (result?.options == null || !IsAct(result.act)) return false;
                var mission = result.mission;
                if (mission == null || mission.schema == 0) return true;
                return mission.IsValid(result.act) && Matches(mission, result.slotIndex, result.checkpointId) &&
                    (mission.captureVersion == 0 || SameList(mission.items, result.items) &&
                        SameList(mission.pages, result.pages) && LocalFlagsMatch(result));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Exception reading or deserializing {path}: {ex.Message}");
                return false;
            }
        }

        internal static void RetireAxe(GameSaveData value)
        {
            value.items?.RemoveAll(id=>id==CampaignAxeEquipment.ItemId);
            if(value.mission==null)return;
            value.mission.items?.RemoveAll(id=>id==CampaignAxeEquipment.ItemId);
            if(value.mission.heldTool==HeldTool.Axe)value.mission.heldTool=HeldTool.None;
        }

        private void ApplyParsedSave(GameSaveData parsed)
        {
            pendingActEntry = null;
            RetireAxe(parsed);
            data = parsed;
            playSeconds = data.mission?.playSeconds ?? 0;
            if (data.mission?.schema == 0) data.mission = null;
            items = new(data.items ?? new());
            pages = new(data.pages ?? new());
            flags = new(data.flags ?? new());
        }

        public bool LoadWithCloudSync(Action<bool> onComplete, Func<bool> isCancelled = null,
            Action<GameSaveData, CloudSavePayload, Action<bool>> chooseConflict = null)
        {
            bool localOk = Load();
            if (!cloud)
                cloud = FindAnyObjectByType<CloudSaveClient>();

            if (!cloud)
            {
                onComplete?.Invoke(localOk);
                return localOk;
            }

            bool callbackInvoked = false;
            string requestedProfile = prefix;
            string requestedSession = cloud.SessionToken;
            var requestedSave = data;
            int requestedVersion = data.version;
            bool Superseded() => !cloud || requestedSession != cloud.SessionToken ||
                requestedProfile != prefix || !ReferenceEquals(requestedSave, data) || data.version != requestedVersion;
            int slot = currentSlot;
            cloud.GetSave(slot, (remote, error) =>
            {
                if (callbackInvoked || isCancelled?.Invoke() == true) return;
                if (Superseded() || currentSlot != slot)
                {
                    callbackInvoked = true;
                    onComplete?.Invoke(false);
                    return;
                }
                callbackInvoked = true;
                if (remote == null)
                {
                    if (localOk && error == "not_found") PushCloud();
                    onComplete?.Invoke(localOk);
                    return;
                }

                bool tracked = localOk && data.cloudAccount == cloud.Username && data.cloudRevision > 0;
                if ((remote.slotIndex != slot && !(slot == 1 && remote.slotIndex == 0)) ||
                    (tracked && remote.version < data.cloudRevision))
                {
                    NetworkRuntimeState.SetCloudStatus("Stale reply · local checkpoint retained", data.cloudRevision);
                    onComplete?.Invoke(localOk);
                    return;
                }
                bool same = localOk && SameCheckpoint(SnapshotForCloud(), remote);
                if (same)
                {
                    SetCloudAnchor(remote.version, data.version);
                    WriteLocalSave();
                    onComplete?.Invoke(true);
                }
                else if (!localOk || tracked && data.cloudLocalVersion == data.version)
                    onComplete?.Invoke(RestoreCloud(remote) || localOk);
                else if (tracked && remote.version == data.cloudRevision)
                {
                    PushCloud();
                    onComplete?.Invoke(true);
                }
                else if (chooseConflict != null)
                {
                    bool resolved = false;
                    chooseConflict(data, remote, useCloud =>
                    {
                        if (resolved || isCancelled?.Invoke() == true) return;
                        resolved = true;
                        if (Superseded() || slot != currentSlot) { onComplete?.Invoke(false); return; }
                        if (useCloud)
                        {
                            bool restored = RestoreCloud(remote);
                            onComplete?.Invoke(restored);
                            return;
                        }
                        SetCloudAnchor(remote.version, -1);
                        WriteLocalSave();
                        PushCloud();
                        onComplete?.Invoke(true);
                    });
                }
                else
                {
                    NetworkRuntimeState.SetCloudStatus("Conflict · local checkpoint retained", remote.version);
                    onComplete?.Invoke(localOk);
                }
            });
            return localOk;
        }

        bool RestoreCloud(CloudSavePayload remote)
        {
            var previous = data;
            data = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(previous));
            if (!MergeCloud(remote))
            {
                data = previous;
                return false;
            }
            SetCloudAnchor(remote.version, data.version);
            if (!WriteLocalSave())
            {
                ApplyParsedSave(previous);
                return false;
            }
            NetworkRuntimeState.SetCloudStatus("Cloud checkpoint restored", remote.version);
            return true;
        }

        static bool HasValues(string json) => !string.IsNullOrWhiteSpace(json) &&
            System.Text.RegularExpressions.Regex.IsMatch(json, @"""values""\s*:\s*\[");

        static bool SameList(List<string> a, List<string> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i] == null || a[i] != b[i]) return false;
            return true;
        }

        bool MergeCloud(CloudSavePayload remote)
        {
            if (remote == null || remote.version < 1 || string.IsNullOrWhiteSpace(remote.checkpoint) ||
                string.IsNullOrWhiteSpace(remote.optionsJson) || !IsAct(remote.act) ||
                (remote.slotIndex != 0 && remote.slotIndex != currentSlot)) return false;
            StringList remoteFlags;
            List<string> remoteItems, remotePages;
            GameOptionsData remoteOptions;
            try
            {
                if (!HasValues(remote.flagsJson) || !HasValues(remote.itemsJson) || !HasValues(remote.pagesJson)) return false;
                remoteFlags = JsonUtility.FromJson<StringList>(remote.flagsJson);
                remoteItems = JsonUtility.FromJson<StringList>(remote.itemsJson)?.values;
                remotePages = JsonUtility.FromJson<StringList>(remote.pagesJson)?.values;
                remoteOptions = GameOptionsData.Parse(remote.optionsJson);
            }
            catch (ArgumentException ex)
            {
                Debug.LogWarning($"[SaveSystem] Could not deserialize cloud save: {ex.Message}");
                return false;
            }
            var remoteMission = remoteFlags?.mission;
            if (remoteMission?.schema == 0) remoteMission = null;
            if (remoteMission != null && (!remoteMission.IsValid(remote.act) || !Matches(remoteMission, currentSlot, remote.checkpoint))) return false;
            if (remoteItems == null || remotePages == null || remoteFlags?.values == null) return false;
            if (remoteMission?.captureVersion == 2 &&
                (!SameList(remoteMission.items, remoteItems) || !SameList(remoteMission.pages, remotePages) ||
                    !SameList(remoteMission.flags, remoteFlags.values)))
                return false;

            data.act = remote.act;
            data.mission = remoteMission;
            data.checkpoint = remoteMission?.position ?? Vector3.zero;
            data.checkpointUsesTallTower = remoteMission?.hasSpawn == true;
            playSeconds = remoteMission?.playSeconds ?? 0;
            data.rankedRunId = Guid.TryParse(remoteMission?.run, out _) ? remoteMission.run : null;
            data.checkpointId = remote.checkpoint;
            data.version = Math.Max(0, data.version + 1);
            data.slotIndex = currentSlot;
            data.updatedAt = remote.updatedAt;
            data.items = remoteMission?.items ?? remoteItems ?? new();
            RetireAxe(data);
            data.pages = remoteMission?.pages ?? remotePages ?? new();
            data.flags = remoteMission?.flags ?? remoteFlags?.values ?? new();
            data.options = remoteOptions;
            data.highestUnlockedAct = Math.Max(data.highestUnlockedAct, remote.act[3] - '0');
            items = new(data.items);
            pages = new(data.pages);
            flags = new(data.flags);
            return true;
        }

        public void DeleteSlotFiles(int slot)
        {
            string primaryPath = Path.Combine(Application.persistentDataPath, GetSlotFileName(slot));
            string tmpPath = primaryPath + ".tmp";
            string bakPath = primaryPath + ".bak";
            string fallbackPath = Path.Combine(Application.persistentDataPath, Fallback(slot));

            try { if (File.Exists(primaryPath)) File.Delete(primaryPath); } catch {}
            try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch {}
            try { if (File.Exists(bakPath)) File.Delete(bakPath); } catch {}
            try { if (File.Exists(fallbackPath)) File.Delete(fallbackPath); } catch {}
        }
        [Serializable] sealed class StringList { public List<string> values; public MissionCheckpoint mission; }
        public void NewGame(){playSeconds=0;
            // The player agreed to replace this slot. Keep its place on the server, so the
            // new watch follows the old one there. A save from another device still conflicts.
            var (owner,revision)=(data.cloudAccount,data.cloudRevision);
            var currentOptions=GameSettingsManager.Instance?GameSettingsManager.Instance.CurrentOptions:data.options;pendingActEntry=null;data=new GameSaveData{options=currentOptions??new GameOptionsData()};if(!string.IsNullOrEmpty(owner)&&owner==KeeperProfile.Account){data.cloudAccount=owner;data.cloudRevision=revision;}items.Clear();pages.Clear();flags.Clear();if(Application.isPlaying)data.mission=Snapshot("Act1","start", fresh:true);Save(captureDoors: false);}
        public void SetOptions(GameOptionsData value){data.options=value??new GameOptionsData();Save();}
        public void SetAudioOptions(GameOptionsData source)
        {
            data.options ??= new GameOptionsData();
            data.options.CopyAudioFrom(source);
            if (HasSlotSave(currentSlot)) Save();
        }

        private static string DoorPrefix(string act) => $"door-state/{act}/";

        private void CaptureDoors()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (pendingActEntry == null && Application.isPlaying && IsAct(scene.name) && data.act != scene.name)
            {
                data.act = scene.name;
                data.checkpointId = "start";
                data.checkpoint = Vector3.zero;
            }
            string prefix = DoorPrefix(scene.name);
            flags.RemoveWhere(flag => flag != null && flag.StartsWith(prefix, StringComparison.Ordinal));
            foreach (var door in FindObjectsByType<Door>())
            {
                if (door.gameObject.scene != scene || !door.CanUseCheckpoint) continue;
                string angle = door.CheckpointAngle.ToString("R", CultureInfo.InvariantCulture);
                flags.Add($"{prefix}{door.DoorId}/{(door.ExplicitlyLocked ? 1 : 0)}/{(door.IsOpen ? 1 : 0)}/{angle}");
            }
            foreach (var shelf in FindObjectsByType<HiddenCellarRoom>())
                if (shelf.gameObject.scene == scene && shelf.IsRevealed)
                    flags.Add(prefix + "hidden-shelf");

        }

        private void RestoreDoors()
        {
            Scene scene = SceneManager.GetActiveScene();
            string prefix = DoorPrefix(scene.name);
            var states = new Dictionary<string, (bool locked, bool open, float angle)>();
            foreach (string flag in flags)
            {
                if (flag == null || !flag.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string[] parts = flag.Substring(prefix.Length).Split('/');
                if (parts.Length == 4 && float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float angle) &&
                    float.IsFinite(angle))
                    states[parts[0]] = (parts[1] == "1", parts[2] == "1", Mathf.Clamp(angle, -120f, 120f));
            }
            foreach (var door in FindObjectsByType<Door>())
            {
                if (door.gameObject.scene != scene || !door.CanUseCheckpoint) continue;
                bool storyUnlocked = (!string.IsNullOrEmpty(door.UnlockBeat) && flags.Contains(door.UnlockBeat)) ||
                    (door.DoorId == "cellar-door" && scene.name == "Act4" && flags.Contains("A4-B02"));
                if (states.TryGetValue(door.DoorId, out var state)) door.Restore(state.locked && !storyUnlocked, state.open, state.angle);
                else door.Restore(storyUnlocked ? false : null, false, 0f);
            }
            if (scene.name == "Act3") FindAnyObjectByType<StormSiege>()?.Reseat();
            foreach (var shelf in FindObjectsByType<HiddenCellarRoom>())
                if (shelf.gameObject.scene == scene)
                    shelf.Restore(flags.Contains(prefix + "hidden-shelf") || (scene.name == "Act4" && flags.Contains("A4-B03")));
        }

        bool HasPhysicalFuelPickup(string act)
        {
            string prefix = $"physical/{act}/fuel-pickup-";
            foreach (string flag in flags)
                if (flag?.StartsWith(prefix, StringComparison.Ordinal) == true) return true;
            return false;
        }

        void RestoreMission(string act)
        {
            var previousPlayer=scenePlayer;
            scenePlayer = FindAnyObjectByType<FirstPersonController>()?.transform;
            if (scenePlayer && scenePlayer!=previousPlayer)
            {
                entryPosition = scenePlayer.position;
                entryRotation = scenePlayer.rotation;
            }

            if (data.mission?.act != act)
            {
                bool completed = data.mission == null && data.act == act && act == "Act5" && flags.Contains("A5-B06");
                if (!completed) ClearActFlags(act);
                data.act = act;
                data.checkpointId = completed ? "A5-B06" : "start";
                data.mission = Snapshot(act, data.checkpointId);
            }

            var mission = data.mission;
            items = new(mission.items);

            pages = new(mission.pages);
            flags = new(mission.flags);
            objective = mission.objective;
            if (mission.hasLamp)
                FindAnyObjectByType<LampController>()?.Restore(mission.fuel, mission.charge, mission.ignited,
                    mission.chargeMode, flags.Contains("A2-B01"));
            if (act is "Act1" or "Act2")
                foreach (var pickup in FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                {
                    if (pickup is FuelCan can)
                    {
                        bool taken = ReadPhysicalState(can.SaveKey) == "1";
                        bool legacy = !HasPhysicalFuelPickup(act) && can.name != "Reserve Fuel Can" &&
                            (items.Contains(can.ItemId) || flags.Contains(PickupFlag(act, can.ItemId)));
                        if (taken || legacy) pickup.RestoreTaken();
                    }
                    else if (items.Contains(pickup.ItemId) || flags.Contains(PickupFlag(act, pickup.ItemId)))
                        pickup.RestoreTaken();
                }
            FindAnyObjectByType<AtmosphereController>()?.RestoreCommitted(flags, mission.generatorDead);
            // The finale reuses the investigation props, including on its entry snapshot.
            if (act == "Act5")
            {
                if (flags.Contains("A4-B03")) FindAnyObjectByType<RecordedTransmitter>()?.RestoreStopped();
                if (flags.Contains("A4-B04")) FindAnyObjectByType<Ledger>()?.RestoreRead();
                FindAnyObjectByType<KeyItem>()?.Restore(false, items);
                if (flags.Contains("A4-B05"))
                {
                    FindAnyObjectByType<FamilyPhoto>()?.Restore(false, true);
                    FindAnyObjectByType<LogbookJournal>()?.UnlockFinalEntry();
                }
            }
            if (mission.id == "start") return;
            FindAnyObjectByType<StoryDirector>()?.RestoreCommitted(flags);
            if (mission.generatorDead) FindAnyObjectByType<Generator>()?.RestoreDead();
            if (!string.IsNullOrEmpty(objective)) GameEvents.RaiseObjectiveChanged(objective);

            if (act == "Act1")
            {
                var boatman = FindAnyObjectByType<Boatman>();
                if (boatman) boatman.ArrivalRestored = true;
                if (flags.Contains("A1-B04")) FindAnyObjectByType<Radio>()?.RestoreGreeting();
                FindAnyObjectByType<GameStateMachine>()?.RestoreOnStart(GameState.Dusk);
            }
            if (act == "Act2")
            {
                FindAnyObjectByType<ReserveFuel>()?.Restore();
                bool heardShanty = flags.Contains("A2-B02");
                FindAnyObjectByType<CellarHum>()?.Restore(heardShanty);
                if (flags.Contains("A2-B03"))
                {
                    FindAnyObjectByType<WetFootprints>()?.RestoreInspected();
                    FindAnyObjectByType<StalkerSpawner>()?.Spawn();
                }
                else if (heardShanty) FindAnyObjectByType<WetFootprints>()?.RestoreFocus();
                FindAnyObjectByType<GameStateMachine>()?.RestoreOnStart(GameState.Night);
            }
            if (act == "Act3" || act == "Act4")
                FindAnyObjectByType<GameStateMachine>()?.RestoreOnStart(GameState.Storm);
            if (act == "Act3" && flags.Contains("A3-B02"))
                FindAnyObjectByType<StormEndCondition>()?.Restore(flags.Contains("A3-B04"), mission);
            if (act == "Act4") RestoreInvestigation();
            if (act == "Act5") RestoreFinale();
        }

        void RestorePlayer(MissionCheckpoint mission)
        {
            if (scenePlayer)
            {
                if(scenePlayer.TryGetComponent<GalleryEscape>(out var ladder) && ladder.Active)ladder.Release(false);
                if(scenePlayer.TryGetComponent<PlayerHealthState>(out var previous) && previous.IsHidden)
                    GameEvents.RaiseHidingExited();
                FindAnyObjectByType<StalkerAI>()?.ResetContactOnLoad();
                Vector3 position = mission.hasSpawn ? mission.position : entryPosition;
                Quaternion rotation = mission.hasSpawn ? mission.rotation : entryRotation;
                // Act III opens where the last one left him, at the foot of the tower. The power dies while he climbs.
                if (!mission.hasSpawn && data.act == "Act3" && !flags.Contains("A3-B02"))
                    (position, rotation) = (TowerFoot, Quaternion.Euler(0, TowerFootYaw, 0));
                if (!mission.hasSpawn && data.act == "Act5" && !flags.Contains("A5-B01"))
                    (position, rotation) = (PierHead, Quaternion.Euler(0, PierHeadYaw, 0));
                if ((mission.id is "A4-B03" or "A4-B05" or "A5-B05") && position == entryPosition)
                    (position, rotation) = CheckpointPose(mission.id);
                var capsule = scenePlayer.GetComponent<CharacterController>();
                bool wasEnabled = capsule && capsule.enabled;
                if (wasEnabled) capsule.enabled = false;
                scenePlayer.SetPositionAndRotation(position, rotation);
                if (wasEnabled) capsule.enabled = true;
                if (mission.hasMovement)
                {
                    var controller = scenePlayer.GetComponent<FirstPersonController>();
                    controller.RestorePitch(mission.pitch);
                    if (mission.heldTool is HeldTool.TorchOff or HeldTool.TorchOn && items.Contains("torch"))
                        controller.FpvHands?.RestoreCheckpoint(mission.heldTool == HeldTool.TorchOn);
                    controller.Stamina?.Restore(mission.stamina, mission.exhaustion);
                }
                var health = scenePlayer.GetComponent<PlayerHealthState>();
                if (health)
                {
                    health.SetCheckpoint(position);
                    health.RestoreVitals(mission);
                    if (mission.id != "start") health.BeginCheckpointRecovery();
                }
            }

        }

        void RestoreInvestigation()
        {
            var crane = FindAnyObjectByType<StalkerAI>();
            if (flags.Contains("A4-B01")) crane?.ResumeInvestigation();
            if (flags.Contains("A4-B03")) FindAnyObjectByType<RecordedTransmitter>()?.RestoreStopped();
            else if (flags.Contains("A4-B02")) FindAnyObjectByType<CellarHum>()?.Restore(false);
            bool readLedger = flags.Contains("A4-B04");
            bool revealed = flags.Contains("A4-B05");
            if (readLedger) FindAnyObjectByType<Ledger>()?.RestoreRead();
            FindAnyObjectByType<KeyItem>()?.Restore(readLedger, items);
            FindAnyObjectByType<FamilyPhoto>()?.Restore(readLedger, revealed);
            if (!revealed) return;
            FindAnyObjectByType<LogbookJournal>()?.UnlockFinalEntry();
            crane?.RestoreReveal();
            FindAnyObjectByType<CraneHerding>()?.RestoreReveal();
        }

        void RestoreFinale()
        {
            bool escaped = flags.Contains("A5-B06");
            bool departed = escaped || flags.Contains("A5-B05");
            bool dawn = departed || flags.Contains("A5-B04");
            bool helped = dawn || flags.Contains("A5-B03");
            bool intervening = !helped && flags.Contains("A5-B02");
            var phase = dawn ? FinalePhase.Escape : helped ? FinalePhase.DawnCountdown :
                intervening ? FinalePhase.CraneIntervenes : flags.Contains("A5-B01") ? FinalePhase.Hold : FinalePhase.Flood;
            if (intervening) FindAnyObjectByType<CraneFinale>()?.RestoreIntervention(false);
            var snapshot = data.mission;
            FindAnyObjectByType<FinaleDirector>()?.Restore(phase, snapshot.holdSeconds,
                snapshot.hasFinaleClock ? snapshot.approachSeconds : -1);
            if (helped)
            {
                FindAnyObjectByType<DawnController>()?.Restore(dawn, snapshot.dawnSeconds);
                if (!dawn) FindAnyObjectByType<CraneFinale>()?.RestoreIntervention();
            }
            if (dawn)
            {
                FindAnyObjectByType<DrownedManager>()?.RestoreDawn(departed);
                var crane = FindAnyObjectByType<CraneFinale>();
                if (crane)
                {
                    crane.EndIntervention();
                    if (departed) crane.gameObject.SetActive(false);
                }
                FindAnyObjectByType<DoorwayBlock>()?.RestoreClearance();
                FindAnyObjectByType<ShorelineEnding>()?.RestoreAvailability(departed);
                if (departed && !escaped) FindAnyObjectByType<BoatEnding>()?.RestoreBoarding();
            }
            FindAnyObjectByType<GameStateMachine>()?.RestoreOnStart(
                escaped ? GameState.Ending : dawn ? GameState.Dawn : GameState.Finale);
        }

        public void RestoreSceneState()
        {
            string act = SceneManager.GetActiveScene().name;
            if (pendingActEntry == act) pendingActEntry = null;
            if (Application.isPlaying && IsAct(act)) RestoreMission(act);
            RestoreDoors();
            var inventory=FindAnyObjectByType<Inventory>();inventory?.Restore(items);
            FindAnyObjectByType<FusePanel>()?.Restore();
            FindAnyObjectByType<FuelStorageLock>()?.Restore();
            FindAnyObjectByType<LanternInteract>()?.RestorePour();
            var journal=FindAnyObjectByType<LogbookJournal>();journal?.Restore(pages);
            if (Application.isPlaying && IsAct(act)) RestorePlayer(data.mission);
            if (act == "Act4") FindAnyObjectByType<ReadingGrace>()?.Restore(pages);
            var health = FindAnyObjectByType<PlayerHealthState>();
            if (data.mission == null && health && data.act == SceneManager.GetActiveScene().name && data.checkpoint != Vector3.zero)
            {
                if (!data.checkpointUsesTallTower)
                {
                    Vector3 position = data.checkpoint;
                    const float oldDeck = LighthouseLayoutSettings.PreviousLanternDeckHeight;
                    if (position.y >= oldDeck - .08f && position.y < oldDeck + 3f &&
                        new Vector2(position.x, position.z).sqrMagnitude < 4.9f * 4.9f)
                        data.checkpoint += Vector3.up * (LighthouseLayoutSettings.LanternDeckHeight - oldDeck);
                    data.checkpointUsesTallTower = true;
                }
                health.SetCheckpoint(data.checkpoint);
            }
            var controller=FindAnyObjectByType<FirstPersonController>();controller?.ApplyOptions(data.options.sensitivity,data.options.disableBobAndFov);
            var accessibility=FindAnyObjectByType<AccessibilityOptions>();accessibility?.SetReduced(data.options.reducedStorm);
            var audioSettings = GameSettingsManager.Instance;
            if (audioSettings) audioSettings.CurrentOptions.difficulty = Mathf.Clamp(data.options.difficulty,0,2);
            if (audioSettings) audioSettings.RestoreAudioOptions(data.options);
            else GameSettingsManager.ApplyAudio(data.options);
            GameSettingsManager.ApplyRenderScale(audioSettings ? audioSettings.CurrentOptions.renderScale : data.options.renderScale);
        }
    }
}
