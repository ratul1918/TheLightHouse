using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class TelemetryReporter : MonoBehaviour
    {
        [Serializable] sealed class PendingEvent
        {
            public string type;
            public string payload;
            public int bytes;
        }

        [Serializable] sealed class HiddenPayload
        {
            public bool hiding;
            public float durationSeconds;
        }

        [Serializable] sealed class NoisePayload
        {
            public float loudness;
            public float durationSeconds;
        }

        [Serializable] sealed class MiniGameReceipt { public string status; }

        [Serializable] sealed class BeatPayload { public string id; }
        [Serializable] sealed class CheckpointPayload { public string act; public string checkpoint; }

        [SerializeField, Min(1024)] int maxQueueSerializedBytes = 262144;
        [SerializeField] bool enabledByDefault = true;
        readonly Queue<PendingEvent> pending = new();
        NetworkClient client;
        ServerEventBridge eventBridge;
        SaveSystem saveSystem;
        int pendingBytes;
        float hiddenStartedAt = -1f;
        string act = "Act1";
        AuthClient auth;
        string owner;

        internal int MiniGameAcknowledged { get; private set; }
        internal int MiniGameRejected { get; private set; }
        public int EventsSent { get; private set; }
        public int QueuedEvents => pending.Count;
        public int DroppedEvents { get; private set; }
        public bool Enabled => (GameSettingsManager.Instance ? GameSettingsManager.Instance.CurrentOptions : saveSystem?.Data?.options)?.telemetryEnabled ?? enabledByDefault;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            client = FindAnyObjectByType<NetworkClient>();
            saveSystem = FindAnyObjectByType<SaveSystem>();
            auth = GetComponent<AuthClient>();
            AttachNoiseBridge();
        }

        void OnEnable()
        {
            GameEvents.PlayerDeath += Death;
            GameEvents.MiniGameLifecycle += MiniGame;
            NetworkRuntimeState.DirectorMessage += Receipt;
            GameEvents.PlayerHidden += Hidden;
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.CheckpointReached += Checkpoint;
            GameEvents.ServerConnectionChanged += ConnectionChanged;
            if (auth) auth.TokenAccepted += AccountChanged;
            AttachNoiseBridge();
        }

        void OnDisable()
        {
            GameEvents.PlayerDeath -= Death;
            GameEvents.MiniGameLifecycle -= MiniGame;
            NetworkRuntimeState.DirectorMessage -= Receipt;
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.CheckpointReached -= Checkpoint;
            GameEvents.ServerConnectionChanged -= ConnectionChanged;
            if (eventBridge) eventBridge.NoiseBatchReady -= NoiseBatch;
            if (auth) auth.TokenAccepted -= AccountChanged;
        }

        void AttachNoiseBridge()
        {
            eventBridge ??= FindAnyObjectByType<ServerEventBridge>();
            if (eventBridge) eventBridge.NoiseBatchReady -= NoiseBatch;
            if (eventBridge) eventBridge.NoiseBatchReady += NoiseBatch;
        }

        void AccountChanged(string token)
        {
            string account = string.IsNullOrEmpty(token) || !auth ? null : auth.Username;
            if (account == owner) return;
            owner = account;
            pending.Clear();
            MiniGameAcknowledged = MiniGameRejected = 0;
            pendingBytes = 0;
        }

        void Receipt(string type, string payload, long sequence)
        {
            if (type != "MINI_GAME_RECEIPT") return;
            var receipt = JsonUtility.FromJson<MiniGameReceipt>(payload);
            if (receipt?.status == "queued") MiniGameAcknowledged++;
            else if (receipt?.status == "queue_full") MiniGameRejected++;
        }

        void MiniGame(MiniGameResult result) => Report("MINI_GAME", JsonUtility.ToJson(result));

        /// <summary>One fixed phrase. Free text never leaves the machine.</summary>
        internal bool CanLeaveWords => Enabled && !string.IsNullOrEmpty(owner) && client && client.IsConnected;
        internal bool LeaveWords(int phrase) => CanLeaveWords && client.Send("LAST_WORDS", "{\"phrase\":" + phrase + "}");

        void Death() => Report("DEATH", "{}");

        void Hidden(PlayerHiddenEvent value)
        {
            if (value.IsHidden)
            {
                hiddenStartedAt = Time.unscaledTime;
                Report("PLAYER_HID", JsonUtility.ToJson(new HiddenPayload { hiding = true, durationSeconds = 0f }));
                return;
            }

            float duration = hiddenStartedAt < 0f ? 0f : Mathf.Max(0f, Time.unscaledTime - hiddenStartedAt);
            hiddenStartedAt = -1f;
            Report("PLAYER_HID", JsonUtility.ToJson(new HiddenPayload { hiding = false, durationSeconds = duration }));
        }

        void NoiseBatch(float loudness, float durationSeconds) =>
            Report("NOISE_BATCH", JsonUtility.ToJson(new NoisePayload { loudness = loudness, durationSeconds = durationSeconds }));

        void Beat(StoryBeatTriggeredEvent value)
        {
            if (value.Id.Length > 1 && value.Id[0] == 'A') act = "Act" + value.Id[1];
            Report("BEAT_REACHED", JsonUtility.ToJson(new BeatPayload { id = value.Id }));
        }

        void Checkpoint(CheckpointReachedEvent value)
        {
            Report("CHECKPOINT", JsonUtility.ToJson(new CheckpointPayload { act = act, checkpoint = value.Id }));
        }

        void ConnectionChanged(ServerConnectionChangedEvent value)
        {
            if (value.Connected) Flush();
        }

        public void SendTestTelemetry()
        {
            Report("DEATH", "{}", true);
            Report("PLAYER_HID", JsonUtility.ToJson(new HiddenPayload { hiding = false, durationSeconds = 1f }), true);
            Report("NOISE_BATCH", JsonUtility.ToJson(new NoisePayload { loudness = 4.5f, durationSeconds = .5f }), true);
            Report("BEAT_REACHED", JsonUtility.ToJson(new BeatPayload { id = "A1-TEST" }), true);
            Report("CHECKPOINT", JsonUtility.ToJson(new CheckpointPayload { act = "Act1", checkpoint = "TelemetryTest" }), true);
        }

        void Report(string type, string payload, bool force = false)
        {
            if (string.IsNullOrEmpty(owner) || !force && !Enabled) return;
            client ??= FindAnyObjectByType<NetworkClient>();
            if (client && client.Send(type, payload))
            {
                EventsSent++;
                return;
            }

            Enqueue(type, payload);
        }

        void Enqueue(string type, string payload)
        {
            int bytes = Encoding.UTF8.GetByteCount(type) + Encoding.UTF8.GetByteCount(payload);
            if (bytes > maxQueueSerializedBytes)
            {
                DroppedEvents++;
                return;
            }

            while (pendingBytes + bytes > maxQueueSerializedBytes && pending.Count > 0)
            {
                pendingBytes -= pending.Dequeue().bytes;
                DroppedEvents++;
            }

            pending.Enqueue(new PendingEvent { type = type, payload = payload, bytes = bytes });
            pendingBytes += bytes;
        }

        void Flush()
        {
            client ??= FindAnyObjectByType<NetworkClient>();
            while (pending.Count > 0 && client && client.Send(pending.Peek().type, pending.Peek().payload))
            {
                pendingBytes -= pending.Dequeue().bytes;
                EventsSent++;
            }
        }
    }
}
