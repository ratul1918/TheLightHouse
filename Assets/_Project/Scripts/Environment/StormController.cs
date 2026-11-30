using System.Collections;
using UnityEngine;
namespace TheLightHouse
{
 [RequireComponent(typeof(AudioSource))]
 public sealed class StormController:MonoBehaviour
 {
  [SerializeField] StormSettings settings;
  [SerializeField] ParticleSystem rain;
  [SerializeField] WindZone wind;
  [SerializeField] Light skyLight;
  [SerializeField] AccessibilityOptions accessibility;
  [SerializeField] AudioClip thunder;
  [SerializeField] Vector2 flashDistance = new(180f, 850f);
  [SerializeField, Min(1f)] float speedOfSound = 343f;
  readonly System.Random audioRandom = new();
  bool active,flashing;float started,baseIntensity;
  public bool IsActive=>active;
  public bool IsFlashing=>flashing;
  public float Intensity=>!active||!settings?0f:serverIntensity>=0?serverIntensity:Mathf.Clamp01((Time.time-started)/Mathf.Max(.01f,settings.rampDuration));
  public void ApplyServerIntensity(float value){if(!active)return;serverIntensity=Mathf.Clamp01(value);}
  public void ClearServerIntensity(){serverIntensity=-1f;}
  float serverIntensity=-1f;
  void OnEnable(){GameEvents.GameStateChanged+=State;GameEvents.StoryBeatTriggered+=Beat;}
  void OnDisable(){GameEvents.GameStateChanged-=State;GameEvents.StoryBeatTriggered-=Beat;StopAllCoroutines();flashing=false;if(skyLight)skyLight.intensity=baseIntensity;}
  void Awake(){baseIntensity=skyLight.intensity;var source=GetComponent<AudioSource>();source.playOnAwake=false;SpatialAudio.Route(source,"Ambience","Screen");}
  void State(GameStateChangedEvent e){if(e.Current!=GameState.Storm||active)return;active=true;started=Time.time;rain.Play();StartCoroutine(Flashes());}
  void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A3-B09"){active=false;GameEvents.RaiseStormAudioChanged(transform,0f);rain.Stop();if(wind)wind.windMain=0;}}
  void Update(){if(!active)return;float t=Intensity;GameEvents.RaiseStormAudioChanged(transform,t);var emission=rain.emission;emission.rateOverTime=settings.rainRate*t*(accessibility.Reduced?settings.rainReduction:1);wind.windMain=settings.windStrength*t;}
  IEnumerator Flashes(){while(active){yield return new WaitForSeconds(Random.Range(settings.lightningInterval.x,settings.lightningInterval.y));if(!active)yield break;flashing=true;GameEvents.RaiseLightningAudio(Mathf.Lerp(flashDistance.x, flashDistance.y, (float)audioRandom.NextDouble()) / speedOfSound);skyLight.intensity=baseIntensity+(accessibility.Reduced?settings.safeFlashIntensity:settings.flashIntensity);yield return new WaitForSeconds(settings.flashDuration);flashing=false;skyLight.intensity=baseIntensity;yield return new WaitForSeconds(settings.thunderDelay);if(!active)yield break;if(thunder&&(!SpatialAudio.Instance||!SpatialAudio.Instance.HasClip(SpatialAudio.Instance.Rooms.Indoors?"ambience.thunder.in":"ambience.thunder.out")))GetComponent<AudioSource>().PlayOneShot(thunder);GameEvents.RequestDialogue(new("","(thunder)"){duration=1});GameEvents.RaiseThunder();}}
 }
}
