using System.Collections;
using UnityEngine;


namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class Boatman : MonoBehaviour
    {
        [SerializeField] private FirstPersonController player;
        [SerializeField] private SubtitleUI subtitles;
        [SerializeField] private Transform boat;
        [SerializeField] private Vector3 departureOffset = new(-5, 0, -35);
        [SerializeField] private float departureSeconds = 12f;
        [SerializeField, Min(5f)] float offshoreSeconds = 18f;
        bool beyondHorizon;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip line1Clip;
        [SerializeField] private AudioClip line2Clip;

        [SerializeField] private DialogueLine[] warnings =
        {
            new("Boatman", "Crane's missed three weeks of calls. Could be the set. Could be worse."),
            new("Boatman", "Light the lamp before dark. And if you hear singing—don't answer it."),
            new("Daniel", "When do you come back?"),
            new("Boatman", "Morning. If the light's on.")
        };

        [SerializeField] private bool finaleMode;
        [SerializeField] private Vector3 passengerPosition = new(0f, .75f, -.6f);
        [SerializeField, Min(1)] float loadingGrace = 18f;
        [SerializeField, Min(1)] float boardingVoiceRadius = 5f;
        private bool departed;
        CinematicView view;
        FerryVoyage voyage;
        DialogueLine speaking;
        bool skip => view && view.Skipped;
        internal bool IsPresenting { get; private set; }
        internal bool IsTalking => speaking != null && speaking.speaker == "Boatman";
        internal bool Warning => IsTalking && warnings.Length > 1 && speaking == warnings[1];

        private void Awake()
        {
            if (Time.timeScale <= 0f) Time.timeScale = 1.0f;
            if (!audioSource) audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            SpatialAudio.Route(audioSource,"Voice","World");
            audioSource.playOnAwake = false;

            if (!player) player = FindAnyObjectByType<FirstPersonController>();
            if (!subtitles) subtitles = FindAnyObjectByType<SubtitleUI>() ?? SubtitleUI.Instance;
            if (!boat)
            {
                var boatGo = GameObject.Find("Boat");
                if (boatGo) boat = boatGo.transform;
            }

            if (warnings != null && warnings.Length >= 2)
            {
                if (line1Clip) warnings[0].clip = line1Clip;
                if (line2Clip) warnings[1].clip = line2Clip;
            }
        }

        static readonly int FerryKeel=Shader.PropertyToID("_FerryKeel");

        static readonly int FerrySpeed = Shader.PropertyToID("_FerrySpeed");
        [SerializeField, Min(.1f)] float fullWakeSpeed = 2.2f;
        [SerializeField, Range(0,.24f)] float departureHeave = .14f;
        [SerializeField, Range(0,4)] float departureTilt = 1.9f;
        Material surface;
        Vector3 previousKeel;
        float wake;
        bool sampledKeel;

        void ResolveSea()
        {
            var water = GameObject.Find("Open Sea");
            if (water && water.TryGetComponent<Renderer>(out var renderer) &&
                renderer.sharedMaterial && renderer.sharedMaterial.HasProperty("_Shelter"))
                surface = renderer.sharedMaterial;
        }

        static readonly Unity.Profiling.ProfilerMarker costFerryWake=new("Keeper.FerryWake");
        void LateUpdate()
        {
            using var sample=costFerryWake.Auto();
            if(!boat || beyondHorizon) return;
            var bow=boat.forward;
            var at=boat.position;
            if (Time.deltaTime > 0)
            {
                Vector3 step = at - previousKeel;
                step.y = 0;
                float target = sampledKeel && step.sqrMagnitude < 4 ?
                    Mathf.Clamp01(step.magnitude/(Time.deltaTime*fullWakeSpeed)) : 0;
                wake = Mathf.Lerp(wake,target,1-Mathf.Exp(-Time.deltaTime*4));
                previousKeel = at;
                sampledKeel = true;
                Shader.SetGlobalFloat(FerrySpeed,wake);
            }
            Shader.SetGlobalVector(FerryKeel,new Vector4(at.x,at.z,bow.x,bow.z));
        }

        // The return shot is locked offshore. Only omit enclosed furnishings and
        // ironwork behind the stone shell. Keep glazing, walls and lantern optics.
        readonly System.Collections.Generic.List<MeshRenderer> enclosed = new();
        bool offshore;
        internal bool Returning => finaleMode;
        void CacheInterior()
        {
            foreach (string group in new[]{"Floor 1 Interior Pantry & Utility Furnishings",
                "Study Open Chamber Furnishings","Keeper Bedroom Quarters Furnishings","Upper Tower Spiral"})
            {
                var root=GameObject.Find(group);
                if (!root || root.scene != gameObject.scene) continue;
                foreach (var part in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (part.enabled && !part.forceRenderingOff && part.name!="Upper Tower Masonry Liner")
                        enclosed.Add(part);
                }
            }
        }
        private void OnDisable()
        {
            if (offshore)
            {
                foreach (var part in enclosed) if (part) part.forceRenderingOff=false;
                offshore=false;
            }
            sampledKeel = false;
            wake = 0;
            Shader.SetGlobalFloat(FerrySpeed,0);
            Shader.SetGlobalVector(FerryKeel,Vector4.zero);
            StopAllCoroutines();
            if (speaking != null && subtitles) subtitles.Skip(speaking);
            speaking = null;
            if (voyage && IsPresenting) voyage.Moor();
            IsPresenting = false;
            ReleasePlayerControls();
            FerryAudio(0f, 0f);
            GameEvents.RaiseBoatmanPresentationChanged(this, BoatmanPose.SeatedIdle);
        }

        private void OnDestroy()
        {
            ReleasePlayerControls();
        }

        internal bool ArrivalRestored { get; set; }

        private IEnumerator Start()
        {
            if (finaleMode) { CacheInterior(); yield break; }
            if (!ArrivalRestored && !TryGetComponent<ArrivalEcho>(out _)) gameObject.AddComponent<ArrivalEcho>();
            if (ArrivalRestored) { departed = true; RetireFerry(); yield break; }

            IsPresenting = true;
            view = player ? player.GetComponent<CinematicView>() : null;
            if (player) player.LockControls(this,lockLook:true);
            GameEvents.RaiseStorySignal("arrival");
            if (view && boat)
            {
                view.Begin(this);
                voyage = gameObject.AddComponent<FerryVoyage>();
                ResolveSea();
                voyage.Surface = surface;
                voyage.StartPassage(view,boat,GetComponent<BoatmanPresentation>()?.Face);
                float waitingUntil = Time.unscaledTime+loadingGrace;
                while (LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible && !skip &&
                    Time.unscaledTime<waitingUntil) yield return null;
                bool breathed = false;
                int next = 0;
                float[] cues = { .176f,.30f,.654f,.741f };
                while (view && view.OwnedBy(this) && voyage && boat && !skip && (voyage.Fraction < 1 || speaking != null))
                {
                    if (!breathed && voyage.Fraction >= .104f && SpatialAudio.Instance)
                    {
                        breathed = true;
                        var breath = Resources.Load<AudioClip>("Audio/BreathBoat");
                        if (breath) audioSource.PlayOneShot(breath, .29f);
                    }
                    if (speaking != null && (!subtitles || !subtitles.IsPending(speaking))) Silence();
                    if (speaking == null && warnings != null && next < warnings.Length && next < cues.Length && voyage.Fraction >= cues[next])
                    {
                        BeginLine(warnings[next],next==1);
                        next++;
                    }
                    voyage.Tick(speaking == null || voyage.Fraction < .875f, speaking?.speaker=="Daniel");
                    FerryAudio(.32f*voyage.Engine,.08f+.34f*voyage.Engine);
                    yield return null;
                }
                Silence();
                if (skip)
                {
                    view.Close(1);
                    yield return null;
                }
                if (voyage) voyage.Moor();
                if (view && view.OwnedBy(this)) view.Home();
            }
            else if (warnings != null) foreach (var line in warnings) yield return PlayDialogueLine(line);

            IsPresenting = false;
            ReleasePlayerControls();
            GameEvents.RaiseStorySignal("dock");
            if (boat) GameEvents.RaiseAudioCue(new("ferry.rope", boat.position, .52f));
            Depart();
        }

        void BeginLine(DialogueLine line, bool pointing)
        {
            if (line == null) return;
            speaking = line;
            Speak(line);
            if (IsTalking) GameEvents.RaiseBoatmanPresentationChanged(this,pointing ? BoatmanPose.Pointing : BoatmanPose.SeatedTalking);
        }

        void Silence()
        {
            if (speaking == null) return;
            if (subtitles && subtitles.IsPending(speaking)) subtitles.Skip(speaking);
            if (IsTalking) GameEvents.RaiseBoatmanPresentationChanged(this,BoatmanPose.SeatedIdle);
            speaking = null;
        }

        public IEnumerator PlayDialogueLine(DialogueLine line, bool pointDuringLine = false)
        {
            BeginLine(line,pointDuringLine);
            while (!skip && subtitles && subtitles.IsPending(line)) yield return null;
            Silence();
        }

        internal void Speak(DialogueLine line)
        {
            if (line.speaker == "Boatman") line.voiceEmitter = audioSource;
            GameEvents.RequestDialogue(line);
        }

        private void ReleasePlayerControls()
        {
            if (view) view.End(this);
            if (player) player.UnlockControls(this);
        }

        public void Depart()
        {
            if (departed) return;
            departed = true;
            if (!finaleMode && !ArrivalRestored) GameEvents.RaiseBoatmanPresentationChanged(this, BoatmanPose.Waving);
            StopCoroutine(nameof(MoveBoat));
            StartCoroutine(MoveBoat());
        }

        internal bool CanDepartInFinale => finaleMode && boat && !departed;

        [SerializeField,Min(.1f)] float boardSeconds=1.15f;
        [SerializeField,Min(0)] float gunwaleLift=.15f;
        internal IEnumerator DepartInFinale(DialogueLine line)
        {
            if (!CanDepartInFinale) yield break;
            departed = true;
            IsPresenting = true;
            view = player ? player.GetComponent<CinematicView>() : null;
            if (view) view.Begin(this,false,false);
            var radius = audioSource.minDistance;
            var blend = audioSource.spatialBlend;
            var filter = audioSource.GetComponent<AudioLowPassFilter>();
            bool filtered = filter && filter.enabled;
            // The boarding shot crosses the gunwale. Keep the same voice clock while
            // keeping the deck collider out of the direct dialogue path.
            float volume = audioSource.volume;
            audioSource.spatialBlend = 0;
            if (filter) filter.enabled = false;
            audioSource.minDistance = boardingVoiceRadius;
            try { yield return PlayDialogueLine(line); }
            finally
            {
                if (audioSource)
                {
                    audioSource.minDistance = radius;
                    audioSource.spatialBlend = blend;
                    audioSource.volume = volume;
                }
                if (filter) filter.enabled = filtered;
            }
            if (view && view.OwnedBy(this) && !view.Reduced && !skip)
            {
                var eye=view.Eye.transform;
                var from=eye.position;
                var startLook=eye.rotation;
                for(float t=0;t<boardSeconds && !skip;t+=Time.deltaTime)
                {
                    float u=CinematicView.Ease(t/boardSeconds);
                    var seat=boat.TransformPoint(new Vector3(.22f,1.37f,.73f));
                    eye.position=Vector3.Lerp(from,seat,u)+Vector3.up*(gunwaleLift*Mathf.Sin(Mathf.PI*u));
                    eye.rotation=Quaternion.Slerp(startLook,Quaternion.LookRotation(Vector3.up*11f-eye.position),u);
                    view.Pose(HandMoment.Reach,.42f*Mathf.Sin(Mathf.PI*u));
                    yield return null;
                }
                view.Pose(HandMoment.None,0);
            }
            if (view) yield return view.MoveLids(this,true,skip ? .08f : .23f);
            if (player && player.TryGetComponent<CharacterController>(out var capsule))
            {
                capsule.enabled = false;
                player.transform.SetParent(boat, false);
                player.transform.SetLocalPositionAndRotation(passengerPosition, Quaternion.identity);
            }
            if (audioSource && !audioSource.transform.IsChildOf(boat))
                audioSource.transform.SetParent(boat, true);
            offshore=true;
            foreach (var part in enclosed) if (part) part.forceRenderingOff=true;
            yield return MoveBoat();
            if (view)
            {
                view.Pose(HandMoment.None,0);
                view.Close(0);
                view.End(this);
            }
            IsPresenting = false;
        }

        private IEnumerator MoveBoat()
        {
            if (!boat) yield break;
            if (!surface) ResolveSea();
            Vector3 start = boat.position;
            Quaternion facingAtDock = boat.rotation;
            Vector3 direction = Vector3.ProjectOnPlane(departureOffset, Vector3.up);
            Quaternion outbound = direction.sqrMagnitude > .01f ? Quaternion.LookRotation(direction) : facingAtDock;
            float elapsed = 0;
            while (elapsed < departureSeconds && !(finaleMode && skip))
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / departureSeconds);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.13f, .52f, progress));
                float travel = finaleMode ? CinematicView.Ease(progress) : progress * progress;
                float free = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.34f,progress));
                if (finaleMode)
                    free *= (view && view.Reduced ? .14f : 1f) * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.83f,1,progress)));
                FerrySwell.Float(boat,Vector3.Lerp(start,start+departureOffset,travel),
                    Quaternion.Slerp(facingAtDock,outbound,turn),free,departureHeave,departureTilt,surface);
                if (finaleMode && view && view.OwnedBy(this))
                {
                    var eye = view.Eye.transform;
                    eye.position = boat.TransformPoint(new Vector3(.22f,1.37f,.73f));
                    eye.rotation = Quaternion.LookRotation(Vector3.up*11f-eye.position);
                    view.Close(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.59f,elapsed)));
                    view.Pose(HandMoment.Rest,.38f*(1-progress)*Mathf.InverseLerp(1.38f,2f,elapsed));
                }
                float release=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.80f,1,progress));
                FerryAudio(Mathf.Lerp(.23f,.43f,travel)*release, Mathf.Lerp(.31f,.51f,travel)*release);
                yield return null;
            }
            if (finaleMode) boat.SetPositionAndRotation(start + departureOffset, outbound);
            if (finaleMode && view && view.OwnedBy(this))
            {
                var eye = view.Eye.transform;
                eye.position = boat.TransformPoint(new Vector3(.22f,1.37f,.73f));
                eye.rotation = Quaternion.LookRotation(Vector3.up*11f-eye.position);
            }
            FerryAudio(0f, 0f);
            if (finaleMode) yield break;

            // Continue at the exit velocity of the dock manoeuvre.
            var velocity = 2f * departureOffset / Mathf.Max(.1f, departureSeconds);
            for (float t = 0; t < offshoreSeconds; t += Time.deltaTime)
            {
                FerrySwell.Float(boat,start+departureOffset+velocity*t,outbound,1,departureHeave,departureTilt,surface);
                yield return null;
            }
            RetireFerry();
        }

        void RetireFerry()
        {
            if (!boat || finaleMode) return;
            beyondHorizon = true;
            Shader.SetGlobalFloat(FerrySpeed,0);
            Shader.SetGlobalVector(FerryKeel, Vector4.zero);
            // ArrivalEcho on the seated actor still listens for Daniel's first steps.
            foreach (var part in boat.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = true;
            foreach (var hull in boat.GetComponentsInChildren<Collider>(true)) hull.enabled = false;
            foreach (var lantern in boat.GetComponentsInChildren<Light>(true)) lantern.enabled = false;
        }

        void FerryAudio(float engine, float hull)
        {
            var audio = SpatialAudio.Instance;
            if (!audio || !boat) return;
            audio.Loop("ferry.engine", this, boat.position, engine);
            audio.Loop("ferry.hull", this, boat.position, hull);
        }

    }
}
