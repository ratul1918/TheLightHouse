using System.Collections;
using UnityEngine;
namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter),typeof(AudioSource))]
    public sealed class DoorKnocker : MonoBehaviour
    {
        [SerializeField] float[] intervals={3,2,1,1,.5f};
        [SerializeField] float duration=25;
        [SerializeField,Min(8)] float nightPhrase=8;
        [SerializeField] float loudness=10;
        [SerializeField] AudioClip knock;
        [SerializeField] float subtitleDuration=.8f;
        DrownedFigure figure;bool running, actTwoCommitted;float finishAt;
        Coroutine sequence;
        void Awake(){var source=GetComponent<AudioSource>();SpatialAudio.Route(source,"SFX","Door");source.playOnAwake=false;}
        void OnEnable(){GameEvents.FigureAtDoor+=Begin;GameEvents.FrontDoorTried+=Tried;GameEvents.LampStateChanged+=Lamp;GameEvents.StoryBeatTriggered+=Beat;}
        void OnDisable()
        {
            GameEvents.FigureAtDoor-=Begin;GameEvents.FrontDoorTried-=Tried;GameEvents.LampStateChanged-=Lamp;GameEvents.StoryBeatTriggered-=Beat;
            StopAllCoroutines();
            sequence=null;
            running=false;
            actTwoCommitted=false;
        }
        void Beat(StoryBeatTriggeredEvent e){if(running && e.Id=="A2-B06")actTwoCommitted=true;}
        void Begin(FigureAtDoorEvent value){if(running)return;figure=value.Figure;running=true;finishAt=Time.time+(gameObject.scene.name=="Act2"?Mathf.Min(duration,nightPhrase):duration);GameEvents.RaiseStorySignal("knocking");sequence=StartCoroutine(Knock());}
        void Lamp(LampStateChangedEvent e)
        {
            if (!running || (e.Current!=LampState.FuelLit && e.Current!=LampState.CrankPowered)) return;
            if(sequence!=null)StopCoroutine(sequence);
            Finish();
        }
        void Finish()
        {
            running=false;
            sequence=null;
            if(!actTwoCommitted)return;
            actTwoCommitted=false;
            GameEvents.RaiseObjectiveChanged("Hide and stay quiet");
            GameEvents.RaiseActTwoKnockingFinished();
        }
        void Tried(){GameEvents.RequestDialogue(new("Daniel","Don't open it."));if(figure)figure.StepBack();}
        // Two short bursts with a listening gap and a single receding knock.
        static readonly float[] NightGaps = { .8f, 1.1f, 2.4f, .65f, .55f, 1.55f };
        IEnumerator Knock()
        {
            bool night = gameObject.scene.name=="Act2";
            var emitter = GetComponent<NoiseEmitter>();
            for (int index=0; running && Time.time<finishAt; index++)
            {
                emitter.Emit(loudness);
                float gain = night && index==NightGaps.Length ? .48f :
                    Mathf.Lerp(.35f,1f,Mathf.Clamp01(index/(float)Mathf.Max(1,intervals.Length-1)));
                // The later it gets the less it sounds like someone asking to come in.
                string blow = night || index<2 ? "drowned.knock" : index%4==3 ? "drowned.scratch" : "drowned.pound";
                if (SpatialAudio.Instance && SpatialAudio.Instance.HasClip(blow))
                    GameEvents.RaiseAudioCue(new(blow,transform.position,gain));
                else if (knock) GetComponent<AudioSource>().PlayOneShot(knock,gain);
                if (index==0) GameEvents.RequestDialogue(new("","(knocking)"){duration=subtitleDuration});
                float remaining = finishAt - Time.time;
                float gap = night ? (index<NightGaps.Length ? NightGaps[index] : remaining)
                                  : intervals[Mathf.Min(index,intervals.Length-1)];
                yield return new WaitForSeconds(night ? Mathf.Min(gap,remaining) : gap);
            }
            Finish();
        }
        internal int SecondsLeft => Mathf.Max(0, Mathf.CeilToInt(finishAt - Time.time));
        public bool IsKnocking=>running;
    }
}
