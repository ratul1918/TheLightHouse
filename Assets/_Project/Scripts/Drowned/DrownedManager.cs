using UnityEngine;
namespace TheLightHouse
{
    public sealed class DrownedManager : MonoBehaviour
    {
        [SerializeField] DrownedFigure[] figures;
        [SerializeField] Camera view;
        [SerializeField] float checkRate=.15f;
        [SerializeField] float advanceInterval=6;
        [SerializeField] float failingMultiplier=1.5f;
        [SerializeField] float extinguishedMultiplier=2;
        [SerializeField] float missedDuskMultiplier=1.5f;
        [SerializeField,Min(1)] int maxFullDetailFigures=4;
        [SerializeField,Min(.05f)] float detailRefreshInterval=.5f;
        [SerializeField] Transform detailTarget;
        float nextCheck,nextAdvance,nextDetailRefresh;bool threat;bool missedDusk;bool night;float readingSpeed=1f;
        readonly Plane[] frustum = new Plane[6];
        Vector3 sightOrigin, sightDirection;
        System.Comparison<DrownedFigure> compareDetail;
        Vector3 detailOrigin;

        LampState lamp=LampState.FuelLit;
        [SerializeField] StormSettings stormSettings;
        bool storm;int courtyard;
        [SerializeField] FinaleSettings finaleSettings;
        bool finale,frozen,dawnActive,finaleStarted;float pressure, lastAudioPressure = -1f;
        void OnEnable(){GameEvents.LampStateChanged+=Lamp;GameEvents.LampNotLitInTime+=Missed;GameEvents.StoryBeatTriggered+=Beat;GameEvents.GameStateChanged+=State;GameEvents.LampPulse+=Pulse;GameEvents.ReadingStateChanged+=Reading;GameEvents.FinalePhaseChanged+=Phase;GameEvents.DrownedLureRequested+=Lure;GameEvents.DawnReached+=Dawn;}
        void OnDisable(){GameEvents.LampStateChanged-=Lamp;GameEvents.LampNotLitInTime-=Missed;GameEvents.StoryBeatTriggered-=Beat;GameEvents.GameStateChanged-=State;GameEvents.LampPulse-=Pulse;GameEvents.ReadingStateChanged-=Reading;GameEvents.FinalePhaseChanged-=Phase;GameEvents.DrownedLureRequested-=Lure;GameEvents.DawnReached-=Dawn;RefreshPresentationGate();}
        void Reading(ReadingStateChangedEvent e)
        {
            float previous=Mathf.Max(.05f,readingSpeed);float next=e.IsReading?e.ThreatSpeed:1f;
            if(nextAdvance>Time.time)nextAdvance=Time.time+(nextAdvance-Time.time)*previous/Mathf.Max(.05f,next);
            readingSpeed=next;
        }
        void State(GameStateChangedEvent e){night=e.Current==GameState.Night||e.Current==GameState.Storm||e.Current==GameState.Finale;storm=e.Current==GameState.Storm||e.Current==GameState.Finale;finale=e.Current==GameState.Finale;if(storm)threat=true;}
        void Phase(FinalePhaseChangedEvent e){finaleStarted=e.Phase!=FinalePhase.Flood;if(e.Phase==FinalePhase.Hold)pressure=e.Progress;}
        void Lure(DrownedLureEvent e){if(!finale||frozen)return;foreach(var figure in figures)if(figure&&Vector3.Distance(figure.transform.position,e.Position)<=e.Radius)figure.Divert(e.Position,finaleSettings?finaleSettings.lureStepDistance:2f);}
        void Dawn(DawnReachedEvent e){dawnActive=true;frozen=true;foreach(var figure in figures)if(figure&&figure.gameObject.activeSelf)figure.ReturnToWater(finaleSettings?finaleSettings.returnDuration:6f,finaleSettings?finaleSettings.sinkDepth:2.5f);}
        internal void RestoreDawn()
        {
            dawnActive = true;
            frozen = true;
            foreach (var figure in figures)
                if (figure) figure.gameObject.SetActive(false);
        }
        public int FiguresAtDoor{get{int count=0;foreach(var figure in figures)if(figure&&figure.AtDoor)count++;return count;}}
        public void SetFrozen(bool value)
        {
            frozen = value;
            RefreshPresentationGate();
        }
        public void SetServerPressure(float value)=>readingSpeed=Mathf.Clamp(value,.5f,2f);
        public void ClearServerPressure()=>readingSpeed=1f;
        void Pulse()
        {
            if (!SampleView()) return;
            foreach (var figure in figures)
            {
                if (!figure) continue;
                CheckVisibility(figure);
                if (!figure.Seen) figure.StepBack();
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

        void CheckVisibility(DrownedFigure figure) => figure.CheckVisibility(sightOrigin, sightDirection, frustum);
        void Lamp(LampStateChangedEvent e)
        {
            lamp = e.Current;
            RefreshPresentationGate();
        }
        void Missed()=>missedDusk=true;
        void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A2-B04")threat=true;if(e.Id=="A3-B09")threat=false;}
        bool CanAdvance=>night&&threat&&(!finale||finaleStarted)&&(lamp==LampState.Failing||lamp==LampState.Extinguished||lamp==LampState.Unlit);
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
            if(frozen||dawnActive||Time.time<nextCheck)return;nextCheck=Time.time+checkRate;
            if (!SampleView()) return;
            foreach (var figure in figures) if (figure) CheckVisibility(figure);
            if(!CanAdvance||Time.time<nextAdvance)return;
            float rate=lamp==LampState.Failing?failingMultiplier:extinguishedMultiplier;
            if(missedDusk)rate*=missedDuskMultiplier;
            float finalePressure=finale&&finaleSettings?Mathf.Lerp(1f,finaleSettings.maximumPressureMultiplier,pressure):1f;
            nextAdvance=Time.time+((storm&&stormSettings?(lamp==LampState.Failing?stormSettings.failingAdvanceInterval:stormSettings.extinguishedAdvanceInterval):advanceInterval/Mathf.Max(.01f,rate))/Mathf.Max(.05f,readingSpeed))/finalePressure;
            foreach(var figure in figures)if(CanAdvanceFigure(figure)&&figure.Advance()&&storm){GameEvents.RaiseStorySignal("storm-darkness");if(figure.AtDoor)courtyard++;if(stormSettings&&courtyard>=stormSettings.courtyardCount)GameEvents.RaiseStorySignal("courtyard-filling");}
        }
        private void RefreshPresentationGate()
        {
            if (figures == null) return;
            bool allowed = isActiveAndEnabled && !frozen && !dawnActive && CanAdvance;
            foreach (var figure in figures)
                if (figure) figure.SetPresentationAllowed(allowed && CanAdvanceFigure(figure));
        }

        bool CanAdvanceFigure(DrownedFigure figure) => figure && (storm || figure.HasBeenSeen);
        void RefreshDetailLevels()
        {
            if(Time.time<nextDetailRefresh||figures==null)return;nextDetailRefresh=Time.time+detailRefreshInterval;Transform target=detailTarget?detailTarget:(view?view.transform:null);if(!target)return;
            detailOrigin = target.position;
            compareDetail ??= CompareDetail;
            System.Array.Sort(figures, compareDetail);
            int full=0;foreach(var figure in figures){if(!figure||!figure.gameObject.activeSelf)continue;figure.SetFullDetail(full<maxFullDetailFigures);full++;}
        }
        int CompareDetail(DrownedFigure a, DrownedFigure b) => Distance(a).CompareTo(Distance(b));
        float Distance(DrownedFigure figure) => figure ? (figure.transform.position - detailOrigin).sqrMagnitude : float.MaxValue;
        public void LureNearest(Vector3 position)
        {
            if (!CanAdvance || !SampleView()) return;
            DrownedFigure nearest=null;float distance=float.MaxValue;
            foreach(var figure in figures){if(!figure)continue;CheckVisibility(figure);float value=(figure.transform.position-position).sqrMagnitude;if(CanAdvanceFigure(figure)&&!figure.Seen&&value<distance){nearest=figure;distance=value;}}
            if(nearest)nearest.Advance();
        }
    }
}
