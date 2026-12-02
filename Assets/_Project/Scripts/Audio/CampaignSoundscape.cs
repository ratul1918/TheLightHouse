using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class CampaignSoundscape : MonoBehaviour
    {
        [SerializeField] Vector2 incidentalInterval = new(5f, 12f);
        [SerializeField, Min(1f)] float shoreHearingDistance = 30f;
        [SerializeField, Range(0f, 1f)] float effectsGain = .6f;
        [SerializeField, Range(0f, 1f)] float bedGain = .36f;
        [SerializeField, Range(0f, 1f)] float composure = 1f;
        [SerializeField, Min(.1f)] float drownedVoiceInterval = 1.8f;
        GameState state;
        bool hidden, holding;
        float stamina = 1f, storm, wind, ocean, daylight, pressure, nextIncidental;
        DrownedFigure[] shorelineFigures = System.Array.Empty<DrownedFigure>();
        Transform stormOwner;
        Transform[] windows = System.Array.Empty<Transform>();
        Vector3? lastFigure;
        float drownedVoiceAt, lastFigureMovement;
        SpatialAudio Audio => SpatialAudio.Instance;

        void OnEnable()
        {
            GameEvents.GameStateChanged += State;
            GameEvents.PlayerHidden += Hidden;
            GameEvents.BreathChanged += Breath;
            GameEvents.StaminaChanged += Stamina;
            GameEvents.LightningAudioRequested += Lightning;
            GameEvents.FigureAdvanced += Advanced;
            GameEvents.DrownedPressureChanged += Pressure;
            GameEvents.StormAudioChanged += Storm;
            GameEvents.PageRead += Page;
            GameEvents.CheckpointReached += Checkpoint;
            GameEvents.ItemCollected += Toast;
            GameEvents.DawnReached += Dawn;
            SceneManager.activeSceneChanged += ResetScene;
        }

        void OnDisable()
        {
            GameEvents.GameStateChanged -= State;
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.BreathChanged -= Breath;
            GameEvents.StaminaChanged -= Stamina;
            GameEvents.LightningAudioRequested -= Lightning;
            GameEvents.FigureAdvanced -= Advanced;
            GameEvents.DrownedPressureChanged -= Pressure;
            GameEvents.StormAudioChanged -= Storm;
            GameEvents.PageRead -= Page;
            GameEvents.CheckpointReached -= Checkpoint;
            GameEvents.ItemCollected -= Toast;
            GameEvents.DawnReached -= Dawn;
            SceneManager.activeSceneChanged -= ResetScene;
        }

        void State(GameStateChangedEvent value) => state = value.Current;
        void ResetScene(Scene previous, Scene next)
        {
            StopAllCoroutines();
            state = GameState.Intro;
            stormOwner = null;
            hidden = holding = false;
            stamina = previousBreath = 1f;
            pressure = storm = wind = ocean = daylight = 0f;
            drownedVoiceAt = lastFigureMovement = nextIncidental = 0f;
            lastFigure = null;
        }
        void Hidden(PlayerHiddenEvent value) { hidden = value.IsHidden; holding = false; }
        void Breath(float value)
        {
            bool next = hidden && value < previousBreath;
            if (next && !holding) Cue("movement.hold", Vector3.zero, .3f);
            previousBreath = value;
            holding = next;
        }
        float previousBreath = 1f;
        void Stamina(StaminaChangedEvent value) => stamina = value.Capacity > 0f ? value.Current / value.Capacity : 1f;
        void Pressure(float value) => pressure = value;
        void Storm(Transform owner, float rain, float windIntensity, float oceanIntensity, float daylightIntensity)
        {
            if (!owner || !owner.gameObject.scene.isLoaded) return;
            stormOwner = owner;
            storm = rain;
            wind = windIntensity;
            ocean = oceanIntensity;
            daylight = daylightIntensity;
        }
        void Page(PageReadEvent value) => Cue("ui.page", Vector3.zero, .18f);
        void Checkpoint(CheckpointReachedEvent value) => Cue("ui.checkpoint", Vector3.zero, .18f);
        void Toast(ItemCollectedEvent value) => Cue("ui.toast", Vector3.zero, .13f);
        void Lightning(float delay) => StartCoroutine(ThunderAfter(delay));
        IEnumerator ThunderAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Audio || !Audio.Listener || !stormOwner) yield break;
            float gain = effectsGain * Mathf.Lerp(.32f, 1f, Mathf.Max(storm, wind));
            Cue(Audio.Rooms.Indoors ? "ambience.thunder.in" : "ambience.thunder.out", Vector3.zero, gain);
        }
        void Advanced(FigureAdvancedEvent value)
        {
            lastFigure = value.To;
            lastFigureMovement = Time.time;
            Cue("drowned.shuffle", value.To, effectsGain);
            if (Time.time < drownedVoiceAt) return;
            drownedVoiceAt = Time.time + drownedVoiceInterval;
            Cue("drowned.exhale", value.To, effectsGain * .44f);
        }

        void Dawn(DawnReachedEvent value)
        {
            if (lastFigure.HasValue) Cue("drowned.retreat", lastFigure.Value, effectsGain * .65f);
            lastFigure = null;
            pressure = 0f;
        }
        public void SetComposure(float value) => composure = Mathf.Clamp01(value);
        public void BindWindows(Transform[] points) => windows = points;

        Vector3? NearestWindow(Transform listener)
        {
            Vector3? position = lastFigure;
            float distance = float.MaxValue;
            foreach (var window in windows)
            {
                if (!window || window.gameObject.scene != listener.gameObject.scene) continue;
                float square = (window.position - listener.position).sqrMagnitude;
                if (square >= distance) continue;
                distance = square;
                position = window.position;
            }
            return position;
        }
        public void BindShoreline(DrownedFigure[] figures) { shorelineFigures = figures; lastFigure = null; }

        void Update()
        {
            var audio = Audio;
            if (!audio) return;
            if (!audio.Listener || (!stormOwner && state == GameState.Intro) || state == GameState.Ending)
            {
                foreach (var id in Beds) Loop(id, 0f);
                return;
            }
            var rooms = audio.Rooms;
            bool dawn = state == GameState.Dawn, outside = !rooms.Indoors;
            bool hasWeather = stormOwner && stormOwner.gameObject.scene == audio.Listener.gameObject.scene;
            float rain = hasWeather ? storm : 0f;
            float sea = hasWeather ? ocean : .35f;
            float windLevel = hasWeather ? wind : rain;
            float morning = hasWeather ? daylight : dawn ? 1f : 0f;
            float shoreDistance = shoreHearingDistance;
            foreach (var figure in shorelineFigures)
                if (figure && figure.gameObject.scene == audio.Listener.gameObject.scene)
                    shoreDistance = Mathf.Min(shoreDistance, Vector3.Distance(figure.ShorePosition, audio.Listener.position));
            float shore = 1f - shoreDistance / shoreHearingDistance;
            Loop("ambience.sea", bedGain * Mathf.Lerp(.55f, 1f, sea) * (outside ? .85f : .25f));
            Loop("ambience.shore", outside ? bedGain * shore * Mathf.Lerp(.45f, 1f, sea) : 0f);
            Loop("ambience.wind", outside ? bedGain * Mathf.Lerp(.16f, 1f, windLevel) : 0f);
            Loop("ambience.rain.out", outside ? bedGain * rain : 0f);
            Loop("ambience.rain.in", outside ? 0f : bedGain * rain);
            Loop("ambience.tower.wind", rooms.Room is "upper-landing" or "tower-stairs" ? bedGain * .5f : 0f, rooms.Anchor);
            Loop("ambience.window.storm", !outside && rain > .48f ? bedGain * rain * .66f : 0f);
            Loop("ambience.investigation", !outside && audio.ActiveSnapshot is "Investigation" or "Reading" ? bedGain * .38f : 0f);
            Loop("ambience.drone", dawn ? 0f : bedGain * pressure);
            Loop("ambience.gulls", outside ? bedGain * .45f * morning : 0f);
            Loop("ambience.birds", outside && dawn ? bedGain * .65f * morning : 0f);
            Loop("ambience.calm", dawn ? bedGain * morning : 0f);
            Loop("movement.breath", holding ? 0f : bedGain * Mathf.Max(hidden ? .6f : 0f, 1f - stamina));
            Loop("movement.heart", bedGain * Mathf.Max(hidden ? .6f : 0f, 1f - composure));
            Vector3? window = !dawn && rooms.Indoors && lastFigure.HasValue && pressure > 0f &&
                Time.time - lastFigureMovement < drownedVoiceInterval ? NearestWindow(audio.Listener) : null;
            Loop("drowned.window", window.HasValue ? bedGain * pressure : 0f, window.GetValueOrDefault());
            bool kitchen = rooms.Room == "kitchen-pantry";
            Loop("device.steam", kitchen ? bedGain * .35f : 0f, rooms.Anchor);
            Loop("device.stove", kitchen ? bedGain * .55f : 0f, rooms.Anchor);
            Loop("device.lantern.chain", rooms.Room == "lantern-room" ? bedGain * .42f : 0f, rooms.Anchor);
            Incidental(rooms);
        }

        static readonly string[] Beds = { "ambience.sea", "ambience.shore", "ambience.wind", "ambience.rain.out",
            "ambience.rain.in", "ambience.tower.wind", "ambience.drone", "ambience.gulls", "ambience.birds",
            "ambience.calm", "ambience.window.storm", "ambience.investigation", "movement.breath", "movement.heart",
            "drowned.window", "device.steam", "device.stove", "device.lantern.chain" };

        void Incidental(RoomAcousticsZone rooms)
        {
            if (Time.time < nextIncidental) return;
            nextIncidental = Time.time + Random.Range(incidentalInterval.x, incidentalInterval.y);
            string cue = rooms.Room switch
            {
                "cellar" or "flooded-corridor" => Random.value < .75f ? "ambience.cellar.drip" : "ambience.cellar.pipe",
                "upper-landing" or "tower-stairs" => "ambience.stair.creak",
                "keeper-room" or "entry-hall" when storm > .2f && Random.value < .65f => "ambience.roof.drip",
                "kitchen-pantry" or "storeroom" when storm > .2f => "ambience.roof.drip",
                "keeper-room" or "entry-hall" => "ambience.wood.groan",
                "outdoors" or "courtyard" => "ambience.buoy",
                _ => null
            };
            if (cue != null) Cue(cue, rooms.Anchor + Random.insideUnitSphere, bedGain);
        }

        void Loop(string id, float gain, Vector3 position = default) => Audio.Loop(id, this, position, gain);
        static void Cue(string id, Vector3 position, float gain) => GameEvents.RaiseAudioCue(new(id, position, gain));
    }
}
