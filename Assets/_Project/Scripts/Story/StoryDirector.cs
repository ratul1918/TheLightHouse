using UnityEngine;
namespace TheLightHouse {
public sealed class StoryDirector : MonoBehaviour {
[SerializeField] StoryBeat[] beats;
[SerializeField] bool allowPendingActTwoSignals;
[SerializeField] StoryBeat[] optionalBeats;
readonly System.Collections.Generic.HashSet<string> completed=new();
readonly System.Collections.Generic.HashSet<string> pending = new();
internal bool HasCompleted(string id) => completed.Contains(id);
int next;
internal string NextBeat => beats != null && next < beats.Length && beats[next] ? beats[next].id : null;
float dawnElapsed;
internal void RestoreCommitted(System.Collections.Generic.HashSet<string> ids)
{
    completed.Clear();
    pending.Clear();
    next = 0;
    if (beats != null)
        while (next < beats.Length && beats[next] && ids.Contains(beats[next].id))
            completed.Add(beats[next++].id);
    if (optionalBeats != null)
        foreach (var beat in optionalBeats)
            if (beat && ids.Contains(beat.id)) completed.Add(beat.id);
}
void OnEnable(){GameEvents.StorySignal+=Signal;GameEvents.DoorStateChanged+=Door;GameEvents.LampStateChanged+=Lamp;GameEvents.DawnThresholdReached+=Dawn;}
void OnDisable(){GameEvents.StorySignal-=Signal;GameEvents.DoorStateChanged-=Door;GameEvents.LampStateChanged-=Lamp;GameEvents.DawnThresholdReached-=Dawn;}
void Dawn(float elapsed){dawnElapsed=elapsed;Signal("first-light");}
void Signal(string id)
{
    if (id == "lamp-service")
    {
        if (next > 0 && next < beats.Length && beats[0].id == "A1-B01")
            GameEvents.RaiseObjectiveChanged(beats[next - 1].objective);
        return;
    }
    bool actTwo = beats != null && beats.Length > 0 && beats[0] && beats[0].id == "A2-B01";
    if (actTwo && id == "find-fuel" && next > 0 && next < beats.Length)
        GameEvents.RaiseObjectiveChanged(beats[next-1].objective);
    if (allowPendingActTwoSignals && !actTwo) pending.Add(id);
    TryTrigger(StoryTrigger.Signal,id);
    CheckOptional();
}
void CheckOptional(){if(optionalBeats==null)return;foreach(var beat in optionalBeats){if(!beat||completed.Contains(beat.id)||!pending.Contains(beat.triggerId)||(!string.IsNullOrEmpty(beat.prerequisiteId)&&!completed.Contains(beat.prerequisiteId)))continue;Publish(beat);}}
void Publish(StoryBeat beat){completed.Add(beat.id);Debug.Log("Story beat: "+beat.id,this);GameEvents.RaiseStoryBeatTriggered(new(beat.id));if(beat.id=="A5-B04")GameEvents.RaiseDawnReached(new(dawnElapsed));if(!string.IsNullOrEmpty(beat.objective))GameEvents.RaiseObjectiveChanged(beat.objective);if(beat.lines!=null)foreach(var line in beat.lines)GameEvents.RequestDialogue(line);beat.optionalAction?.Invoke();}
void Door(DoorStateChangedEvent e){if(e.Current==DoorState.Open)TryTrigger(StoryTrigger.DoorOpened,e.DoorId);}
bool firstLightReady;
void Lamp(LampStateChangedEvent e)
{
    firstLightReady=e.Current==LampState.FuelLit;
    if(firstLightReady) TryTrigger(StoryTrigger.LampLit,"");
    if(beats is not {Length: > 0} || !beats[0] || next>=beats.Length) return;
    if(beats[0].id=="A1-B01" && firstLightReady && next>0)
        GameEvents.RaiseObjectiveChanged(beats[next-1].objective);
    if(beats[0].id=="A2-B01" && e.Current==LampState.Extinguished && next>0)
        GameEvents.RaiseObjectiveChanged(beats[next-1].objective);
}
void TryTrigger(StoryTrigger type,string id){
if(beats==null || next>=beats.Length)return;
var beat=beats[next];
if(!beat || completed.Contains(beat.id) ||
   (next > 0 && (!beats[next-1] || !completed.Contains(beats[next-1].id))) ||
   (!string.IsNullOrEmpty(beat.prerequisiteId) && !completed.Contains(beat.prerequisiteId)))return;
bool keeperGateEntry = type == StoryTrigger.DoorOpened && beat.id == "A1-B03" && id == "keeper-tower-gate";
if(beat.trigger!=type || (beat.triggerId!=id && !keeperGateEntry))return;
next++; Publish(beat);
if(beat.id=="A1-B05" && firstLightReady) TryTrigger(StoryTrigger.LampLit,"");
if(allowPendingActTwoSignals && next<beats.Length && beats[next] && beats[next].trigger==StoryTrigger.Signal && pending.Remove(beats[next].triggerId))
TryTrigger(StoryTrigger.Signal,beats[next].triggerId);
}
}}
