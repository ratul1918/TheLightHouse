using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    /// <summary>
    /// Lets the server lean on the night. It can only turn dials the island already has, inside fixed
    /// limits. When it goes quiet every dial returns to where the offline game keeps it.
    /// </summary>
    public sealed class ServerDirectorApplier : MonoBehaviour
    {
        static readonly bool TraceStorm = Environment.GetEnvironmentVariable("LIGHTHOUSE_NETWORK_TRACE") == "1";
        [SerializeField, Min(.1f)] float timeoutSeconds = 5f;
        [SerializeField, Min(.5f)] float pressureMin = .75f;
        [SerializeField, Min(.5f)] float pressureMax = 1.5f;
        [SerializeField] StormController storm;
        [SerializeField, Min(1)] float strangerGap = 60;
        long lastSequence;
        float lastMessageTime, lastPressureTime, lastStranger = -999;
        bool influenced, pressing;
        DrownedManager shore;
        StalkerAI crane;
        public bool ServerInfluenced=>influenced;
        public float PressureMultiplier{get;private set;}=1f;
        internal float Hearing{get;private set;}=1f;
        internal float Search{get;private set;}=1f;
        void Awake(){DontDestroyOnLoad(gameObject);}
        void OnEnable(){NetworkRuntimeState.DirectorMessage+=Message;GameEvents.ServerConnectionChanged+=Connection;}
        void OnDisable(){NetworkRuntimeState.DirectorMessage-=Message;GameEvents.ServerConnectionChanged-=Connection;}
        void Update()
        {
            if(influenced&&Time.unscaledTime-lastMessageTime>timeoutSeconds ||
                pressing&&Time.unscaledTime-lastPressureTime>timeoutSeconds)Fallback("server silent");
        }
        void Connection(ServerConnectionChangedEvent e){if (!e.Connected) { lastSequence = 0; Fallback("connection dropped"); }}
        // Nothing may hurt Daniel before the storm, whoever asks for it.
        static bool Hostile => SceneManager.GetActiveScene().name is "Act3" or "Act4" or "Act5";
        static float Dial(float value,float low,float high)=>float.IsNaN(value)||value<=0?1f:Mathf.Clamp(value,low,high);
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
                    if (pressure == null) return;
                    lastPressureTime = Time.unscaledTime;
                    pressing = true;
                    bool hostile = Hostile;
                    PressureMultiplier = hostile ? Dial(pressure.multiplier, pressureMin, pressureMax) : 1f;
                    Hearing = hostile ? Dial(pressure.hearing, .7f, 1.4f) : 1f;
                    Search = hostile ? Dial(pressure.search, .6f, 1.5f) : 1f;
                    Apply();
                    NetworkRuntimeState.SetDirectorState(PressureMultiplier, NetworkRuntimeState.LatencyMilliseconds, influenced);
                    break;
                case "RADIO_MESSAGE":
                    var radio = JsonUtility.FromJson<TextPayload>(payload);
                    if (radio != null) Say(radio.id, radio.text);
                    break;
                case "LAST_WORDS":
                    var words = JsonUtility.FromJson<TextPayload>(payload);
                    if (words == null || !Hostile || Time.unscaledTime - lastStranger < strangerGap) break;
                    if (Speak("Another keeper", words.text)) lastStranger = Time.unscaledTime;
                    break;
                case "FOGHORN":
                    var horn = JsonUtility.FromJson<HornPayload>(payload);
                    if (horn == null || !Hostile) break;
                    if (!shore) shore = FindAnyObjectByType<DrownedManager>();
                    if (shore) shore.Horn(Mathf.Clamp(horn.seconds, 1, 10));
                    FindAnyObjectByType<AmbientAudioDirector>()?.SoundHorn();
                    IslandChart.Report(horn.left > 0 ? "The coastguard sounds the horn. They turn toward the sea."
                        : "The horn sounds for the last time tonight.", false);
                    break;
            }
        }
        static bool Free => (!SubtitleUI.Instance || !SubtitleUI.Instance.Busy) && Time.timeScale > 0 &&
            !(CinematicView.Current && CinematicView.Current.Busy) && SceneManager.GetActiveScene().name.StartsWith("Act");
        static void Say(string id,string text)
        {
            var set = FindAnyObjectByType<Radio>();
            if (set && Free) set.ReceiveServerMessage(id, text);
        }
        static bool Speak(string who,string text)
        {
            if (string.IsNullOrWhiteSpace(text) || !Free) return false;
            if (Camera.main) GameEvents.RaiseAudioCue(new("device.radio", Camera.main.transform.position, .3f, .85f));
            GameEvents.RequestDialogue(new(who, text));
            return true;
        }
        void Apply()
        {
            if (!shore) shore = FindAnyObjectByType<DrownedManager>();
            if (!crane) crane = FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            if (shore) shore.SetServerPressure(PressureMultiplier);
            if (crane) { crane.SetServerHearingMultiplier(Hearing); crane.SetServerSearchMultiplier(Search); }
        }

        void Fallback(string reason)
        {
            bool wasInfluenced = influenced || pressing;
            influenced = pressing = false;
            if (storm) storm.ClearServerIntensity();
            PressureMultiplier = Hearing = Search = 1f;
            if (wasInfluenced) Apply();
            NetworkRuntimeState.SetDirectorState(1, 0, false);
            if (wasInfluenced) Debug.LogWarning("Server director fallback: " + reason);
        }
        [Serializable] sealed class StormPayload{public float intensity;public float thunderIn;}
        [Serializable] sealed class PressurePayload{public float multiplier,hearing,search;}
        [Serializable] sealed class HornPayload{public int left;public float seconds;}
        [Serializable] sealed class TextPayload{public string id;public string text;}
    }
}
