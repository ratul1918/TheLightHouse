using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    /// <summary>
    /// Three steps of danger over long stretches of nothing. Something is near, something is looking for him,
    /// something has seen him. When he gets away the score stops dead and leaves him with the weather.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float stingerGain = .34f;
        [SerializeField, Range(0f, 1f)] float uneaseGain = .26f;
        [SerializeField, Range(0f, 1f)] float watchedGain = .24f;
        [SerializeField, Range(0f, 1f)] float huntedGain = .40f;
        [SerializeField, Range(0f, 1f)] float chasedGain = .52f;
        [SerializeField, Range(0f, 1f)] float farewellGain = .16f;
        [SerializeField, Range(0f, 1f)] float underSpeech = .3f;
        [SerializeField, Range(0f, 1f)] float pressureThreshold = .25f;
        [SerializeField, Min(0f)] float stingerCooldown = 9f;
        [SerializeField, Min(0f)] float revelationSeconds = 14f;
        [SerializeField, Min(0f)] float escapeSilence = 5.5f;
        [SerializeField] bool muted;

        float pressure, finaleProgress, revelationUntil, stingerAt, silentUntil, sampleAt, uneaseTurn, chaseHeld;
        bool uneasy;
        StalkerAI crane;
        DrownedManager shore;

        internal enum Danger { None, Watched, Hunted, Chased }
        internal Danger Level { get; private set; }

        bool Muted => muted || GameSettingsManager.ActiveAudioOptions.musicVolume <= 0f;

        void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.DrownedPressureChanged += Pressure;
            GameEvents.FinalePhaseChanged += Finale;
            SceneManager.activeSceneChanged += ResetScene;
        }

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.DrownedPressureChanged -= Pressure;
            GameEvents.FinalePhaseChanged -= Finale;
            SceneManager.activeSceneChanged -= ResetScene;
        }

        void ResetScene(Scene oldScene, Scene scene)
        {
            pressure = finaleProgress = revelationUntil = stingerAt = silentUntil = sampleAt = chaseHeld = 0f;
            Level = Danger.None;
            crane = null;
            shore = null;
            uneasy = false;
            // A chapter opens on its own weather. The score waits until he has looked around.
            uneaseTurn = Time.time + 16f;
        }

        void Pressure(float value) => pressure = value;
        void Finale(FinalePhaseChangedEvent value) =>
            finaleProgress = value.Phase == FinalePhase.Hold ? value.Progress : value.Phase == FinalePhase.Escape ? 0f : finaleProgress;

        void Beat(StoryBeatTriggeredEvent value)
        {
            if (value.Id is "A4-B05" or "A5-B04") revelationUntil = Time.time + revelationSeconds;
            if (value.Id is not ("A2-B02" or "A3-B02" or "A3-B06" or "A4-B03" or "A4-B05" or "A5-B03" or "A5-B04" or "A5-B06") ||
                Muted || Time.unscaledTime < stingerAt || !SpatialAudio.Instance) return;
            string cue = "music." + value.Id;
            if (!SpatialAudio.Instance.HasClip(cue)) return;
            bool speaking = SubtitleUI.Instance && SubtitleUI.Instance.Performance;
            // The dawn and the farewell are kind. They come in under everything else.
            float weight = value.Id is "A5-B04" or "A5-B06" ? .6f : 1f;
            GameEvents.RaiseAudioCue(new(cue, Vector3.zero, stingerGain * weight * (speaking ? .5f : 1f)));
            stingerAt = Time.unscaledTime + stingerCooldown;
        }

        Danger Sense(Vector3 ear)
        {
            if (!crane) crane = FindAnyObjectByType<StalkerAI>();
            if (!shore) shore = FindAnyObjectByType<DrownedManager>();
            var level = Danger.None;
            if (crane && crane.isActiveAndEnabled && !crane.PostRevealMode)
            {
                float away = Vector3.Distance(crane.transform.position, ear);
                if (crane.CurrentState == StalkerAI.StalkerState.Hunt) return Danger.Chased;
                bool looking = crane.CurrentState is StalkerAI.StalkerState.Search or StalkerAI.StalkerState.Investigate or
                    StalkerAI.StalkerState.CheckHidingSpot or StalkerAI.StalkerState.Climb;
                if (looking && away < 24f) level = Danger.Hunted;
                else if (away < 13f) level = Danger.Watched;
            }
            if (DrownedGrasp.Current is { } dead)
            {
                if (dead.Holding) return Danger.Chased;
                if (dead.Reaching) return Danger.Hunted;
            }
            if (level < Danger.Hunted && shore && shore.isActiveAndEnabled && shore.Restless && shore.FinaleRoster != null)
            {
                float nearest = 100;
                foreach (var figure in shore.FinaleRoster)
                    if (figure && figure.CanSpeak)
                        nearest = Mathf.Min(nearest, Vector3.Distance(figure.Presentation.transform.position, ear));
                if (nearest < 6f && shore.Advancing) level = Danger.Hunted;
                else if (nearest < 15f) level = Danger.Watched;
            }
            return level;
        }

        void Update()
        {
            var audio = SpatialAudio.Instance;
            if (!audio) return;
            string mix = audio.ActiveSnapshot;
            bool quiet = Muted || !audio.Listener || mix is "Pause" or "Reading" or "Underwater-muffle" ||
                !SaveSystem.IsAct(SceneManager.GetActiveScene().name);
            bool safeRoom = audio.Rooms.Safe, hiding = mix == "Hiding";
            if (!quiet && Time.time >= sampleAt)
            {
                sampleAt = Time.time + .25f;
                var sensed = Sense(audio.Listener.position);
                if (sensed == Danger.Chased) chaseHeld = Time.time;
                // Losing him is a silence, not a fade.
                else if (Level == Danger.Chased && Time.time - chaseHeld > .6f)
                {
                    silentUntil = Time.time + escapeSilence;
                    audio.Cut("music.exposed", this);
                    audio.Cut("music.tension", this);
                    audio.Cut("music.unease", this);
                    uneasy = false;
                    uneaseTurn = silentUntil + 9f;
                }
                else if (Level == Danger.Chased) sensed = Danger.Chased;
                Level = sensed;
            }
            bool silent = quiet || Time.time < silentUntil && Level != Danger.Chased;
            float speech = SubtitleUI.Instance && SubtitleUI.Instance.Performance ? underSpeech : 1f;

            float finale = mix is "Finale" or "NightRain" or "Stalking" or "SevereStorm"
                ? huntedGain * .8f * Mathf.InverseLerp(pressureThreshold, 1, Mathf.Max(pressure * .7f, finaleProgress)) : 0;
            float tension = Mathf.Max(Level switch
            {
                Danger.Watched => watchedGain, Danger.Hunted => huntedGain, Danger.Chased => watchedGain, _ => 0
            }, finale);
            // From inside a cupboard it is mostly his own heart.
            if (hiding) tension *= .35f;
            if (safeRoom) tension *= .25f;
            float exposed = Level == Danger.Chased && !hiding ? chasedGain : 0;

            // Dusk and night are not scored from end to end. The bowed metal comes, stays a minute, and goes.
            if (Time.time >= uneaseTurn)
            {
                uneasy = !uneasy;
                uneaseTurn = Time.time + (uneasy ? Random.Range(48f, 80f) : Random.Range(22f, 48f));
            }
            bool dusk = mix is "Sunset" or "Stalking" or "NightRain" or "GeneratorFailure" or "SevereStorm" or "Investigation" or "Finale";
            float unease = uneasy && (dusk || mix == "DaylightExploration") && Level < Danger.Hunted && Time.time >= revelationUntil ? uneaseGain : 0;
            if (!dusk) unease *= .55f;
            if (Level == Danger.Watched) unease *= .5f;
            if (safeRoom || hiding) unease *= .4f;

            float farewell = Time.time < revelationUntil ? farewellGain : 0;
            audio.Loop("music.unease", this, Vector3.zero, silent ? 0f : unease * speech);
            audio.Loop("music.tension", this, Vector3.zero, silent ? 0f : tension * speech);
            audio.Loop("music.exposed", this, Vector3.zero, silent ? 0f : exposed * speech);
            audio.Loop("music.farewell", this, Vector3.zero, quiet ? 0f : farewell * speech);
        }
    }
}
