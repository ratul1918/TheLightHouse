using UnityEngine;
namespace TheLightHouse
{
 public sealed class StormEndCondition:MonoBehaviour
 {
  [SerializeField] StormSettings settings;
  float total,charge;bool active,ready,finished;
  internal float HealthySeconds => total;
  internal bool Completed => finished;
  internal bool DarknessPassed => ready;
  internal bool Counting => active && settings && charge >= settings.healthyThreshold;
  // Only bank time the actual flywheel can cover. Allow a full second for
  // HUD sampling and the last simulation tick before the threshold crossing.
  internal bool CanCoast => ready && Counting && !finished &&
      charge-settings.healthyThreshold >= (settings.stormHealthyTime-total+1f)*settings.chargeDecay;
  internal int MinimumCharge => settings ? Mathf.CeilToInt(settings.healthyThreshold*100) : 0;
  internal int RequiredSeconds => settings ? Mathf.CeilToInt(settings.stormHealthyTime) : 0;
  internal int SecondsHeld => Mathf.Clamp(Mathf.FloorToInt(total),0,RequiredSeconds);
  internal string LightTime => $"Beacon {SecondsHeld}/{RequiredSeconds} s";
  internal float Progress => settings ? Mathf.Clamp01(total / settings.stormHealthyTime) : 0;
  void OnEnable(){GameEvents.StoryBeatTriggered+=Beat;GameEvents.LampChargeChanged+=Charge;}
  void OnDisable(){GameEvents.StoryBeatTriggered-=Beat;GameEvents.LampChargeChanged-=Charge;}
  void Charge(float value)=>charge=value;
  void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A3-B02")active=true;if(e.Id=="A3-B04")ready=true;}
  internal void Restore(bool darknessCommitted, float seconds = 0, float restoredCharge = 0)
  {
      active = true;
      ready = darknessCommitted;
      total = Mathf.Min(seconds, settings.stormHealthyTime);
      charge = restoredCharge;
      finished = false;
  }
  void Update(){if(!active||finished)return;if(charge>=settings.healthyThreshold)total+=Time.deltaTime;if(ready&&total>=settings.stormHealthyTime){finished=true;GameEvents.RaiseStorySignal("storm-end");GameEvents.RequestDialogue(new("Daniel","The storm is easing. Crane's logbook might have answers."));}}
 }
}
