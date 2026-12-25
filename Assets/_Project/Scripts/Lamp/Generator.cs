using System.Collections;
using UnityEngine;
namespace TheLightHouse
{
 [RequireComponent(typeof(NoiseEmitter),typeof(AudioSource))]
 public sealed class Generator:MonoBehaviour,IInteractable
 {
  [SerializeField] StormSettings settings;
  [SerializeField] Light[] electricLights;
  [SerializeField] AudioClip sputter;
  bool dead,held,failureReported;
  void Awake(){if(gameObject.scene.name=="Act3" && !DeviceShowcase.Active)gameObject.AddComponent<GeneratorBay>();SpatialAudio.Route(GetComponent<AudioSource>(),"SFX","World");GetComponent<AudioSource>().playOnAwake=false;}
  internal bool IsDead => dead;
  internal bool RestartAttempted => failureReported;
  internal void RestoreDead()
  {
      dead = true;
      if (SpatialAudio.Instance) SpatialAudio.Instance.StopLoop("device.generator.hum", this);
      foreach (var light in electricLights) if (light) light.enabled = false;
  }
  public string Prompt=>failureReported?"Starter flooded · crank beside the lamp":dead?"Try generator restart":"Inspect generator";
  public bool RequiresHold=>false;
  void Start(){
      var save = FindAnyObjectByType<SaveSystem>();
      failureReported = save && !DeviceShowcase.Active &&
          (save.ReadPhysicalState("generator-restart") == "failed" || save.HasCommittedStoryFlag("A3-B05"));
      if(!dead&&SpatialAudio.Instance)SpatialAudio.Instance.Loop("device.generator.hum",this,transform.position,.4f);}
  void OnEnable()=>GameEvents.StoryBeatTriggered+=Beat;
  void OnDisable()=>GameEvents.StoryBeatTriggered-=Beat;
  void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A3-B01")StartCoroutine(Fail());}
  IEnumerator Fail(){yield return new WaitForSeconds(settings.generatorDelay);if(SpatialAudio.Instance&&SpatialAudio.Instance.HasClip("device.generator.sputter"))GameEvents.RaiseAudioCue(new("device.generator.sputter",transform.position,.8f));else if(sputter)GetComponent<AudioSource>().PlayOneShot(sputter);for(int i=0;i<settings.generatorFlickers;i++){foreach(var bulb in electricLights)if(bulb)bulb.enabled=false;yield return new WaitForSeconds(settings.flickerInterval);foreach(var bulb in electricLights)if(bulb)bulb.enabled=true;yield return new WaitForSeconds(settings.flickerInterval);}foreach(var light in electricLights)if(light)light.enabled=false;dead=true;if(SpatialAudio.Instance)SpatialAudio.Instance.Loop("device.generator.hum",this,transform.position,0f);GameEvents.RaiseAudioCue(new("device.generator.death",transform.position,.85f));GetComponent<NoiseEmitter>().Emit(settings.generatorNoise);GameEvents.RequestDialogue(new("","(generator sputters and dies)"));GameEvents.RaiseStorySignal("generator-dies");}
  public void Interact()
  {
      if (held || failureReported) return;
      held = true;
      if (!dead)
      {
          GameEvents.RequestDialogue(new("Daniel", "The generator is struggling."));
          return;
      }
      GetComponent<NoiseEmitter>().EmitAt(transform.position, settings.restartNoise, true);
      GameEvents.RaiseAudioCue(new("device.generator.restart", transform.position, .62f));
      failureReported = true;
      GameEvents.RequestDialogue(new("Daniel", "Flooded. It won't start. Back to the emergency crank."));
      GameEvents.RaiseStorySignal("generator-restart-fails");
      FindAnyObjectByType<SaveSystem>()?.WritePhysicalState("generator-restart", "failed");
  }
  public void StopInteract()=>held=false;
 }
}
