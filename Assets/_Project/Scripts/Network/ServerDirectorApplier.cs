using System;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class ServerDirectorApplier : MonoBehaviour
    {
        static readonly bool TraceStorm = Environment.GetEnvironmentVariable("LIGHTHOUSE_NETWORK_TRACE") == "1";
        [SerializeField, Min(.1f)] float timeoutSeconds = 5f;
        [SerializeField, Min(.5f)] float pressureMin = .75f;
        [SerializeField, Min(.5f)] float pressureMax = 1.5f;
        [SerializeField] StormController storm;
        long lastSequence;
        float lastMessageTime;
        bool influenced;
        public bool ServerInfluenced=>influenced;
        public float PressureMultiplier{get;private set;}=1f;
        void Awake(){DontDestroyOnLoad(gameObject);}
        void OnEnable(){NetworkRuntimeState.DirectorMessage+=Message;GameEvents.ServerConnectionChanged+=Connection;}
        void OnDisable(){NetworkRuntimeState.DirectorMessage-=Message;GameEvents.ServerConnectionChanged-=Connection;}
        void Update()
        {
            if(influenced&&Time.unscaledTime-lastMessageTime>timeoutSeconds)Fallback("server silent");
        }
        void Connection(ServerConnectionChangedEvent e){if (!e.Connected) { lastSequence = 0; Fallback("connection dropped"); }}
        void Message(string type, string payload, long sequence)
        {
            if (sequence <= lastSequence) return;
            lastSequence = sequence;
            if (!storm) storm = FindAnyObjectByType<StormController>();
            switch (type)
            {
                case "STORM_STATE":
                    var weather = JsonUtility.FromJson<StormPayload>(payload);
                    if (weather == null || !storm || !storm.IsActive || float.IsNaN(weather.intensity)) return;
                    storm.ApplyServerIntensity(Mathf.Clamp01(weather.intensity));
                    if (Debug.isDebugBuild && TraceStorm)
                        Debug.Log($"Director storm sequence {sequence}, intensity {weather.intensity:F4}");
                    influenced = true;
                    lastMessageTime = Time.unscaledTime;
                    NetworkRuntimeState.RecordStormSequence(sequence);
                    NetworkRuntimeState.SetDirectorState(PressureMultiplier, NetworkRuntimeState.LatencyMilliseconds, true);
                    break;
                case "PRESSURE_DELTA":
                    var pressure = JsonUtility.FromJson<PressurePayload>(payload);
                    if (pressure == null || float.IsNaN(pressure.multiplier)) return;
                    PressureMultiplier = Mathf.Clamp(pressure.multiplier, pressureMin, pressureMax);
                    NetworkRuntimeState.SetDirectorState(PressureMultiplier, NetworkRuntimeState.LatencyMilliseconds, influenced);
                    break;
                case "RADIO_MESSAGE":
                    var radio = JsonUtility.FromJson<TextPayload>(payload);
                    if (radio != null) FindAnyObjectByType<Radio>()?.ReceiveServerMessage(radio.id, radio.text);
                    break;
            }
        }

        void Fallback(string reason)
        {
            bool wasInfluenced = influenced;
            influenced = false;
            if (storm) storm.ClearServerIntensity();
            PressureMultiplier = 1f;
            NetworkRuntimeState.SetDirectorState(1, 0, false);
            if (wasInfluenced) Debug.LogWarning("Server director fallback: " + reason);
        }
        [Serializable] sealed class StormPayload{public float intensity;public float thunderIn;}
        [Serializable] sealed class PressurePayload{public float multiplier;}
        [Serializable] sealed class TextPayload{public string id;public string text;}
    }
}
