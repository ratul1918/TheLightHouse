using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [DefaultExecutionOrder(150)]
    public sealed class ShorelineEnding : MonoBehaviour
    {
        [SerializeField] private FinaleSettings settings;
        [SerializeField] private LullabyAsset lullaby;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform crane;
        [SerializeField] private Transform waterPose;
        [SerializeField] private Transform beam;
        [SerializeField] private AudioSource craneAudioSource;
        [SerializeField] private AudioClip farewellClip;

        [SerializeField, Min(1)] float shorelineVoiceRadius = 6f;
        [SerializeField, Range(0,1)] float shorelineVoiceLevel = .86f;
        float previousRadius, previousVolume;
        private bool available;
        private bool played, staged;
        [SerializeField, Range(.1f,.8f)] float kneelPortion = .47f;
        [SerializeField] Vector3 conversationOffset = new(-6.08f, 0, 2.3f);
        [SerializeField] Vector3 wadeOffset = new(-10.75f, 0, -2.65f);
        [SerializeField, Min(.3f)] float pace = 1.08f;
        [SerializeField, Range(.3f, .75f)] float stepLength = .64f;
        [SerializeField, Range(.3f, .75f)] float turnStepSeconds = .43f;
        [SerializeField, Range(.07f, .19f)] float stance = .117f;
        [SerializeField, Range(.05f, .18f)] float strideClearance = .105f;
        [SerializeField, Min(.1f)] float trackingSeconds = .24f;
        [SerializeField, Min(0)] float linePause = .32f;
        [SerializeField, Min(0)] float lastGlance = 1.65f;
        [SerializeField, Range(0, .22f)] float focusFraction = .12f;
        [SerializeField,Range(.5f,3)] float westClearance=1.85f;
        [SerializeField,Range(0,.25f)] float portraitPush=.17f;
        [SerializeField,Range(0,16)] float goodbyeNod=8;
        float originalFov, framed, nod, portrait, seaGlance, relax;
        [SerializeField, Min(.7f)] float standingFocus = 1.09f;
        ShoreStride stride;
        float attention, aimHeight;
        Vector3 focus, focusVelocity;
        [SerializeField, Min(0f)] float waterMaskRadius = 1.6f;
        [SerializeField, Min(0f)] float seatedViewHeight = .82f;
        [SerializeField] Vector3 coatContactFromChest = new(-.055f, -.025f, .125f);
        [SerializeField, Min(0f)] float maximumHandCorrection = .16f;
        private static readonly int WaterMask = Shader.PropertyToID("_FarewellSubmersion");
        private Transform chest, rightUpperArm, rightForearm, rightHand, rightKnuckle;
        private float handContactWeight;
        Transform restingWrist, restingIndex, restingMiddle;
        float releaseGrip;
        private DoorwayBlock doorway;
        internal bool IsPresenting { get; private set; }

        [SerializeField, Min(0)] float quietSeconds = 1.65f;
        [SerializeField, Range(0,2.5f)] float hesitationSeconds = 1.45f;
        CinematicView story;
        DialogueLine daniel, hum, farewellLine;
        bool SkipRequested() => story && story.Skipped;

        private void Awake()
        {
            doorway = FindAnyObjectByType<DoorwayBlock>();
            if (crane && !craneAudioSource)
            {
                craneAudioSource = crane.GetComponent<AudioSource>() ?? crane.gameObject.AddComponent<AudioSource>();
                craneAudioSource.spatialBlend = 1.0f; // 3D spatial on Crane
                craneAudioSource.minDistance = 2.0f;
                craneAudioSource.maxDistance = 25.0f;
                craneAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
                craneAudioSource.playOnAwake = false;
            }

            SpatialAudio.Route(craneAudioSource,"Voice","Shanty",true);
            if (!farewellClip) farewellClip = LoadAudio("Voice_Crane_ShorelineFarewell.wav");

            if (lullaby)
            {
                lullaby.finalLine = "Time for us to leave her...";
                if (farewellClip) lullaby.finalLineClip = farewellClip;
            }
        }

        private void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.PlayerDeath += Interrupt;
            GameEvents.PlayerRespawned += Interrupt;
        }
        void Interrupt()
        {
            if (!IsPresenting) return;
            StopAllCoroutines();
            stride?.Release();
            stride = null;
            ClearVoice();
            Shader.SetGlobalVector(WaterMask,Vector4.zero);
            played = IsPresenting = staged = false;
            ReleaseControls();
        }

        void ClearVoice()
        {
            if (!SubtitleUI.Instance) return;
            if (daniel!=null) SubtitleUI.Instance.Skip(daniel);
            if (hum!=null) SubtitleUI.Instance.Skip(hum);
            if (farewellLine!=null) SubtitleUI.Instance.Skip(farewellLine);
        }
        private void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.PlayerDeath -= Interrupt;
            GameEvents.PlayerRespawned -= Interrupt;
            Interrupt();
        }

        private void ReleaseControls()
        {
            if (craneAudioSource && previousRadius > 0)
            {
                craneAudioSource.volume = previousVolume;
                craneAudioSource.minDistance = previousRadius;
                previousRadius = 0;
            }
            if (dawn) Destroy(dawn.gameObject);
            dawn = null;
            Cut(Shot.Daniel);
            Clear(false);
            if (story && story.Eye && originalFov > 0) story.Eye.fieldOfView = originalFov;
            if (story) story.End(this);
            if (!player) return;
            player.UnlockControls(this);
            player.ReleasePeek();
        }

        private void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A5-B04") available = true;
        }

        internal void RestoreAvailability(bool completed = false)
        {
            available = !completed;
            played = completed;
        }

        private void OnTriggerStay(Collider other)
        {
            if (available && !played && (!doorway || !doorway.IsBlocking) && other.GetComponent<FirstPersonController>())
            {
                StartCoroutine(Sequence());
            }
        }

        private IEnumerator Sequence()
        {
            played = IsPresenting = true;

            if (player)
            {
                story = player.GetComponent<CinematicView>();
                if (story) story.Begin(this,false);
                player.LockControls(this, timed: true);
                if(story) yield return story.MoveLids(this,true,.16f);
                player.SetPeekLimits(settings ? settings.shorelineLookYaw : 30f, settings ? settings.shorelineLookPitch : 15f);
                if(doorway) doorway.ReleaseForShore();
                if (KeeperChoice.CraneGone) FrameSea(); else FrameFarewell();
                staged=true;
                home = story && story.Eye ? story.Eye.transform.localPosition : Vector3.zero;
                Clear(true);
                if(story)
                {
                    yield return null;
                    yield return story.MoveLids(this,false,.36f);
                }
            }

            if (craneAudioSource)
            {
                previousRadius = craneAudioSource.minDistance;
                previousVolume = craneAudioSource.volume;
                craneAudioSource.minDistance = shorelineVoiceRadius;
                craneAudioSource.volume = shorelineVoiceLevel;
            }
            bool skipped = SkipRequested();
            if (!skipped && KeeperChoice.CraneGone)
            {
                yield return Alone();
                skipped = SkipRequested();
            }
            else if (!skipped)
            {
                daniel = new DialogueLine("Daniel", "You kept me from the water.");
                hum = new DialogueLine("Thomas Crane", "(Crane hums, steady now)") { voiceEmitter = craneAudioSource };
                var clip = lullaby && lullaby.finalLineClip ? lullaby.finalLineClip : farewellClip;
                farewellLine = new DialogueLine("Thomas Crane", lullaby && !string.IsNullOrEmpty(lullaby.finalLine)
                    ? lullaby.finalLine : "Time for us to leave her...")
                {
                    clip = clip, voiceEmitter = craneAudioSource, duration = clip ? clip.length : 5f
                };
                foreach (var line in new[] { daniel, hum, farewellLine })
                {
                    if (SkipRequested()) break;
                    Cut(line == hum ? Shot.Beside : Shot.Daniel);
                    GameEvents.RequestDialogue(line);
                    nod=0;
                    float began=Time.time;
                    do
                    {
                        float u=Mathf.Clamp01((Time.time-began)/Mathf.Max(.1f,line.duration));
                        // Break eye contact briefly while forming the last phrase.
                        if(line==farewellLine)
                        {
                            releaseGrip=Mathf.Sin(Mathf.PI*u);
                            relax=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,.94f,u));
                            nod=.52f*Mathf.SmoothStep(0,1,u/.19f)*(1-Mathf.SmoothStep(0,1,(u-.26f)/.25f));
                        }
                        if(line==hum)
                        {
                            float at=SubtitleUI.Instance ? SubtitleUI.Instance.PerformanceSeconds : Time.time-began;
                            float release=Mathf.SmoothStep(0,1,at/.92f);
                            nod=release*(1-Mathf.SmoothStep(0,1,(at-3.6f)/1.77f))*(.55f+.19f*Mathf.Sin(at*2.12f));
                            seaGlance=.65f*Mathf.SmoothStep(0,1,(at-1.33f)/1.61f)*(1-Mathf.SmoothStep(0,1,(at-3.13f)/1.4f));
                        }
                        else seaGlance=0;
                        yield return null;
                    }
                    while (!SkipRequested() && SubtitleUI.Instance && SubtitleUI.Instance.IsPending(line));
                    if (line != farewellLine) yield return Pause(linePause+(line==hum?.24f:0));
                }
                releaseGrip=0;
                seaGlance=0;
                nod=0;
                yield return Pause(hesitationSeconds*.42f);
                float beat=hesitationSeconds*.58f;
                for(float t=0;t<beat && !SkipRequested();t+=Time.deltaTime)
                {
                    // Hold the last glance for a fraction of the existing beat.
                    float u=t/beat;
                    nod=Mathf.SmoothStep(0,1,u/.44f)*(1-Mathf.SmoothStep(0,1,(u-.62f)/.38f));
                    yield return null;
                }
                nod=0;
                if (stride != null && !SkipRequested())
                {
                    attention = 0;
                    stride.BeginWalk();
                    float walked = 0;
                    float lookTime = 0;
                    while (!stride.AtRest && !SkipRequested())
                    {
                        stride.Advance(Time.deltaTime);
                        if (stride.LookingBack || lookTime > 0) lookTime += Time.deltaTime;
                        walked += Time.deltaTime;
                        // From the sea he is a man walking away from his own lighthouse. The last look is Daniel's.
                        Cut(walked > 1.1f && lookTime <= 0 && !stride.AtRest ? Shot.Sea : Shot.Daniel);
                        attention = lookTime>0 ? Mathf.SmoothStep(0,1,lookTime/.33f)*
                            (1-Mathf.SmoothStep(0,1,(lookTime-lastGlance+.35f)/.35f)) : 0;
                        yield return null;
                    }
                    Cut(Shot.Daniel);
                    if (!SkipRequested())
                    {
                        attention = 0;
                        yield return Pause(.68f);
                        if (!SkipRequested()) GameEvents.RaiseCraneAnimationRequested(crane, CraneAnimationCue.Farewell);
                    }
                    float duration = settings ? Mathf.Max(5, settings.shorelineSequenceDuration) : 9f;
                    for (float t = 0; t <= duration && !SkipRequested(); t += Time.deltaTime)
                    {
                        float u = t / duration;
                        float settle = CinematicView.Ease(u / kneelPortion);
                        float down = CinematicView.Ease(Mathf.InverseLerp(kneelPortion, .94f, u));
                        stride.Kneeling(settle, down);
                        handContactWeight = settle * (1 - down);
                        float reach=CinematicView.Ease(Mathf.InverseLerp(.03f,.31f,u))*
                            (1-CinematicView.Ease(Mathf.InverseLerp(.42f,.78f,u)));
                        reach*=1-.084f*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.18f,.36f,u));
                        story?.Pose(HandMoment.Reach,reach);
                        aimHeight = Mathf.Lerp(standingFocus, seatedViewHeight, settle);
                        Shader.SetGlobalVector(WaterMask, new(crane.position.x, crane.position.z, waterMaskRadius, settle));
                        if (beam) beam.Rotate(Vector3.up, (settings ? settings.finalBeamSweepDegrees : 360f) * Time.deltaTime / duration);
                        yield return null;
                    }
                }
                skipped = SkipRequested();
            }
            if (skipped)
            {
                ClearVoice();
                if (story) yield return story.MoveLids(this, true, .09f);
            }
            staged = false;
            Cut(Shot.Daniel);
            stride?.Release();
            stride = null;
            if (crane) crane.gameObject.SetActive(false);
            Shader.SetGlobalVector(WaterMask, Vector4.zero);
            if (skipped && story) yield return story.MoveLids(this, false, .24f);
            if (!skipped) yield return Pause(quietSeconds);
            IsPresenting = false;
            ReleaseControls();
            GameEvents.RaiseStorySignal("last-line");
        }

        void FrameSea()
        {
            attention = 1;
            originalFov = story && story.Eye ? story.Eye.fieldOfView : 0;
            framed = portrait = nod = relax = 0;
            focus = Sea;
            player.FramePeek(focus);
        }

        Vector3 Sea => (TryGetComponent<Collider>(out var shore) ? shore.bounds.center : transform.position) + conversationOffset + wadeOffset * 1.5f + Vector3.up * .8f;

        // Nobody is standing in the shallows. The tune comes from further out than a man could stand.
        IEnumerator Alone()
        {
            bool chose = KeeperChoice.Result == KeeperChoice.Fate.CraneChose;
            var out_ = new GameObject("Lullaby from the water") { transform = { position = Sea } };
            var voice = out_.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1;
            voice.minDistance = 9;
            voice.maxDistance = 60;
            voice.volume = .8f;
            SpatialAudio.Route(voice, "Voice", "Shanty", true);
            if (!out_.TryGetComponent<AudioLowPassFilter>(out var far)) far = out_.AddComponent<AudioLowPassFilter>();
            if (far) far.cutoffFrequency = 2100;
            var clip = lullaby && lullaby.finalLineClip ? lullaby.finalLineClip : farewellClip;
            daniel = new DialogueLine("Daniel", chose ? "You went in so I would not have to say it." : "I kept the door. You kept the yard.") { duration = 3.8f };
            hum = new DialogueLine("", "(the lullaby, from somewhere out on the water)") { voiceEmitter = voice, duration = 3.6f, always = true };
            farewellLine = new DialogueLine("", "“" + (lullaby && !string.IsNullOrEmpty(lullaby.finalLine) ? lullaby.finalLine : "Time for us to leave her...") + "”") { clip = clip, voiceEmitter = voice, duration = clip ? clip.length : 5, always = true };
            yield return Pause(1.4f);
            foreach (var line in new[] { daniel, hum, farewellLine })
            {
                if (SkipRequested()) break;
                GameEvents.RequestDialogue(line);
                do yield return null; while (!SkipRequested() && SubtitleUI.Instance && SubtitleUI.Instance.IsPending(line));
                yield return Pause(line == daniel ? 1.3f : .5f);
            }
            for (float t = 0; t < 4 && !SkipRequested(); t += Time.deltaTime)
            {
                if (beam) beam.Rotate(Vector3.up, 45 * Time.deltaTime);
                yield return null;
            }
            Destroy(out_);
        }

        IEnumerator Pause(float seconds)
        {
            for (float t = 0; t < seconds && !SkipRequested(); t += Time.deltaTime) yield return null;
        }

        void FrameFarewell()
        {
            if (!crane || !TryGetComponent<Collider>(out var shore)) return;
            // The night has let go of him. Daniel sees the man of the photograph, not the keeper of the dark.
            if (crane.TryGetComponent<CraneForms>(out var forms)) forms.RequestBoss(false, false);
            var rig = crane.GetComponentInChildren<Animator>();
            var center = shore.bounds.center;
            var start = center + conversationOffset;
            // Keep the last steps west of the projected line from Daniel through the pier posts.
            var end = center + wadeOffset + Vector3.left * (westClearance+.75f) + Vector3.forward * .7f;
            // Ignore the ferry, floating debris and the elevated pier deck above the bed.
            var bed = FindBed(start);
            if (!rig || !rig.isHuman || !bed)
            {
                Debug.LogError("Shoreline performance requires the Crane humanoid and island surface.", this);
                return;
            }
            var agent = crane.GetComponent<NavMeshAgent>();
            if (agent) agent.enabled = false;
            attention = 1;
            aimHeight = standingFocus;
            originalFov = story && story.Eye ? story.Eye.fieldOfView : 0;
            framed = portrait = nod = relax = 0;
            stride = new ShoreStride(crane, rig, start, end, Eye, bed,
                waterPose ? waterPose.position.y : end.y - 3, pace, stepLength, turnStepSeconds,
                stance, strideClearance);
            chest = rig.GetBoneTransform(HumanBodyBones.Chest);
            face = rig.GetBoneTransform(HumanBodyBones.Head);
            if (!dawn)
            {
                dawn = new GameObject("Dawn on his face").AddComponent<Light>();
                dawn.type = LightType.Point;
                dawn.shadows = LightShadows.None;
                dawn.color = dawnTint;
                dawn.range = 2.6f;
                dawn.intensity = 0;
            }
            rightUpperArm = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightForearm = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = rig.GetBoneTransform(HumanBodyBones.RightHand);
            rightKnuckle = rig.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            restingWrist=rig.GetBoneTransform(HumanBodyBones.LeftHand);
            restingIndex=rig.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            restingMiddle=rig.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            releaseGrip=0;
            handContactWeight = 0;
            focus = crane.position + Vector3.up * aimHeight;
            focusVelocity = Vector3.zero;
            player.FramePeek(focus);
        }

        [Header("Dawn on his face")]
        [SerializeField] Color dawnTint = new(1, .80f, .62f);
        [SerializeField, Range(0, 6)] float dawnLight = 1.5f;
        Transform face;
        Light dawn;

        // The low sun comes in from Daniel's side, so the face he is speaking to is never the dark one.
        void LightFace()
        {
            if (!dawn || !face) return;
            var toEye = Vector3.ProjectOnPlane(Eye - face.position, Vector3.up).normalized;
            dawn.transform.position = face.position + Quaternion.Euler(0, 38, 0) * toEye * 1.05f + Vector3.up * .28f;
            dawn.intensity = dawnLight * CinematicView.Ease(framed) * Mathf.Lerp(.35f, 1, portrait);
        }

        static Collider FindBed(Vector3 origin)
        {
            foreach (var hit in Physics.RaycastAll(origin + Vector3.up * 3, Vector3.down, 10, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.name == "Harrow Rock Island") return hit.collider;
            return null;
        }

        Vector3 Eye => story && story.Eye ? story.Eye.transform.position : player.transform.position + Vector3.up * 1.6f;

        static readonly Unity.Profiling.ProfilerMarker costFarewellPose=new("Keeper.FarewellPose");
        private void LateUpdate()
        {
            using var sample=costFarewellPose.Auto();
            if (!IsPresenting || Time.deltaTime <= 0) return;
            if (story && story.Eye && originalFov > 0 && !story.Reduced)
            {
                framed = Mathf.MoveTowards(framed, staged ? 1 : 0, Time.deltaTime / 1.45f);
                portrait=Mathf.MoveTowards(portrait, attention>0 && stride!=null && stride.Depth<.12f ? 1:0,Time.deltaTime/2.1f);
                // Aim for a chest-up conversation at the actual eye distance. Ease
                // back to the established wide framing before his first strides.
                float wide=originalFov*(1-focusFraction);
                float distance=Mathf.Max(.5f,Vector3.Distance(Eye,focus));
                float close=Mathf.Min(wide,Mathf.Max(originalFov*.263f,
                    Mathf.Atan(.61f/distance)*2*Mathf.Rad2Deg));
                float lens=Mathf.Lerp(wide,close,CinematicView.Ease(portrait)*Mathf.Clamp01(portraitPush/.17f));
                story.Eye.fieldOfView = Mathf.Lerp(originalFov,lens,CinematicView.Ease(framed));
            }
            if (staged && KeeperChoice.CraneGone) player.FollowPeek(focus);
            if (!staged || !crane || stride == null) return;
            stride.Pose(Eye, attention,nod*goodbyeNod,seaGlance);
            if(chest && relax>0)
            {
                float exhale=relax*portrait;
                chest.rotation=Quaternion.AngleAxis(exhale*2.3f,crane.right)*
                    Quaternion.AngleAxis(-exhale*1.4f,crane.forward)*chest.rotation;
            }
            // A small asymmetric curl on the last line, released before
            // turning. Use the live hand plane rather than imported bone axes.
            if(releaseGrip>0 && restingWrist && restingIndex && restingMiddle)
            {
                var axis=(restingIndex.position-restingMiddle.position).normalized;
                restingWrist.rotation=Quaternion.AngleAxis(4*releaseGrip,crane.forward)*restingWrist.rotation;
                restingIndex.rotation=Quaternion.AngleAxis(-5*releaseGrip,axis)*restingIndex.rotation;
                restingMiddle.rotation=Quaternion.AngleAxis(-8*releaseGrip,axis)*restingMiddle.rotation;
            }
            FitFarewellHand();
            LightFace();
            Vector3 target = crane.position + Vector3.up * (aimHeight + CinematicView.Ease(portrait)*.45f);
            target.y = Mathf.Max(stride.Water + .06f, target.y);
            focus = Vector3.SmoothDamp(focus, target, ref focusVelocity, trackingSeconds);
            player.FollowPeek(focus);
            Hold();
        }

        enum Shot { Daniel, Beside, Sea }
        Shot shot;
        float shotAt;
        Vector3 home, seat, seatDrift;
        readonly System.Collections.Generic.List<Renderer> cleared = new();

        // A cut is a cut. Nothing flies through the air, and a place with something in front of it is not used.
        void Cut(Shot next)
        {
            if (shot == next || !story || !story.Eye) { if (!story) shot = Shot.Daniel; return; }
            if (next != Shot.Daniel && !Find(next)) return;
            bool was = shot != Shot.Daniel;
            shot = next;
            shotAt = Time.time;
            if (next == Shot.Daniel && was) story.Eye.transform.localPosition = home;
        }

        bool Find(Shot next)
        {
            if (!crane || stride == null || !face || !player) return false;
            var eye = player.transform.position + Vector3.up * 1.6f;
            var line = Vector3.ProjectOnPlane(crane.position - eye, Vector3.up).normalized;
            var head = face.position;
            float water = stride.Water;
            for (int side = 0; side < (next == Shot.Sea ? 3 : 2); side++)
            {
                if (next == Shot.Beside)
                {
                    var across = Quaternion.Euler(0, side == 0 ? 62 : -62, 0) * -line;
                    seat = head + across * 1.9f;
                    seat.y = Mathf.Max(water + .5f, head.y - .34f);
                    seatDrift = Vector3.Cross(Vector3.up, across) * (side == 0 ? .09f : -.09f);
                }
                else
                {
                    var way = Quaternion.Euler(0, side == 0 ? 14 : side == 1 ? -14 : 30, 0) * stride.Course;
                    seat = stride.End + way * 2.7f;
                    seat.y = water + .46f;
                    seatDrift = -way * .07f;
                }
                if (!Physics.CheckSphere(seat, .22f, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore) &&
                    !Physics.Linecast(seat, head, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        void Hold()
        {
            if (shot == Shot.Daniel || !story || !story.Eye || !face) return;
            float t = story.Reduced ? 0 : Time.time - shotAt;
            var lens = seat + seatDrift * t;
            var look = shot == Shot.Beside ? face.position + Vector3.down * .07f : crane.position + Vector3.up * 1.32f;
            story.Eye.transform.SetPositionAndRotation(lens, Quaternion.LookRotation(look - lens));
            story.Eye.fieldOfView = shot == Shot.Beside ? 34 : 44;
        }

        // Nobody else is in this picture. The dead are far out by now, and one cut off at the edge only looked like a mistake.
        void Clear(bool away)
        {
            if (!away)
            {
                foreach (var r in cleared) if (r) r.enabled = true;
                cleared.Clear();
                return;
            }
            if (cleared.Count > 0) return;
            foreach (var dead in FindObjectsByType<DrownedFigure>())
                if (Vector3.Distance(dead.transform.position, transform.position) < 32)
                    foreach (var r in dead.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; cleared.Add(r); }
        }

        [SerializeField,Range(0,25)] float wristSettle=12;
        private void FitFarewellHand()
        {
            if (handContactWeight <= 0f || !chest || !rightUpperArm || !rightForearm || !rightHand || !rightKnuckle)
                return;

            var along=rightKnuckle.position-rightHand.position;
            var tangent=Vector3.ProjectOnPlane(along,crane.forward);
            if(tangent.sqrMagnitude>.0001f)
            {
                var turn=Quaternion.FromToRotation(along,tangent);
                rightHand.rotation=Quaternion.RotateTowards(Quaternion.identity,turn,wristSettle*handContactWeight)*rightHand.rotation;
            }
            Vector3 palm = Vector3.Lerp(rightHand.position, rightKnuckle.position, .72f);
            Vector3 target = chest.position + crane.TransformDirection(coatContactFromChest);
            Vector3 correction = Vector3.ClampMagnitude(target - palm, maximumHandCorrection) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, .95f, handContactWeight));
            CraneFootPlant.SolveLimb(rightUpperArm, rightForearm, rightHand, rightHand.position + correction);
        }

        private static AudioClip LoadAudio(string filename)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(filename);
            return Resources.Load<AudioClip>($"Audio/{name}");
        }
    }
}
