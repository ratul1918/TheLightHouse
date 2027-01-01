using UnityEngine;
namespace TheLightHouse
{
    public sealed class DrownedManager : MonoBehaviour
    {
        [SerializeField] DrownedFigure[] figures;
        // Borrowed for iteration only. The manager retains ownership and ordering.
        internal DrownedFigure[] FinaleRoster => figures;
        [SerializeField] Camera view;
        [SerializeField] float checkRate=.15f;
        [SerializeField] float advanceInterval=6;
        [SerializeField] float failingMultiplier=1.5f;
        [SerializeField] float extinguishedMultiplier=2;
        [SerializeField] float missedDuskMultiplier=1.5f;
        [SerializeField, Range(0f, .5f)] float approachSpread=.3f;
        [SerializeField,Min(1)] int maxFullDetailFigures=4;
        // The distant meshes have open seams in the face. Never show one within torch range.
        [SerializeField,Min(0)] float fullDetailRange=24;
        [SerializeField,Min(.05f)] float detailRefreshInterval=.5f;
        [SerializeField] Transform detailTarget;
        float nextCheck,nextAdvance,nextDetailRefresh;bool threat;bool missedDusk;bool night;float readingSpeed=1f;
        readonly Plane[] frustum = new Plane[6];
        Vector3 sightOrigin, sightDirection;
        System.Comparison<DrownedFigure> compareDetail;
        DrownedFigure[] detailFigures;
        Vector3 detailOrigin;
        int approachingFigure;
        float waveStart, waveSpread;

        LampState lamp=LampState.FuelLit;
        [SerializeField] StormSettings stormSettings;
        bool storm;
        [SerializeField] FinaleSettings finaleSettings;
        bool finale,frozen,dawnActive,finaleStarted;float pressure, lastAudioPressure = -1f;
        [SerializeField,Min(.1f)] float coastPace=1.88f;
        [SerializeField,Min(.1f)] float dawnPace=1.67f;
        [SerializeField,Range(.04f,.3f)] float emergenceInterval=.18f;

        [SerializeField] Vector3 nightLookout = new(5f, .16f, -7f);
        [SerializeField, Min(.5f)] float lookoutRadius = 2.4f;
        [SerializeField, Min(.1f)] float firstStepDelay = .75f;
        [SerializeField, Range(0, .75f)] float shoulderHeight = .52f;
        bool nightWatch, teaching;
        float awaySince = -1;
        internal bool AtLookout(Vector3 position) => (position - nightLookout).sqrMagnitude <= lookoutRadius * lookoutRadius;
        internal string ScanDirection
        {
            get
            {
                if (!view) return "Face east";
                var forward = view.transform.forward;
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(forward, Vector3.up), Vector3.right, Vector3.up);
                if (Mathf.Abs(angle) > 160) return "Turn around";
                if (angle > 22) return "Turn right";
                if (angle < -22) return "Turn left";
                return forward.y > .2f ? "Look down" : forward.y < -.25f ? "Look up" : "Look along the waterline";
            }
        }
        internal Vector3 Lookout => nightLookout;
        internal bool Observed => figures != null && System.Array.Exists(figures, f => f && f.isActiveAndEnabled && f.HasBeenSeen);
        internal bool Watching => figures != null && System.Array.Exists(figures, f => f && f.isActiveAndEnabled && f.Seen);
        internal int ApproachPercent
        {
            get
            {
                float progress = 0;
                if (figures != null)
                    foreach (var f in figures)
                        if (f && f.isActiveAndEnabled && f.HasBeenSeen)
                            progress = Mathf.Max(progress, f.ApproachFraction);
                return Mathf.RoundToInt(progress * 100);
            }
        }

        internal bool Restless => night && threat && !frozen && !dawnActive;
        internal bool DawnCame => dawnActive;
        internal bool Advancing => CanAdvance && !frozen && !dawnActive;

