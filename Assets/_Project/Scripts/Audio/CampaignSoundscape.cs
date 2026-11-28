using System.Collections;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class CampaignSoundscape : MonoBehaviour
    {
        [SerializeField] Vector2 incidentalInterval = new(5f, 12f);
        [SerializeField, Min(1f)] float shoreHearingDistance = 30f;
        [SerializeField, Range(0f, 1f)] float effectsGain = .6f;
        [SerializeField, Range(0f, 1f)] float bedGain = .36f;
        [SerializeField, Range(0f, 1f)] float composure = 1f;
        GameState state;
        bool hidden, holding;
        float stamina = 1f, storm, pressure, nextIncidental;
        DrownedFigure[] shorelineFigures = System.Array.Empty<DrownedFigure>();
        Transform stormOwner;
        Transform[] windows = System.Array.Empty<Transform>();
        Vector3? lastFigure;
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
        }

        void State(GameStateChangedEvent value) => state = value.Current;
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
        void Storm(Transform owner, float value) { stormOwner = owner; storm = value; }
        void Page(PageReadEvent value) => Cue("ui.page", Vector3.zero, .18f);
        void Checkpoint(CheckpointReachedEvent value) => Cue("ui.checkpoint", Vector3.zero, .18f);
        void Toast(ItemCollectedEvent value) => Cue("ui.toast", Vector3.zero, .13f);
        void Lightning(float delay) => StartCoroutine(ThunderAfter(delay));
        IEnumerator ThunderAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Audio || !Audio.Listener || !stormOwner) yield break;
            Cue(Audio.Rooms.Indoors ? "ambience.thunder.in" : "ambience.thunder.out", Vector3.zero, effectsGain);
        }
        void Advanced(FigureAdvancedEvent value)
        {

            lastFigure = value.To;
            Cue("drowned.shuffle", value.To, effectsGain);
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
            if (!audio.Listener || state is GameState.Intro or GameState.Ending)
            {
                foreach (var id in Beds) Loop(id, 0f);
                return;
            }
            var rooms = audio.Rooms;
            bool dawn = state == GameState.Dawn, outside = !rooms.Indoors;
            float rain = stormOwner && dawn == false ? storm : 0f;
            float shoreDistance = shoreHearingDistance;
            foreach (var figure in shorelineFigures)
                if (figure && figure.gameObject.scene == audio.Listener.gameObject.scene)
                    shoreDistance = Mathf.Min(shoreDistance, Vector3.Distance(figure.ShorePosition, audio.Listener.position));
            float shore = 1f - shoreDistance / shoreHearingDistance;
            Loop("ambience.sea", dawn ? 0f : bedGain * (outside ? .85f : .25f));
            Loop("ambience.shore", outside && !dawn ? bedGain * shore : 0f);
            Loop("ambience.wind", outside ? bedGain * Mathf.Lerp(.28f, 1f, rain) : 0f);
            Loop("ambience.rain.out", outside ? bedGain * rain : 0f);
            Loop("ambience.rain.in", outside ? 0f : bedGain * rain);
            Loop("ambience.tower.wind", rooms.Room is "upper-landing" or "tower-stairs" ? bedGain * .5f : 0f, rooms.Anchor);
            Loop("ambience.drone", dawn ? 0f : bedGain * pressure);
            Loop("ambience.gulls", outside && state == GameState.Dusk ? bedGain * .45f : 0f);
            Loop("ambience.birds", outside && dawn ? bedGain * .65f : 0f);
            Loop("ambience.calm", dawn ? bedGain : 0f);
            Loop("movement.breath", holding ? 0f : bedGain * Mathf.Max(hidden ? .6f : 0f, 1f - stamina));
            Loop("movement.heart", bedGain * Mathf.Max(hidden ? .6f : 0f, 1f - composure));
            Vector3? window = !dawn && rooms.Indoors && pressure > 0f ? NearestWindow(audio.Listener) : null;
            Loop("drowned.window", window.HasValue ? bedGain * pressure : 0f, window.GetValueOrDefault());
            bool kitchen = rooms.Room == "kitchen-pantry";
            Loop("device.steam", kitchen ? bedGain * .35f : 0f, rooms.Anchor);
            Loop("device.stove", kitchen ? bedGain * .55f : 0f, rooms.Anchor);
            Loop("device.lantern.chain", rooms.Room == "lantern-room" ? bedGain * .42f : 0f, rooms.Anchor);
            Incidental(rooms);
        }

        static readonly string[] Beds = { "ambience.sea", "ambience.shore", "ambience.wind", "ambience.rain.out",
            "ambience.rain.in", "ambience.tower.wind", "ambience.drone", "ambience.gulls", "ambience.birds",
            "ambience.calm", "movement.breath", "movement.heart", "drowned.window", "device.steam", "device.stove", "device.lantern.chain" };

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
