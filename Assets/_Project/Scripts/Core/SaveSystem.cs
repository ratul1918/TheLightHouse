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

    [Serializable] internal sealed class MissionCheckpoint
    {
        public int schema;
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
        CloudSavePayload pendingCloud;
        string pendingAccount;
        bool cloudUploadActive;
        int cloudUploadAttempts;
        string pendingActEntry;
        string objective;
        Transform scenePlayer;
        Vector3 entryPosition;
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
        public bool HasSave => HasSlotSave(currentSlot) || HasSlotSave(1);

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
            pendingCloud = null;
            pendingAccount = objective = null;
            ApplyParsedSave(new GameSaveData());
            ImportLegacySlots(name);
            if (HasSlotSave(currentSlot)) Load();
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
            return TryLoadFile(primary, out preview) || TryLoadFile(primary + ".bak", out preview) ||
                TryLoadFile(Path.Combine(Application.persistentDataPath, Fallback(slot)), out preview);
        }

        void Awake()
        {
            var existing = FindObjectsByType<SaveSystem>();
            if (existing.Length > 1) { Destroy(gameObject); return; }
            DontDestroyOnLoad(gameObject);
            log=gameObject.AddComponent<WatchLog>();
            cloud = FindAnyObjectByType<CloudSaveClient>();
        }

        void OnEnable()
        {
            GameEvents.KeeperProfileSelected += SelectProfile;
            if (KeeperProfile.Ready) SelectProfile();
            GameEvents.ServerConnectionChanged += CloudConnection;
            GameEvents.ItemCollected += Item;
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
            GameEvents.ItemConsumed -= ConsumeItem;
            GameEvents.PageRead -= Page;
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.CheckpointReached -= Checkpoint;
            GameEvents.ObjectiveChanged -= TrackObjective;
            GameEvents.PlayerRespawned -= RestoreDoors;
        }

        void TrackObjective(string text) => objective = text;

        void Item(ItemCollectedEvent e) => items.Add(e.Id);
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

        internal string ManualSaveBlockReason()
        {
            if (!Application.isPlaying || !IsAct(SceneManager.GetActiveScene().name)) return null;
            if (pendingActEntry != null) return "Wait for the scene to finish loading.";
            var health = scenePlayer ? scenePlayer.GetComponent<PlayerHealthState>() : FindAnyObjectByType<PlayerHealthState>();
            if (!health || health.IsCaught) return "Continue from a checkpoint before saving.";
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
            if (destination != currentSlot)
            {
                data = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
                data.cloudAccount = null;
                data.cloudRevision = 0;
                data.cloudLocalVersion = -1;
            }
            currentSlot = destination;
            if (scenePlayer && data.mission?.act == scenePlayer.gameObject.scene.name &&
                scenePlayer.TryGetComponent<PlayerHealthState>(out var health))
                health.CaptureVitals(data.mission);
            if (Save()) return true;
            data = previousData;
            currentSlot = previousSlot;
            return false;
        }

        public void SetCurrentSlot(int slot)
        {
            currentSlot = Mathf.Clamp(slot, 1, 3);
            Load();
        }

        public bool Save() => Save(captureDoors: true);

        internal static bool IsAct(string name) =>
            name != null && name.Length == 4 && name.StartsWith("Act", StringComparison.Ordinal) &&
            name[3] >= '1' && name[3] <= '5';

        internal static bool IsStableBeat(string act, string id) => act switch
        {
            "Act1" => id is "A1-B02" or "A1-B03" or "A1-B05",
            "Act2" => id is "A2-B01" or "A2-B02",
            "Act3" => id is "A3-B02" or "A3-B04",
            "Act4" => id is "A4-B03" or "A4-B05",
            "Act5" => id is "A5-B01" or "A5-B03" or "A5-B04" or "A5-B06",
            _ => false
        };

        MissionCheckpoint Snapshot(string act, string id, bool fresh = false)
        {
            var snapshot = new MissionCheckpoint
            {
                schema = GameSaveData.MissionVersion,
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
            Save(captureDoors: false);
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
            // The beat publishes its objective after subscribers run.
            yield return null;
            if (!scenePlayer || SceneManager.GetActiveScene().name != act || pendingActEntry != null) yield break;
            CaptureDoors();
            var mission = Snapshot(act, id);
            mission.objective = objective;
            mission.hasSpawn = true;
            (mission.position, mission.rotation) = CheckpointPose(id);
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
            Save(captureDoors: false);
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

        private bool Save(bool captureDoors)
        {
            log?.Snapshot();
            if (captureDoors && data.mission == null) CaptureDoors();
            data.items = new(data.mission?.items ?? (IEnumerable<string>)items);
            data.pages = new(data.mission?.pages ?? (IEnumerable<string>)pages);
            data.flags = new(data.mission?.flags ?? (IEnumerable<string>)flags);
            data.slotIndex = currentSlot;
            data.version++;
            data.updatedAt = DateTime.UtcNow.ToString("O");

            bool written = WriteLocalSave();
            if (written) PushCloud();
            return written;
        }

        bool WriteLocalSave()
        {
            string json = JsonUtility.ToJson(data, true);
            string primaryPath = Path.Combine(Application.persistentDataPath, GetSlotFileName(currentSlot));
            string tmpPath = primaryPath + ".tmp";
            string bakPath = primaryPath + ".bak";
            string fallbackPath = Path.Combine(Application.persistentDataPath, Fallback(currentSlot));

            bool writeSuccess = false;
            try
            {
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
                    File.WriteAllText(fallbackPath, json);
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
                if (File.Exists(tmpPath))
                {
                    try { File.Delete(tmpPath); } catch {}
                }
            }

            return writeSuccess;
        }

        void CloudConnection(ServerConnectionChangedEvent connection)
        {
            if (!connection.Connected) return;
            cloudUploadAttempts = 0;
            SendCloudSave();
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
            pendingCloud = SnapshotForCloud();
            pendingAccount = cloud.Username;
            cloudUploadAttempts = 0;
            SendCloudSave();
        }

        void SendCloudSave()
        {
            if (cloudUploadActive || pendingCloud == null || !cloud ||
                string.IsNullOrEmpty(cloud.SessionToken) || pendingAccount != cloud.Username) return;
            var payload = pendingCloud;
            string token = cloud.SessionToken;
            int localVersion = payload.localVersion;
            cloudUploadActive = true;
            cloud.PutSave(payload, (remote, error) =>
            {
                cloudUploadActive = false;
                if (!cloud || cloud.SessionToken != token) { SendCloudSave(); return; }

                bool accepted = remote != null && remote.slotIndex == payload.slotIndex &&
                    remote.version > payload.version && SameCheckpoint(payload, remote) &&
                    (error == null || error == "conflict");
                if (accepted)
                {
                    if (currentSlot == payload.slotIndex && data.slotIndex == payload.slotIndex && ReferenceEquals(data, payload.localData))
                    {
                        SetCloudAnchor(remote.version, localVersion);
                        WriteLocalSave();
                    }
                    if (ReferenceEquals(pendingCloud, payload)) pendingCloud = null;
                    else if (pendingCloud?.slotIndex == payload.slotIndex && ReferenceEquals(pendingCloud.localData, payload.localData))
                        pendingCloud.version = remote.version;
                    NetworkRuntimeState.SetCloudStatus("Synced", remote.version);
                    SendCloudSave();
                }
                else if (error == "conflict")
                {
                    pendingCloud = null;
                    NetworkRuntimeState.SetCloudStatus("Conflict · choose from Continue", remote?.version ?? 0);
                }
                else if (error == "invalid" || error == null)
                {
                    NetworkRuntimeState.SetCloudStatus("Invalid reply · local checkpoint retained", payload.version);
                }
                else if (error == "unavailable" && ++cloudUploadAttempts <= 3)
                {
                    NetworkRuntimeState.SetCloudStatus("Offline · checkpoint saved locally", payload.version);
                    StartCoroutine(RetryCloud(token, cloudUploadAttempts));
                }
            });
        }

        System.Collections.IEnumerator RetryCloud(string token, int attempt)
        {
            yield return new WaitForSecondsRealtime(2f * attempt);
            if (cloud && cloud.SessionToken == token) SendCloudSave();
        }

        void SetCloudAnchor(int revision, int localVersion)
        {
            data.cloudAccount = cloud.Username;
            data.cloudRevision = revision;
            data.cloudLocalVersion = localVersion;
        }

        static bool SameCheckpoint(CloudSavePayload left, CloudSavePayload right) =>
            left.act == right.act && left.checkpoint == right.checkpoint && left.itemsJson == right.itemsJson &&
            left.pagesJson == right.pagesJson && left.flagsJson == right.flagsJson && left.optionsJson == right.optionsJson;

        public bool Load()
        {
            string primaryPath = Path.Combine(Application.persistentDataPath, GetSlotFileName(currentSlot));
            string bakPath = primaryPath + ".bak";
            string fallbackPath = Path.Combine(Application.persistentDataPath, Fallback(currentSlot));


            bool loaded = TryLoadFile(primaryPath, out var parsed);

            // Corrupted save recovery from backup
            if (!loaded)
            {
                Debug.LogWarning($"[SaveSystem] Primary save unavailable or corrupted at {primaryPath}. Attempting backup recovery.");
                loaded = TryLoadFile(bakPath, out parsed);
                if (loaded)
                {
                    Debug.LogWarning($"[SaveSystem] Successfully recovered corrupted save from backup: {bakPath}");
                    try { File.Copy(bakPath, primaryPath, true); } catch {}
                }
            }

            // Fallback save recovery
            if (!loaded)
            {
                loaded = TryLoadFile(fallbackPath, out parsed);
                if (loaded)
                {
                    Debug.LogWarning($"[SaveSystem] Successfully recovered save from emergency fallback: {fallbackPath}");
                }
            }

            if (!loaded || parsed == null)
            {
                return false;
            }

            ApplyParsedSave(parsed);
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
                return result.mission == null || result.mission.schema == 0 || result.mission.IsValid(result.act);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Exception reading or deserializing {path}: {ex.Message}");
                return false;
            }
        }

        private void ApplyParsedSave(GameSaveData parsed)
        {
            pendingActEntry = null;
            data = parsed;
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
            int slot = currentSlot;
            cloud.GetSave(slot, (remote, error) =>
            {
                if (callbackInvoked || isCancelled?.Invoke() == true || currentSlot != slot) return;
                callbackInvoked = true;
                if (remote == null)
                {
                    if (localOk && error == "not_found") PushCloud();
                    onComplete?.Invoke(localOk);
                    return;
                }

                bool tracked = data.cloudAccount == cloud.Username && data.cloudRevision > 0;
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
                    string token = cloud.SessionToken;
                    chooseConflict(data, remote, useCloud =>
                    {
                        if (token != cloud.SessionToken) { onComplete?.Invoke(localOk); return; }
                        if (useCloud) { onComplete?.Invoke(RestoreCloud(remote) || localOk); return; }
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
            if (!MergeCloud(remote)) return false;
            SetCloudAnchor(remote.version, data.version);
            WriteLocalSave();
            NetworkRuntimeState.SetCloudStatus("Cloud checkpoint restored", remote.version);
            return true;
        }

        static bool HasValues(string json) => !string.IsNullOrWhiteSpace(json) &&
            System.Text.RegularExpressions.Regex.IsMatch(json, @"""values""\s*:\s*\[");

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
            if (remoteMission != null && !remoteMission.IsValid(remote.act)) return false;
            if (remoteItems == null || remotePages == null || remoteFlags?.values == null) return false;

            data.act = remote.act;
            data.mission = remoteMission;
            data.rankedRunId=null;
            data.checkpointId = remote.checkpoint;
            data.version = Math.Max(0, data.version + 1);
            data.slotIndex = currentSlot;
            data.updatedAt = remote.updatedAt;
            data.items = remoteMission?.items ?? remoteItems ?? new();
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
        public void NewGame(){var currentOptions=GameSettingsManager.Instance?GameSettingsManager.Instance.CurrentOptions:data.options;pendingActEntry=null;data=new GameSaveData{options=currentOptions??new GameOptionsData()};items.Clear();pages.Clear();flags.Clear();if(Application.isPlaying)data.mission=Snapshot("Act1","start", fresh:true);Save(captureDoors: false);}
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
            scenePlayer = FindAnyObjectByType<FirstPersonController>()?.transform;
            if (scenePlayer)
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
            if (scenePlayer)
            {
                Vector3 position = mission.hasSpawn ? mission.position : entryPosition;
                Quaternion rotation = mission.hasSpawn ? mission.rotation : entryRotation;
                if ((mission.id is "A4-B03" or "A4-B05") && position == entryPosition)
                    (position, rotation) = CheckpointPose(mission.id);
                var capsule = scenePlayer.GetComponent<CharacterController>();
                bool wasEnabled = capsule && capsule.enabled;
                if (wasEnabled) capsule.enabled = false;
                scenePlayer.SetPositionAndRotation(position, rotation);
                if (wasEnabled) capsule.enabled = true;
                var health = scenePlayer.GetComponent<PlayerHealthState>();
                if (health)
                {
                    health.SetCheckpoint(position);
                    health.RestoreVitals(mission);
                    if (mission.id != "start") health.BeginCheckpointRecovery();
                }
            }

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
                if (heardShanty) FindAnyObjectByType<WetFootprints>()?.RestoreFocus();
                FindAnyObjectByType<GameStateMachine>()?.RestoreOnStart(GameState.Night);
            }
            if (act == "Act3" || act == "Act4")
                FindAnyObjectByType<GameStateMachine>()?.RestoreOnStart(GameState.Storm);
            if (act == "Act3" && flags.Contains("A3-B02"))
                FindAnyObjectByType<StormEndCondition>()?.Restore(flags.Contains("A3-B04"));
            if (act == "Act4") RestoreInvestigation();
            if (act == "Act5") RestoreFinale();
        }

        void RestoreInvestigation()
        {
            var crane = FindAnyObjectByType<StalkerAI>();
            if (flags.Contains("A4-B01")) crane?.ResumeInvestigation();
            FindAnyObjectByType<RecordedTransmitter>()?.RestoreStopped();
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
            bool dawn = escaped || flags.Contains("A5-B04");
            bool helped = dawn || flags.Contains("A5-B03");
            var phase = dawn ? FinalePhase.Escape : helped ? FinalePhase.DawnCountdown : FinalePhase.Hold;
            FindAnyObjectByType<FinaleDirector>()?.Restore(phase);
            if (helped)
            {
                FindAnyObjectByType<DawnController>()?.Restore(dawn);
                if (!dawn) FindAnyObjectByType<CraneFinale>()?.RestoreIntervention();
            }
            if (dawn)
            {
                FindAnyObjectByType<DrownedManager>()?.RestoreDawn();
                var crane = FindAnyObjectByType<CraneFinale>();
                if (crane)
                {
                    crane.EndIntervention();
                    if (escaped) crane.gameObject.SetActive(false);
                }
                FindAnyObjectByType<DoorwayBlock>()?.RestoreClearance();
                if (!escaped) FindAnyObjectByType<ShorelineEnding>()?.RestoreAvailability();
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
