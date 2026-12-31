using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class CampaignSoundscape : MonoBehaviour
    {
        [SerializeField] Vector2 incidentalInterval = new(12f, 26f);
        [SerializeField, Min(1f)] float shoreHearingDistance = 30f;
        [SerializeField, Range(0f, 1f)] float effectsGain = .6f;
        [SerializeField, Range(0f, 1f)] float bedGain = .46f;
        [SerializeField, Range(0f, 1f)] float heartGain = .32f;
        [SerializeField, Range(0f, 1f)] float exposedCoastGain = .9f;
        [SerializeField, Min(1)] float groveRange = 14f;
        [SerializeField, Min(.1f)] float groveRefresh = .38f;
        readonly System.Random variation = new();
        Transform[] pines = System.Array.Empty<Transform>();
        Transform nearPine;
        int thunderIndex;
        float nextSurvey, nextBird, quietUntil, density = 1;
        string previousIncidental;
        float nextOddity;
        static readonly string[] ThunderInside = { "ambience.thunder.in", "ambience.thunder.in2", "ambience.thunder.in3" };
        static readonly string[] ThunderOutside = { "ambience.thunder.out", "ambience.thunder.out2", "ambience.thunder.out3" };
        internal float Grove { get; private set; }
        internal bool Wet => storm > .36f;
        [SerializeField, Range(0f, 1f)] float composure = 1f;
        [SerializeField, Min(.1f)] float drownedVoiceInterval = 1.8f;
        [SerializeField] Vector2 breathingInterval = new(3.1f, 7.8f);
        FirstPersonController body;
        PlayerHealthState health;
        // One bank of Daniel's existing performance edits. Use shuffle bags
        // per register, and carry the last take across state changes.
        enum Effort { Calm, Walk, Run, Winded, Fear, Hurt, Hidden }
        static readonly string[] Air = { "BreathStill", "BreathWalk", "REACT_DAN_HOLD_BREATH",
            "BreathTense", "REACT_DAN_EXHAUST_01", "REACT_DAN_EXHAUST_02", "REACT_DAN_EXHAUST_03" };
        static readonly int[] Register = { 7, 7, 122, 124, 15, 123, 7 };
        readonly int[] bags = new int[7];
        int lastAir;
        float nextBreath, windedUntil, breathEnd, effort, lastRelease;
        Effort previous;
        StalkerAI stalker;
        internal float BreathMix { get; private set; }
        internal string BreathState => holding ? "Held" : previous switch
        {
            Effort.Calm=>"Calm",Effort.Walk=>"Walk",Effort.Run=>"Run",Effort.Winded=>"Winded",
            Effort.Fear=>"Fear",Effort.Hurt=>"Hurt",_=>"Hidden"
        };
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
            GameEvents.DawnReached += Dawn;
            GameEvents.PlayerDeath += Undertow;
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
            GameEvents.DawnReached -= Dawn;
            GameEvents.PlayerDeath -= Undertow;
            SceneManager.activeSceneChanged -= ResetScene;
        }

        void State(GameStateChangedEvent value) => state = value.Current;
        void ResetScene(Scene oldScene, Scene next)
        {
            StopAllCoroutines();
            state = GameState.Intro;
            stormOwner = null;
            hidden = holding = false;
            stamina = previousBreath = 1f;
            body = null;
            health=null;
            stalker=null;
            effort=BreathMix=windedUntil=breathEnd=lastRelease=0;
            nextBreath=Time.time+6f;
            previous=Effort.Calm;
            lastAir=0;
            System.Array.Clear(bags,0,bags.Length);
            pressure = storm = wind = ocean = daylight = 0f;
            drownedVoiceAt = lastFigureMovement = nextIncidental = 0f;
            lastFigure = null;
            nearPine = null;
            Grove = nextSurvey = quietUntil = 0;
            nextBird = Time.time + 6;
            nextOddity = Time.time + 45;
            previousIncidental = null;
        }
        void Hidden(PlayerHiddenEvent value)
        {
            if (hidden != value.IsHidden && Audio && Audio.Listener)
                Cue(value.IsHidden ? "hide.enter" : "hide.leave", Audio.Listener.position, .27f);
            if (value.IsHidden!=hidden) nextBreath=Time.time+1.25f;
            hidden = value.IsHidden;
            holding = false;
        }
        void Breath(float value)
        {
            bool next = hidden && (health && health.CurrentSpot ? health.CurrentSpot.HoldingBreath : value < previousBreath);
            if(holding && !next) { lastRelease=Time.time; nextBreath=Time.time+.55f; }
            if (next && !holding) Cue("movement.hold", Vector3.zero, .3f);
            previousBreath = value;
            holding = next;
        }
        float previousBreath = 1f;
        void Stamina(StaminaChangedEvent value)
        {
            float previous = stamina;
            stamina = value.Capacity > 0f ? value.Current / value.Capacity : 1f;
            if (previous >= .2f && stamina < .2f)
            {
                windedUntil = Time.time + breathingInterval.x;
                nextBreath = Mathf.Min(nextBreath, Time.time + .35f);
            }
        }


        int Draw(Effort state)
        {
            int i=(int)state, mask=bags[i] & ~lastAir;
            if(mask==0) mask=Register[i] & ~lastAir;
            int pick=0, count=0;
            for(int j=0;j<Air.Length;j++)
                if((mask & (1<<j))!=0 && variation.Next(++count)==0) pick=j;
            lastAir=1<<pick;
            bags[i]=mask & ~lastAir;
            return pick;
        }

        void Breathe(SpatialAudio audio)
        {
            if(Time.timeScale<=0) return;
            if(!body)
            {
                body=audio.Listener.GetComponentInParent<FirstPersonController>();
                if(!body) return;
                health=body.GetComponent<PlayerHealthState>();
                stalker=FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            }
            float now=Time.time;
            bool running=body.IsSprinting && body.Speed>.5f;
            bool injured=health && (health.IsBleeding || health.NormalizedHealth<.45f);
            bool near=stalker && stalker.isActiveAndEnabled && !stalker.PostRevealMode &&
                (stalker.transform.position-body.transform.position).sqrMagnitude<81 &&
                stalker.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot or StalkerAI.StalkerState.Climb;
            bool close=hidden && health && health.CurrentSpot && health.CurrentSpot.CloseBreathing;
            bool fear=near || pressure>.62f && lastFigure.HasValue &&
                (lastFigure.Value-body.transform.position).sqrMagnitude<100 && now-lastFigureMovement<3;
            float target=running ? Mathf.Lerp(.42f,1,1-stamina) : Mathf.Clamp01(.75f-stamina);
            effort=Mathf.MoveTowards(effort,target,Time.deltaTime*(running?.23f:.084f));
            Effort mode=hidden?Effort.Hidden:injured?Effort.Hurt:now<windedUntil || stamina<.22f || !running && effort>.46f
                ?Effort.Winded:running?Effort.Run:fear?Effort.Fear:body.Speed>.35f?Effort.Walk:Effort.Calm;
            if(previous!=mode && mode is Effort.Winded or Effort.Fear or Effort.Run)
                nextBreath=Mathf.Min(nextBreath,now+Between(.76f,1.7f));
            previous=mode;
            bool line=SubtitleUI.Instance && SubtitleUI.Instance.Performance;
            bool silent=holding || health && health.IsCaught || CinematicView.Current && CinematicView.Current.Busy;
            BreathMix=Mathf.MoveTowards(BreathMix,silent?0:line?.13f:hidden?.48f:1f,Time.deltaTime*(silent?13:4));
            if(silent || line || now<nextBreath || now<breathEnd)return;
            (float gain,float delay)=mode switch
            {
                Effort.Hidden => (close?.24f:now-lastRelease<2?.17f:.096f, Between(5.3f,9.6f)),
                Effort.Winded => (.22f+.19f*effort,Between(2.8f,4.7f)),
                Effort.Run => (.085f+.29f*effort,Between(3.3f,5.5f)),
                Effort.Hurt => (.145f+.15f*(1-health.NormalizedHealth),Between(4.2f,7.1f)),
                Effort.Fear => (.16f,Between(4.8f,8.1f)),
                Effort.Walk => (.057f+.09f*effort,Between(7.4f,12.5f)),
                _ => (.026f,Between(12f,23f))
            };
            // Cosmetic only. HidingSpot owns the intentional acoustic evidence.
            float length=audio.Vocal("movement.breath",Air[Draw(mode)],Vector3.zero,gain*Between(.84f,1.04f));
            breathEnd=now+length+.38f;
            nextBreath=now+Mathf.Max(.5f,delay*Mathf.Clamp(breathingInterval.x/3.1f,.7f,1.5f));
        }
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
        void Lightning(float delay) => StartCoroutine(ThunderAfter(delay));
        IEnumerator ThunderAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Audio || !Audio.Listener || !stormOwner) yield break;
            float gain = effectsGain * Mathf.Lerp(.32f, 1f, Mathf.Max(storm, wind));
            thunderIndex = (thunderIndex + variation.Next(1, 3)) % 3;
            Cue((Audio.Rooms.Indoors ? ThunderInside : ThunderOutside)[thunderIndex], Vector3.zero, gain);
        }
        void Advanced(FigureAdvancedEvent value)
        {
            lastFigure = value.To;
            lastFigureMovement = Time.time;
            // Act 5's local wake emits at the moving foot, not the future station.
            if(state==GameState.Finale) return;
            Cue("drowned.shuffle", value.To, effectsGain);
            if (Time.time < drownedVoiceAt) return;
            drownedVoiceAt = Time.time + drownedVoiceInterval;
            Cue("drowned.exhale", value.To, effectsGain * .44f);
        }

        [SerializeField, Range(0, 1)] float deathGain = .82f;
        void Undertow() => Cue("death.undertow", Vector3.zero, deathGain);

        void Dawn(DawnReachedEvent value)
        {
            // Dawn is a decision, not a water contact. ShoreWake owns the actual steps.
            lastFigure = null;
            pressure = 0f;
        }
        public void SetComposure(float value) => composure = Mathf.Clamp01(value);
        internal void BindPines(Transform[] trees) { pines = trees; nextSurvey = 0; }
        public void BindWindows(Transform[] points) => windows = points;

        Vector3? NearestWindow(Transform listener, bool fallback = true)
        {
            Vector3? position = fallback ? lastFigure : null;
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
            var listener = audio.Listener;
            if (Time.time >= nextSurvey)
            {
                nextSurvey = Time.time + groveRefresh;
                float nearest = groveRange * groveRange;
                nearPine = null;
                foreach (var tree in pines)
                {
                    if (!tree || tree.gameObject.scene != listener.gameObject.scene) continue;
                    float distance = (tree.position-listener.position).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; nearPine = tree; }
                }
            }
            Grove = outside && nearPine ? Mathf.Clamp01(1 - Vector3.Distance(listener.position,nearPine.position)/groveRange) : 0;
            bool performing = SubtitleUI.Instance && SubtitleUI.Instance.Performance;
            bool memory = CinematicView.Current && CinematicView.Current.Memory;
            bool danger = audio.ActiveSnapshot is "Pursuit" or "Stalking" || pressure > .6f;
            float target = dawn && performing ? .42f : memory ? .26f : hidden ? .45f : performing ? .74f : danger ? .67f : Time.time < quietUntil ? .54f : 1f;
            density = Mathf.Lerp(density,target,1-Mathf.Exp(-Time.unscaledDeltaTime*1.1f));
            float bed = bedGain * density;
            bool dock = rooms.Room is "dock" or "shoreline";
            bool tower = rooms.Room is "upper-landing" or "tower-stairs" or "tower-landing" or "lantern-room" or "gallery";
            float coast = bed * exposedCoastGain;
            Loop("ambience.sea", Mathf.Lerp(.48f,.94f,sea) * (outside ? coast * (1-.55f*Grove) : bed*.24f));
            Loop("ambience.shore", outside ? coast * Mathf.Max(shore*.66f,dock ? .86f : 0) : 0f);
            Loop("ambience.squall", outside ? coast * Mathf.InverseLerp(.45f,1,sea) * rain : 0);
            Loop("ambience.wind", outside ? coast * Mathf.Lerp(.31f,1,windLevel) * (1-.7f*Grove) : 0f);
            Loop("ambience.canopy", bed*Grove, nearPine ? nearPine.position + Vector3.up*2 : default);
            Loop("ambience.rain.out", outside ? coast * rain : 0f);
            Loop("ambience.rain.in", outside ? 0f : bed * rain * (rooms.Room is "cellar" or "hidden-room" ? .12f : .55f));
            Loop("ambience.tower.wind", tower ? bed*.56f : 0, rooms.Anchor);
            var glass = !outside && rain > .1f ? NearestWindow(listener,false) : null;
            Loop("ambience.window.storm", glass.HasValue ? bed*rain*.72f : 0, glass.GetValueOrDefault());
            Loop("ambience.calm", dawn ? bed * morning * .54f : 0);
            Breathe(audio);
            float injury = health && !health.IsCaught ? .48f * Mathf.InverseLerp(.30f, 0, health.NormalizedHealth) : 0;
            Loop("movement.heart", heartGain * Mathf.Max(injury, Mathf.Max(hidden ? .6f : 0f, 1f - composure)));
            Vector3? window = !dawn && rooms.Indoors && lastFigure.HasValue && pressure > 0f &&
                Time.time - lastFigureMovement < drownedVoiceInterval ? NearestWindow(audio.Listener) : null;
            Loop("drowned.window", window.HasValue ? bedGain * pressure : 0f, window.GetValueOrDefault());
            if (!hidden && !performing && !memory && Time.timeScale > 0)
                Incidental(rooms, listener, morning, rain, dock, tower, danger);
        }

        static readonly string[] Beds = { "ambience.sea", "ambience.shore", "ambience.wind", "ambience.rain.out",
            "ambience.rain.in", "ambience.tower.wind", "ambience.canopy", "ambience.squall", "ambience.calm",
            "ambience.window.storm", "movement.heart", "movement.breath", "drowned.window" };

        float Between(float low, float high) => Mathf.Lerp(low,high,(float)variation.NextDouble());

        void Incidental(RoomAcousticsZone rooms,Transform ear,float light,float rain,bool dock,bool tower,bool danger)
        {
            if (Time.time >= nextBird && !rooms.Indoors && light>.5f && !danger && rain<.2f && Grove<.25f)
            {
                nextBird = Time.time + Between(28,55);
                Cue(variation.Next(2)==0 ? "ambience.gullA" : "ambience.gullB",
                    ear.position + new Vector3(Between(-9,9),6,-9),.35f);
            }
            if (Time.time < nextIncidental) return;
            nextIncidental = Time.time + Between(incidentalInterval.x,incidentalInterval.y);
            int choice = variation.Next(3);
            string cue = rooms.Room switch
            {
                "cellar" or "hidden-room" or "flooded-corridor" or "cellar-stair" =>
                    choice==0 ? "ambience.cellar.pipe" : "ambience.cellar.drip",
                "boat-shed" => choice==0 ? "ambience.rigging" : "ambience.hull",
                _ when tower => choice==0 ? "ambience.stair.creak" : choice==1 ? "ambience.chain" : "ambience.tower.tick",
                _ when dock => choice==0 ? "ambience.rigging" : "ambience.hull",
                _ when rooms.Indoors => rain>.25f && choice==0 ? "ambience.roof.drip" :
                    choice==1 ? "ambience.joist" : "ambience.wood.groan",
                _ when Grove>.15f => choice==0 ? "ambience.branch" : choice==1 ? "ambience.leaves" : "ambience.distant",
                _ when danger => "ambience.distant",
                _ => null
            };
            // Now and then the house does something that a house should not do.
            string act = ear.gameObject.scene.name;
            if (rooms.Indoors && light<.5f && act!="Act1" && Time.time>=nextOddity)
            {
                nextOddity = Time.time + Between(75,150);
                bool deep = rooms.Room is "cellar" or "hidden-room" or "flooded-corridor" or "cellar-stair";
                int odd = variation.Next(4);
                string strange = odd==3 && act!="Act2" ? "ambience.whisper" : tower || deep || odd==0 ? "ambience.metal.bend" :
                    odd==1 ? "ambience.knock.below" : "ambience.steps.above";
                Vector3 from = strange switch
                {
                    "ambience.whisper" => ear.position - ear.forward*1.6f + ear.right*Between(-.8f,.8f),
                    "ambience.knock.below" => ear.position + new Vector3(Between(-2.5f,2.5f),-2.2f,Between(-2.5f,2.5f)),
                    _ => ear.position + new Vector3(Between(-3,3),3,Between(-3,3))
                };
                // Not while something real is close. A false step must never hide a true one.
                if (!danger) { Cue(strange,from,strange=="ambience.whisper" ? .5f : .6f); previousIncidental=strange; return; }
            }
            if (cue==null || cue==previousIncidental || danger && choice==0) { quietUntil=Time.time+Between(3,6); return; }
            previousIncidental=cue;
            Vector3 center = Grove>.15f && nearPine && !dock ? nearPine.position : rooms.Anchor;
            if (!rooms.Indoors && !dock && Grove<=.15f) center=ear.position;
            var offset = new Vector3(Between(-3,3), Between(.4f,2.4f), Between(-3,3));
            // During the climb, place the existing tower detail one bend up.
            // Keep the original cadence, gain, danger exclusions and AI noise.
            if (tower && ear.gameObject.scene.name=="Act3" && ear.position.y is > 7 and < 25 &&
                cue is "ambience.stair.creak" or "ambience.chain" or "ambience.tower.tick")
            {
                Vector3 radial = new(ear.position.x,0,ear.position.z);
                center = ear.position - radial;
                offset = Quaternion.AngleAxis(38,Vector3.up) * radial + Vector3.up * 1.4f;
            }
            if(cue=="ambience.distant") offset*=2.6f;
            Cue(cue,center+offset,Between(.22f,.45f));
        }

        void Loop(string id, float gain, Vector3 position = default) => Audio.Loop(id, this, position, gain);
        static void Cue(string id, Vector3 position, float gain) => GameEvents.RaiseAudioCue(new(id, position, gain));
    }
}