        [SerializeField,Min(0)] float audibleSplash = 9;
        [SerializeField,Min(1)] float splashCooldown = 5;
        [SerializeField,Min(.1f)] float splashTurn = 1.6f;
        float nextSplash;
        void Heard(NoiseEmittedEvent noise)
        {
            if (!CanAdvance || frozen || teaching || dawnActive || finale || Time.time < nextSplash ||
                noise.Loudness < audibleSplash || !noise.Source ||
                !noise.Source.TryGetComponent<TidalFooting>(out var tide) || !tide.Splashing || !SampleView()) return;
            float nearest = Mathf.Min(10,noise.Loudness);
            DrownedFigure listener=null;
            foreach (var f in figures)
            {
                if (!CanAdvanceFigure(f) || !f.Wading || f.AtDoor) continue;
                CheckVisibility(f);
                var p=f.transform.position;
                float d=Vector3.Distance(p,noise.Position);
                if (f.Seen || d>=nearest || d<1 ||
                    Physics.Linecast(p+Vector3.up,noise.Position+Vector3.up,
                        CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned"),QueryTriggerInteraction.Ignore)) continue;
                nearest=d;
                listener=f;
            }
            if (!listener || !listener.FollowSplash(noise.Position,Mathf.Min(splashTurn,nearest-.75f))) return;
            nextSplash=Time.time+splashCooldown;
            GameEvents.RaiseNoiseRegistered(noise);
        }

        void Start()
        {
            if (figures == null) return;
            gameObject.AddComponent<DrownedVoice>();
            // The night watch in Act II only looks. The dead take hold of him from the storm onward.
            if (gameObject.scene.name is "Act3" or "Act4" or "Act5") gameObject.AddComponent<DrownedGrasp>();
            nightWatch = gameObject.scene.name == "Act2";
            var data=gameObject.scene.name=="Act5" ? Resources.Load<TextAsset>("HarrowTides") : null;
            atlas=data ? JsonUtility.FromJson<TidalPassage.Atlas>(data.text) : null;
            var tide=FindAnyObjectByType<TidalFooting>();
            var wake=tide && tide.Wake ? tide.Wake : atlas!=null ? gameObject.AddComponent<ShoreWake>() : null;
            foreach (var figure in figures)
            {
                if (!figure) continue;
                ApplyApproaches(figure, stormSettings ? stormSettings.drownedApproaches : null);
                ApplyApproaches(figure, finaleSettings ? finaleSettings.drownedApproaches : null);
                if(atlas!=null)
                    figure.BindPassage(atlas,wake,tide,coastPace,dawnPace,emergenceInterval);
                figure.PlaceAtShore();
                if (atlas==null && tide && tide.Bed) figure.BindShelf(tide,coastPace);
                if (atlas==null) figure.BindGround();
                if(finaleStarted) figure.Emerge();
            }
            initialized=true;
            if(resumeDawn) RestoreDawn(hasDeparted);
        }

        static void ApplyApproaches(DrownedFigure figure, DrownedFigure.Approach[] approaches)
        {
            if (approaches == null) return;
            foreach (var approach in approaches) figure.ApplyApproach(approach);
        }
        [SerializeField,Range(1,2)] float nightStrideRate=1.45f;
        void OnEnable(){GameEvents.NoiseHeard+=Heard;GameEvents.LampStateChanged+=Lamp;GameEvents.LampNotLitInTime+=Missed;GameEvents.StoryBeatTriggered+=Beat;GameEvents.GameStateChanged+=State;GameEvents.LampPulse+=Pulse;GameEvents.ReadingStateChanged+=Reading;GameEvents.FinalePhaseChanged+=Phase;GameEvents.DrownedLureRequested+=Lure;GameEvents.DawnReached+=Dawn;}
        void OnDisable(){GameEvents.NoiseHeard-=Heard;GameEvents.LampStateChanged-=Lamp;GameEvents.LampNotLitInTime-=Missed;GameEvents.StoryBeatTriggered-=Beat;GameEvents.GameStateChanged-=State;GameEvents.LampPulse-=Pulse;GameEvents.ReadingStateChanged-=Reading;GameEvents.FinalePhaseChanged-=Phase;GameEvents.DrownedLureRequested-=Lure;GameEvents.DawnReached-=Dawn;RefreshPresentationGate();}
        void Reading(ReadingStateChangedEvent e)
        {
            float previous=Mathf.Max(.05f,readingSpeed);float next=e.IsReading?e.ThreatSpeed:1f;
            if(nextAdvance>Time.time)nextAdvance=Time.time+(nextAdvance-Time.time)*previous/Mathf.Max(.05f,next);
            readingSpeed=next;
        }
        void State(GameStateChangedEvent e){night=e.Current==GameState.Night||e.Current==GameState.Storm||e.Current==GameState.Finale;storm=e.Current==GameState.Storm||e.Current==GameState.Finale;finale=e.Current==GameState.Finale;if(storm)threat=true;}
        void Phase(FinalePhaseChangedEvent e)
        {
            bool start=e.Phase!=FinalePhase.Flood;
            if(start && !finaleStarted && figures!=null)
                foreach(var figure in figures) if(figure) figure.Emerge();
            finaleStarted=start;
            if(e.Phase==FinalePhase.Hold)pressure=e.Progress;
        }
        void Lure(DrownedLureEvent e)
        {
            if(!finale || frozen || dawnActive || !SampleView()) return;
            foreach(var figure in figures)
            {
                if(!figure || !figure.isActiveAndEnabled || Vector3.Distance(figure.transform.position,e.Position)>e.Radius) continue;
                CheckVisibility(figure);
                figure.Divert(e.Position,finaleSettings?finaleSettings.lureStepDistance:2f);
            }
        }
        TidalPassage.Atlas atlas;
        bool initialized, resumeDawn, hasDeparted;
        float firstLight, nextLook, sightTime, inSight;
        int shoreMask;
        internal bool ShoreCue => dawnActive && !hasDeparted && atlas!=null &&
            Time.time-firstLight<16 && (!atlas.witnessed || Time.time-sightTime<3);

        void Dawn(DawnReachedEvent e) => StartRetreat(false);
        void StartRetreat(bool restored)
        {
            if(dawnActive) return;
            firstLight=Time.time;
            dawnActive=frozen=true;
            foreach (var caller in Callers) caller.Leave();
            shoreMask=CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned","Player");
            foreach(var figure in figures)
            {
                if(!figure || !figure.gameObject.activeSelf) continue;
                if(hasDeparted) { figure.gameObject.SetActive(false); continue; }
                if(restored) figure.RestoreSiege();
                figure.ReturnToWater(finaleSettings?finaleSettings.returnDuration:6f,finaleSettings?finaleSettings.sinkDepth:2.5f);
            }
        }
        internal void RestoreDawn(bool departed)
        {
            hasDeparted=departed;
            resumeDawn=true;
            if(initialized) StartRetreat(true);
        }

        void CheckShoreView()
        {
            if(hasDeparted || atlas==null || atlas.witnessed || !view || Time.time<nextLook || Time.time-firstLight>32) return;
            // A glimpse between stair treads or while mounting the ladder is
            // not enough. Require a sustained, unobstructed look at the shore.
            nextLook=Time.time+.2f;
            foreach(var figure in figures)
            {
                if(!figure || !figure.isActiveAndEnabled) continue;
                Vector3 chest=figure.transform.position+Vector3.up*1.24f;
                var p=view.WorldToViewportPoint(chest);
                if(p.z<=0 || p.x<.04f || p.x>.96f || p.y<.04f || p.y>.96f ||
                    Physics.Linecast(view.transform.position,chest,shoreMask,QueryTriggerInteraction.Ignore)) continue;
                inSight+=.2f;
                if(inSight>=1.4f)
                {
                    sightTime=Time.time;
                    atlas.witnessed=true;
                }
                return;
            }
            inSight=0;
        }
        internal Vector3? BreachOrigin(Vector3 player)
        {
            Vector3? origin=null;
            float best=float.PositiveInfinity;
            foreach(var figure in figures)
            {
                if(!figure || !figure.isActiveAndEnabled || !figure.AtDoor)continue;
                var delta=figure.transform.position-player;
                if(delta.sqrMagnitude>=best)continue;
                best=delta.sqrMagnitude;
                origin=figure.transform.position;
            }
            return origin;
        }
        public int FiguresAtDoor
        {
            get
            {
                int count = 0;
                foreach (var figure in figures)
                    if (figure && figure.isActiveAndEnabled && figure.AtDoor) count++;
                return count;
            }
        }
        public void SetFrozen(bool value)
        {
            if (value) awaySince = -1;
            frozen = value;
            RefreshPresentationGate();
        }
        float serverPressure=1f, hornUntil;
        // Kept apart from the reading slowdown, which owns its own dial.
        public void SetServerPressure(float value)=>serverPressure=Mathf.Clamp(value,.5f,2f);
        public void ClearServerPressure()=>serverPressure=1f;
        internal bool HornSounding => Time.time < hornUntil;
        internal int Ashore
        {
            get
            {
                if (!night || !threat || frozen || dawnActive || figures==null) return 0;
                int count=0;
                foreach (var figure in figures)
                    if (CanAdvanceFigure(figure) && figure.ApproachFraction>0) count++;
                return count;
            }
        }
        /// <summary>The foghorn turns them back a step and holds them there while it sounds.</summary>
        internal void Horn(float seconds)
        {
            if (frozen || dawnActive || !night) return;
            hornUntil=Time.time+seconds;
            nextAdvance=Mathf.Max(nextAdvance,hornUntil);
            approachingFigure=figures.Length;
            Pulse();
        }
        void Pulse()
        {
            if (frozen || dawnActive || !SampleView()) return;
            foreach (var figure in figures)
            {
                if (!figure) continue;
                CheckVisibility(figure);
                if (!figure.Seen) figure.StepBack();
                else figure.Repelled();
            }
        }

        bool SampleView()
        {
            if (!view) return false;
            GeometryUtility.CalculateFrustumPlanes(view, frustum);
            sightOrigin = view.transform.position;
            sightDirection = view.transform.forward;
            return true;
        }

        void CheckVisibility(DrownedFigure figure) => figure.CheckVisibility(sightOrigin, sightDirection, frustum, nightWatch ? shoulderHeight : 0);
        void Lamp(LampStateChangedEvent e)
        {
            lamp = e.Current;
            RefreshPresentationGate();
        }
        void Missed()=>missedDusk=true;
        void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A2-B04") threat = teaching = true;
            if (e.Id == "A2-B05") teaching = false;
            if (e.Id == "A3-B09") threat = false;
        }
        bool Dim=>lamp==LampState.Failing||lamp==LampState.Extinguished||lamp==LampState.Unlit;
        // The crank can be heard across the yard. While it turns they come on through the light, slowly.
        bool called;
        [SerializeField,Min(1)] float calledAdvanceInterval=7;
        internal void CallThem(bool value)
        {
            if(called==value) return;
            called=value;
            if(called && !Dim) nextAdvance=Time.time+calledAdvanceInterval*.4f;
        }
        bool CanAdvance=>night&&threat&&(!finale||finaleStarted)&&(Dim||called&&storm&&!finale);
        void LateUpdate()
        {
            float audioPressure = !frozen && !dawnActive && night && threat
                ? Mathf.Max(finale ? pressure : 0f, lamp == LampState.Failing ? .5f : CanAdvance ? .85f : .15f) : 0f;
            if (!Mathf.Approximately(lastAudioPressure, audioPressure))
            {
                lastAudioPressure = audioPressure;
                GameEvents.RaiseDrownedPressureChanged(audioPressure);
            }
            RefreshDetailLevels();
            RefreshPresentationGate();
            if(dawnActive) CheckShoreView();
            if(frozen||dawnActive||Time.time<nextCheck)return;nextCheck=Time.time+checkRate;
            if (!SampleView()) return;
            foreach (var figure in figures) if (figure) CheckVisibility(figure);
            if (!CanAdvance)
            {
                awaySince = -1;
                approachingFigure = figures.Length;
                return;
            }
            if (nightWatch && teaching && !storm)
            {
                if (!Observed || Watching)
                {
                    awaySince = -1;
                    return;
                }
                if (awaySince < 0) awaySince = Time.time;
                if (Time.time - awaySince < firstStepDelay) return;
                nextAdvance = Time.time;
                teaching = false;
            }
            if (Time.time >= nextAdvance) BeginApproachWave();
            while (approachingFigure < figures.Length &&
                Time.time >= waveStart + waveSpread * approachingFigure / Mathf.Max(1, figures.Length - 1))
            {
                var figure = figures[approachingFigure++];
                if (!CanAdvanceFigure(figure) || !figure.Advance() || !storm || !Dim) continue;
                GameEvents.RaiseStorySignal("storm-darkness");
                if (figure.AtDoor && stormSettings && FiguresAtDoor >= stormSettings.courtyardCount)
                    GameEvents.RaiseStorySignal("courtyard-filling");
                if (!CanAdvance) break;
            }
        }

        void BeginApproachWave()
        {
            float rate=lamp==LampState.Failing?failingMultiplier:extinguishedMultiplier;
            if(missedDusk)rate*=missedDuskMultiplier;
            float finalePressure=finale&&finaleSettings?Mathf.Lerp(1f,finaleSettings.maximumPressureMultiplier,pressure):1f;
            float interval = !Dim ? calledAdvanceInterval : storm && stormSettings
                ? (lamp == LampState.Failing ? stormSettings.failingAdvanceInterval : stormSettings.extinguishedAdvanceInterval)
                : advanceInterval / Mathf.Max(.01f, rate);
            interval /= Mathf.Max(.05f, readingSpeed) * finalePressure * serverPressure;
            if(nightWatch && !storm && !teaching) interval/=nightStrideRate;
            waveStart = Time.time;
            waveSpread = interval * approachSpread;
            nextAdvance = waveStart + interval;
            approachingFigure = 0;
        }
        private void RefreshPresentationGate()
        {
            if (figures == null) return;
            bool allowed = isActiveAndEnabled && !frozen && !dawnActive && CanAdvance;
            foreach (var figure in figures)
                if (figure) figure.SetPresentationAllowed(allowed && CanAdvanceFigure(figure));
        }

        bool CanAdvanceFigure(DrownedFigure figure) => figure && figure.isActiveAndEnabled && (storm || figure.HasBeenSeen);
        void RefreshDetailLevels()
        {
            if(Time.time<nextDetailRefresh||figures==null)return;nextDetailRefresh=Time.time+detailRefreshInterval;Transform target=detailTarget?detailTarget:(view?view.transform:null);if(!target)return;
            detailOrigin = CourtyardIntervention.PresentationEye(target.position);
            compareDetail ??= CompareDetail;
            detailFigures ??= (DrownedFigure[])figures.Clone();
            System.Array.Sort(detailFigures, compareDetail);
            int full=0;foreach(var figure in detailFigures){if(!figure||!figure.gameObject.activeSelf)continue;figure.SetFullDetail(full<maxFullDetailFigures||Distance(figure)<fullDetailRange*fullDetailRange);full++;}
        }
        int CompareDetail(DrownedFigure a, DrownedFigure b) => Distance(a).CompareTo(Distance(b));
        float Distance(DrownedFigure figure) => figure ? (figure.transform.position - detailOrigin).sqrMagnitude : float.MaxValue;
        readonly System.Collections.Generic.List<DrownedCaller> callers = new();
        /// <summary>Those walking the island on their own feet, outside the lanes.</summary>
        internal System.Collections.Generic.List<DrownedCaller> Callers { get { callers.RemoveAll(c => !c); return callers; } }
        internal DrownedFigure Summoned => Callers.Count > 0 ? callers[0].Figure : null;
        /// <summary>Someone answered a voice that was not a person. One of them walks to where he stood.</summary>
        internal bool Summon(Transform target, NishiSettings settings)
        {
            return Callers.Count == 0 && Send(target, settings.arriveFrom, settings.pace, settings.staysFor);
        }
        /// <summary>One of them comes for him on foot, from somewhere he is not looking.</summary>
        internal DrownedCaller Send(Transform target, Vector2 from, float pace, float seconds)
        {
            if (figures == null || dawnActive || !view) return null;
            DrownedFigure source = null;
            int skip = Callers.Count;
            foreach (var figure in figures) if (figure && figure.Presentation) { source = figure; if (skip-- <= 0) break; }
            var caller = source ? DrownedCaller.Raise(source, target, view, from, pace, seconds) : null;
            if (caller) callers.Add(caller);
            return caller;
        }
        public void LureNearest(Vector3 position)
        {
            if (frozen || dawnActive || !CanAdvance || !SampleView()) return;
            DrownedFigure nearest=null;float distance=float.MaxValue;
            foreach(var figure in figures){if(!figure)continue;CheckVisibility(figure);float value=(figure.transform.position-position).sqrMagnitude;if(CanAdvanceFigure(figure)&&!figure.Seen&&value<distance){nearest=figure;distance=value;}}
            if(nearest)nearest.Advance();
        }
    }
}
