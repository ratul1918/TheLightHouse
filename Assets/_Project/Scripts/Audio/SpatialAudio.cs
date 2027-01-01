using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    [DefaultExecutionOrder(100)]
    public sealed class SpatialAudio : MonoBehaviour
    {
        [SerializeField, Range(8, 32)] int voiceCap = 32;
        [SerializeField, Range(1, 12)] int reservedVoices = 8;
        [SerializeField, Min(.01f)] float loopFadeSpeed = 1.4f;
        [SerializeField] Vector2 allowedPeak = new(.015f, .99f);
        [SerializeField, Min(.1f)] float craneBreathRadius = 2.65f;
        [SerializeField, Min(.1f)] float shorelineBreathRadius = 6.5f;
        [SerializeField, Min(.1f)] float callRadius = 4f;
        [SerializeField, Min(.1f)] float exhaleSpacing = 2.65f;
        readonly Dictionary<string, AudioCue> cues = new(StringComparer.Ordinal);
        readonly Dictionary<string, AudioClip> clips = new(StringComparer.Ordinal);
        readonly List<Voice> voices = new();
        AudioMixState mix;
        AudioOcclusion occlusion;
        RoomAcousticsZone rooms;
        CampaignSoundscape soundscape;
        AudioListener listener;
        bool refresh = true, debug;
        static readonly HashSet<string> Calls = new(StringComparer.Ordinal) { "crane.spotted", "crane.boss.spotted", "crane.lunge", "crane.boss.lunge", "crane.inhale", "crane.boss.inhale" };
        public static SpatialAudio Instance { get; private set; }
        public Transform Listener => listener ? listener.transform : null;
        public RoomAcousticsZone Rooms => rooms;
        public bool HasWorldProfile(AudioSource source) => occlusion.IsTracked(source);
        internal float Grove => soundscape ? soundscape.Grove : 0;
        internal bool Wet => soundscape && soundscape.Wet;
        public int VoiceCap => voiceCap;
        internal string ActiveSnapshot => mix.Snapshot;
        public Vector2 AllowedPeak => allowedPeak;
        public bool HasClip(string id) => cues.TryGetValue(id, out var cue) && Clip(cue);

        sealed class Voice
        {
            public AudioSource source;
            public AudioCue cue;
            public Transform follow;
            public Vector3 offset;
            public UnityEngine.Object owner;
            public float gain, target;
            public float loadGraceUntil;
            public bool suspended;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Instance) return;
            var host = new GameObject("Spatial Audio");
            DontDestroyOnLoad(host);
            host.AddComponent<SpatialAudio>();
        }

        void Awake()
        {
            Instance = this;
            useGUILayout = false;
            mix = gameObject.AddComponent<AudioMixState>();
            occlusion = gameObject.AddComponent<AudioOcclusion>();
            var zone = new GameObject("Listener Room Reverb");
            zone.transform.SetParent(transform);
            rooms = zone.AddComponent<RoomAcousticsZone>();
            foreach (var cue in AudioCueCatalog.Load().entries) cues.Add(cue.id, cue);
            var bindings = Resources.Load<AudioCueBindings>("AudioCueBindings");
            if (bindings)
                foreach (var binding in bindings.entries)
                    if (binding.clip) clips[binding.id] = binding.clip;
            ReadTakes();
            soundscape = gameObject.AddComponent<CampaignSoundscape>();
            gameObject.AddComponent<MusicDirector>();
        }

        void OnEnable()
        {
            GameEvents.AudioCueRequested += Play;
            SceneManager.activeSceneChanged += ActiveSceneChanged;
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
        }

        void OnDisable()
        {
            GameEvents.AudioCueRequested -= Play;
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            if (Instance == this) Instance = null;
        }

        void ActiveSceneChanged(Scene previous, Scene next)
        {
            refresh = true;
            lastContact.Clear();
            nextExhale = 0;
            stoneSteps = 0;
            foreach (var voice in voices)
            {
                if(voice.suspended){voice.source.Stop();voice.suspended=false;voice.owner=null;}
                if (voice.source.loop) voice.target = 0;
                else if (voice.source.spatialBlend > 0 || voice.cue?.id is "movement.breath" or "movement.hold") voice.source.Stop();
            }
        }
        void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            refresh = true;
            // The dock handoff starts these beds together on the first free frame.
            // Resolve their audio data here without starting any voices.
            if (scene.name == "Act1")
            {
                WarmCue("ambience.sea");
                WarmCue("ambience.shore");
                WarmCue("ambience.wind");
                WarmCue("ferry.rope");
                // Both incidental timers elapse during the voyage. Their first
                // eligible frame is the dock. Do not advance the random sequence.
                WarmCue("ambience.hull");
                WarmCue("ambience.rigging");
                WarmCue("ambience.gullA");
                WarmCue("ambience.gullB");
            }
            if (warming != null) StopCoroutine(warming);
            warming = SaveSystem.IsAct(scene.name) ? StartCoroutine(WarmVoices()) : null;
            if (scene.name is not ("Act3" or "Act5")) return;
            WarmCue("device.crank.gear");
            WarmCue("device.crank.chain");
            WarmCue("device.ratchet");
            if (scene.name == "Act5")
            {
                WarmCue("door.slam");
                WarmCue("music.A5-B03");
            }
        }

        // Breaths and drowned voices are looked up by take. Bring them in behind the chapter
        // cover, one at a time, so the first one heard does not read from disk mid-frame.
        static readonly string[] Takes = { "BreathStill", "BreathWalk", "BreathTense", "REACT_DAN_HOLD_BREATH",
            "BreathCrane", "BreathDeep", "BreathBoat", "Brine1", "Brine2", "Brine3" };
        Coroutine warming;
        System.Collections.IEnumerator WarmVoices()
        {
            foreach (string take in Takes)
            {
                if (!clips.TryGetValue(take, out var clip) || !clip)
                {
                    var request = Resources.LoadAsync<AudioClip>("Audio/" + take);
                    yield return request;
                    clip = request.asset as AudioClip;
                    if (!clip) continue;
                    clips[take] = clip;
                }
                if (clip.loadType != AudioClipLoadType.Streaming && clip.loadState == AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
                yield return null;
            }
            foreach (var bank in others.Values)
                foreach (string take in bank)
                {
                    if (clips.TryGetValue(take, out var held) && held) continue;
                    var request = Resources.LoadAsync<AudioClip>("Audio/Takes/" + take);
                    yield return request;
                    if (request.asset is AudioClip clip) clips[take] = clip;
                    yield return null;
                }
            warming = null;
        }

        // Further performances of the same cue, listed in Resources/Audio/TakeIndex. The name is the cue id and a
        // letter. A "w" before the letter marks words. They stay rare, because a sentence heard twice is a recording.
        [SerializeField, Min(0)] float wordSpacing = 50f;
        readonly Dictionary<string, List<string>> others = new(StringComparer.Ordinal);
        readonly Dictionary<string, int> lastTake = new(StringComparer.Ordinal);
        float nextWords;
        void ReadTakes()
        {
            var index = Resources.Load<TextAsset>("Audio/TakeIndex");
            if (!index) return;
            foreach (string line in index.text.Split('\n'))
            {
                string take = line.Trim();
                int cut = take.LastIndexOf('.');
                if (cut < 1) continue;
                string cue = take[..cut];
                if (!cues.ContainsKey(cue)) continue;
                if (!others.TryGetValue(cue, out var bank)) others[cue] = bank = new();
                bank.Add(take);
            }
        }

        AudioClip Take(AudioCue cue)
        {
            if (!others.TryGetValue(cue.id, out var bank)) return Clip(cue);
            lastTake.TryGetValue(cue.id, out int last);
            int pick = takes.Next(bank.Count);
            if (pick >= last) pick++;
            bool words = pick > 0 && bank[pick - 1][^2] == 'w';
            if (words && Time.unscaledTime < nextWords) pick = 0;
            else if (words) nextWords = Time.unscaledTime + wordSpacing;
            lastTake[cue.id] = pick;
            if (pick == 0) return Clip(cue);
            string name = bank[pick - 1];
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>("Audio/Takes/" + name);
            return clip ? clip : Clip(cue);
        }

        void WarmCue(string id)
        {
            if (!cues.TryGetValue(id, out var cue)) return;
            var clip = Clip(cue);
            if (clip && clip.loadType != AudioClipLoadType.Streaming &&
                clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }
        void SceneUnloaded(Scene scene) => refresh = true;

        AudioClip Clip(AudioCue cue)
        {
            if (clips.TryGetValue(cue.id, out var clip)) return clip;
            clip = string.IsNullOrEmpty(cue.fallback) ? null : Resources.Load<AudioClip>(cue.fallback);
            clips[cue.id] = clip;
            return clip;
        }

        public static void Route(AudioSource source, string bus, string profile, bool crane = false)
        {
            if (!source) return;
            AudioSourceProfile.Resolve(profile).Apply(source);
            if (!Instance) return;
            source.outputAudioMixerGroup = Instance.mix.Group(bus);
            Instance.occlusion.Track(source, crane);
        }

        static readonly string[] Brine = { null, "Brine1", "Brine2", "Brine3" };
        [SerializeField, Min(1)] float localHearingRange = 32f;
        [SerializeField, Min(.01f)] float transientSpacing = .13f;
        [SerializeField, Min(.01f)] float bedFade = .18f;
        readonly Dictionary<string,float> lastContact = new(StringComparer.Ordinal);
        readonly System.Random takes = new();
        static readonly string[] CraneSteps = { "crane.drag", "crane.tread", "crane.scuff" };
        static readonly string[] WetSteps = { "drowned.shuffle", "drowned.step2", "drowned.step3" };
        static readonly string[] Wade = { "drowned.wade1", "drowned.wade2", "drowned.wade3" };
        int craneStep, wetStep, wadeStep, stoneSteps;
        int brineIndex;
        float nextExhale;

        public void Play(AudioCueEvent request)
        {
            string id = request.Id;
            if (id is "ui.hover" or "ui.toast" or "ui.checkpoint") return;
            if (!cues.TryGetValue(id, out var cue)) return;
            if (cue.profile != "Screen" && Listener && cue.profile != "Slam" &&
                (request.Position-Listener.position).sqrMagnitude > localHearingRange*localHearingRange &&
                !cue.protectedClip) return;
            float gap = id switch
            {
                "movement.cloth" => transientSpacing * 3f,
                "crane.drip" => transientSpacing * 13f,
                "drowned.shuffle" or "drowned.wade1" => transientSpacing * 1.8f,
                "drowned.break" or "drowned.retreat" => .76f,
                "door.open" or "door.close" or "door.slam" or "door.latch" => .08f,
                "device.dial" or "device.lock.wheel" or "device.ratchet" or "ui.click" => transientSpacing,
                "ui.page" or "item.page.pickup" => .32f,
                "device.radio" => .08f,
                _ => 0
            };
            if (gap > 0)
            {
                if (lastContact.TryGetValue(id, out var last) && Time.unscaledTime-last < gap) return;
                lastContact[id] = Time.unscaledTime;
            }
            // Mix scuffs here. The published gait and gain must continue to describe
            // Daniel's actual stride and the radius heard by AI.
            if (id is "footstep.stone.walk.01" or "footstep.stone.walk.02" or
                "footstep.stone.sprint.01" or "footstep.stone.sprint.02" or
                "footstep.stone.crouch.01" or "footstep.stone.crouch.02")
            {
                bool walking = id is "footstep.stone.walk.01" or "footstep.stone.walk.02";
                bool brush = walking && (++stoneSteps % 5 is 2 or 4);
                string take = id;
                if (brush)
                {
                    string soft = id == "footstep.stone.walk.01" ? "footstep.stone.crouch.01" : "footstep.stone.crouch.02";
                    if (HasClip(soft)) take = soft;
                }
                request = new(take, request.Position, request.Gain * (brush ? .72f : .89f), request.Pitch);
            }
            string sample = id switch
            {
                "crane.drag" => CraneSteps[craneStep = (craneStep + takes.Next(1,3)) % 3],
                "drowned.shuffle" => WetSteps[wetStep = (wetStep + takes.Next(1,3)) % 3],
                "drowned.wade1" => Wade[wadeStep = (wadeStep + takes.Next(1,3)) % 3],
                _ => id
            };
            if (sample != id || gap > 0)
                request = new(sample,request.Position,request.Gain,request.Pitch * (.965f + .07f*(float)takes.NextDouble()));
            if (id != "drowned.exhale") { PlaySample(request, null); return; }
            if (Time.time < nextExhale) return;
            nextExhale = Time.time + exhaleSpacing;
            PlaySample(request, Brine[brineIndex++ % Brine.Length]);
        }

        internal float Vocal(string cueId, string variant, Vector3 at, float volume, Transform actor = null, float pitch = 1) =>
            PlaySample(new AudioCueEvent(cueId, at, volume, pitch), variant, actor);

        float PlaySample(AudioCueEvent request, string variant, Transform actor = null)
        {
            if (!cues.TryGetValue(request.Id, out var cue)) return 0;
            AudioClip clip = null;
            if (variant != null && !clips.TryGetValue(variant, out clip))
                clips[variant] = clip = Resources.Load<AudioClip>("Audio/" + variant);
            if (!clip) clip = Take(cue);
            if (!clip) return 0;
            var voice = Acquire(cue, clip, request.Position);
            if (voice == null) return 0;
            if (actor)
            {
                voice.follow = actor;
                voice.offset = request.Position - actor.position;
            }
            if (request.Id is "crane.breath" or "crane.boss.breath")
                voice.source.minDistance = craneBreathRadius;
            if (request.Id == "drowned.exhale" || request.Id.StartsWith("drowned.moan", StringComparison.Ordinal))
                voice.source.minDistance = shorelineBreathRadius;
            // A shout carries. These are the warnings Daniel has to act on.
            else if (Calls.Contains(request.Id) || request.Id.StartsWith("drowned.warn", StringComparison.Ordinal))
                voice.source.minDistance = callRadius;
            voice.gain = voice.target = Mathf.Clamp01(request.Gain);
            voice.source.volume = Gain(voice);
            voice.source.pitch = Mathf.Clamp(request.Pitch, .1f, 3f);
            if(request.Id=="movement.breath")voice.source.pitch*=.983f+.034f*(float)takes.NextDouble();
            voice.source.Play();
            return clip.length / voice.source.pitch;
        }

        public void Loop(string id, UnityEngine.Object owner, Vector3 position, float gain, float pitch = 1f)
        {
            Voice voice = null;
            foreach (var candidate in voices)
            {
                if (candidate.owner != owner || candidate.cue?.id != id) continue;
                voice = candidate;
                break;
            }
            if (voice == null)
            {
                if (gain <= 0f || !cues.TryGetValue(id, out var cue)) return;
                var clip = Clip(cue);
                if (!clip) return;
                voice = Acquire(cue, clip, position);
                if (voice == null) return;
                voice.owner = owner;
                voice.gain = 0f;
                voice.source.volume = 0f;
                voice.source.loop = true;
                voice.source.Play();
            }
            voice.target = Mathf.Clamp01(gain);
            voice.source.transform.position = position;
            voice.source.pitch = Mathf.Clamp(pitch, .1f, 3f);
        }

        /// <summary>Drops a bed within a breath instead of over its usual fade.</summary>
        internal void Cut(string id, UnityEngine.Object owner)
        {
            foreach (var voice in voices)
                if (voice.owner == owner && voice.cue?.id == id) voice.gain = Mathf.Min(voice.gain, .04f);
        }

        internal void StopLoop(string id, UnityEngine.Object owner)
        {
            foreach (var voice in voices)
            {
                if (voice.owner != owner || voice.cue?.id != id) continue;
                voice.source.Stop();
                voice.owner = null;
                voice.target = voice.gain = 0f;
                return;
            }
        }

        Voice Acquire(AudioCue cue, AudioClip clip, Vector3 position)
        {
            Voice voice = null;
            int busy = 0;
            foreach (var candidate in voices)
            {
                if (!candidate.suspended && !candidate.source.isPlaying && !candidate.owner && Time.unscaledTime >= candidate.loadGraceUntil)
                    voice ??= candidate;
                else busy++;
            }
            bool background = cue.bus is "Ambience" or "Music";
            if (background && busy >= Mathf.Max(1, voiceCap - reservedVoices)) return null;
            if (voice == null)
            {
                // A full mix may drop a drip or a gust. It never drops the man himself.
                bool his = cue.id.StartsWith("daniel.", StringComparison.Ordinal) || cue.id.StartsWith("death.", StringComparison.Ordinal);
                if (voices.Count >= voiceCap + (his ? 3 : 0)) return null;
                var child = new GameObject("Audio Voice");
                child.transform.SetParent(transform);
                voice = new Voice { source = child.AddComponent<AudioSource>() };
                voices.Add(voice);
            }
            voice.cue = cue;
            voice.follow = null;
            voice.owner = null;
            voice.source.playOnAwake = false;
            voice.source.loop = false;
            voice.source.clip = clip;
            voice.loadGraceUntil = Time.unscaledTime + (clip.loadState == AudioDataLoadState.Loaded ? 0f : .25f);
            voice.source.transform.position = position;
            voice.source.reverbZoneMix = cue.profile == "Screen" ? 0f : 1f;
            bool worldBed = cue.profile == "Screen" && cue.bus == "Ambience";
            if (worldBed && !voice.source.TryGetComponent<AudioLowPassFilter>(out _))
                voice.source.gameObject.AddComponent<AudioLowPassFilter>();
            if (voice.source.TryGetComponent<AudioLowPassFilter>(out var filter))
                filter.enabled = cue.profile != "Screen" || worldBed;
            bool threat = cue.id.StartsWith("crane.",StringComparison.Ordinal) ||
                cue.id.StartsWith("drowned.",StringComparison.Ordinal);
            voice.source.priority = threat ? 50 : cue.bus switch
            {
                "Music" => 204, "Ambience" => 162, "UI" => 125, _ => 89
            };
            string bus = cue.id switch
            {
                "movement.breath" or "movement.heart" when mix.HasGroup("Body") => "Body",
                _ when cue.id.StartsWith("crane.") && cue.bus == "Voice" && mix.HasGroup("Thomas Crane") => "Thomas Crane",
                _ when cue.id.StartsWith("drowned.") && cue.bus == "Voice" && mix.HasGroup("The Drowned") => "The Drowned",
                _ => cue.bus
            };
            Route(voice.source, bus, cue.profile, cue.id.StartsWith("crane.", StringComparison.Ordinal));
            return voice;
        }

        float Gain(Voice voice)
        {
            string id = voice.cue.id;
            if (voice.cue.bus == "UI" && !mix.HasGroup("UI"))
            {
                var settings = GameSettingsManager.Instance;
                return voice.gain * (settings ? settings.CurrentOptions.uiVolume : 1f);
            }
            if(id=="movement.breath" && soundscape) return voice.gain*soundscape.BreathMix;
            if (id is "movement.breath" or "movement.heart")
                return voice.gain;
            if (voice.cue.bus is "UI" or "Voice") return voice.gain;
            float gain = voice.gain * mix.WorldGain;
            if (GameSettingsManager.ActiveAudioOptions.nightListening && voice.cue.bus == "SFX")
                gain /= 1f + gain * .55f;
            return gain;
        }

        void Update()
        {
            if (refresh || (!listener && Time.frameCount % 60 == 0))
            {
                refresh = false;
                var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
                listener = Array.Find(listeners, candidate => candidate.isActiveAndEnabled &&
                    candidate.gameObject.scene == SceneManager.GetActiveScene())
                    ?? Array.Find(listeners, candidate => candidate.isActiveAndEnabled);
                occlusion.SetListener(Listener);
                var doors = FindObjectsByType<Door>();
                var frontDoor = Array.Find(doors, door => door.DoorId == "tower-front-door" &&
                    listener && door.gameObject.scene == listener.gameObject.scene);
                rooms.Bind(Listener, FindObjectsByType<RoomTrigger>(), frontDoor ? frontDoor.transform : null);
                var renderers = FindObjectsByType<Renderer>();
                var trees = Array.FindAll(renderers, r => r.name == "Pine needle crown");
                soundscape.BindPines(Array.ConvertAll(trees, r => r.transform));
                var windows = Array.FindAll(renderers, renderer =>
                    renderer.name.Contains("Window Glass", StringComparison.OrdinalIgnoreCase) ||
                    renderer.name.Contains("Window Pane", StringComparison.OrdinalIgnoreCase));
                soundscape.BindWindows(Array.ConvertAll(windows, renderer => renderer.transform));
                int waterLayer = LayerMask.NameToLayer("Water");
                foreach (var volume in FindObjectsByType<Collider>())
                {
                    if (volume.isTrigger && (volume.gameObject.layer == waterLayer || volume.CompareTag("Water")) &&
                        !volume.TryGetComponent<AudioSubmersionZone>(out _))
                        volume.gameObject.AddComponent<AudioSubmersionZone>();
                }
                soundscape.BindShoreline(FindObjectsByType<DrownedFigure>());
                foreach (var source in FindObjectsByType<AudioSource>())
                {
                    if (!source.outputAudioMixerGroup) source.outputAudioMixerGroup = mix.Group("SFX");
                    if (source.spatialBlend <= 0f || occlusion.IsTracked(source)) continue;
                    AudioSourceProfile.Resolve("World").Apply(source);
                    occlusion.Track(source, false);
                }
            }

            occlusion.MixCutoff = mix.WorldCutoff;
            foreach (var voice in voices)
            {
                // Do not recycle a paused transient, or advance a crank or wet
                // step while its visible owner is frozen. UI has its own bus.
                if (Time.timeScale<=0 && voice.cue?.bus!="UI")
                {
                    if (!voice.suspended && voice.source.isPlaying)
                    { voice.source.Pause(); voice.suspended=true; }
                    continue;
                }
                if(voice.suspended){voice.suspended=false;voice.source.UnPause();}
                if (!voice.source.isPlaying && Time.unscaledTime >= voice.loadGraceUntil)
                {
                    voice.owner = null;
                    continue;
                }
                if (voice.follow)
                {
                    voice.source.transform.position = voice.follow.position + voice.offset;
                    if(voice.cue.id=="drowned.exhale" && (!voice.follow.gameObject.activeInHierarchy ||
                        voice.source.transform.position.y<-.55f))
                    { voice.source.Stop(); continue; }
                }
                if (voice.source.loop)
                {
                    if (!voice.owner || (voice.owner is Behaviour behaviour && !behaviour.isActiveAndEnabled))
                        voice.target = 0f;
                    float fade = voice.cue.bus is "Ambience" or "Music" ? bedFade : loopFadeSpeed;
                    voice.gain = Mathf.MoveTowards(voice.gain, voice.target, fade * Time.unscaledDeltaTime);
                    if (voice.gain <= 0f && voice.target <= 0f) { voice.source.Stop(); voice.owner = null; continue; }
                }
                voice.source.volume = Gain(voice);
                if (voice.cue.profile == "Screen" && voice.cue.bus == "Ambience" &&
                    voice.source.TryGetComponent<AudioLowPassFilter>(out var filter))
                    filter.cutoffFrequency = Mathf.Min(mix.WorldCutoff,
                        rooms.Indoors && voice.cue.id is "ambience.wind" or "ambience.sea" ? 1650f : 22000f);
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f5Key.wasPressedThisFrame) debug = !debug;
        }

        void OnGUI()
        {
            if (!debug) return;
            AudioSource loudest = null;
            float gain = -1f;
            int count = 0;
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (!source.isPlaying) continue;
                count++;
                float audible = source.volume;
                if (listener && source.spatialBlend > 0f)
                    audible *= Mathf.Min(1f, source.minDistance /
                        Mathf.Max(.01f, Vector3.Distance(listener.transform.position, source.transform.position)));
                if (audible > gain) { gain = audible; loudest = source; }
            }
            GUI.Box(new Rect(20, 20, 360, 130), $"Active audio sources: {count} / {voiceCap}\n" +
                $"Loudest: {(loudest ? loudest.clip ? loudest.clip.name : loudest.name : "—")}\n" +
                $"Listener room / reverb: {rooms.Room}\nNearest 3D transmission: {occlusion.NearestGain:P0}\n" +
                $"Mix: {mix.Snapshot}");
        }
    }
}
