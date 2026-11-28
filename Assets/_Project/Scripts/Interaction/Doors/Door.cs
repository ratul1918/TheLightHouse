using UnityEngine;
namespace TheLightHouse {
[RequireComponent(typeof(NoiseEmitter))]
public sealed class Door : MonoBehaviour,IInteractable {
[SerializeField] string doorId="tower-front-door";
[SerializeField] bool locked;
[SerializeField] float openAngle=100;
[SerializeField] float turnSpeed=120;
[SerializeField] float loudness=5;
[SerializeField] bool blockDuringActTwo;
[SerializeField] AudioClip rattle;
[SerializeField] float slamLoudness=28f;
bool held; bool open;
Quaternion closedRotation;
public string Prompt=>locked?"Locked — try handle":open?"Close door":"Open door";
public bool RequiresHold=>false;
public bool IsLocked=>locked;
public bool IsOpen=>open;
public string DoorId=>doorId;
public void SetLocked(bool value)
{
 if(locked==value)return;
 var previous=locked?DoorState.Locked:(open?DoorState.Open:DoorState.Closed);
 locked=value;
 GameEvents.RaiseDoorStateChanged(new(doorId,previous,locked?DoorState.Locked:(open?DoorState.Open:DoorState.Closed)));
}
void Awake()=>closedRotation=transform.localRotation;
void Update()=>transform.localRotation=Quaternion.RotateTowards(transform.localRotation,closedRotation*Quaternion.Euler(0,open?openAngle:0,0),turnSpeed*Time.deltaTime);
public void Interact(){if(held)return;held=true;if(blockDuringActTwo){Cue("door.rattle");GameEvents.RaiseFrontDoorTried();return;}GetComponent<NoiseEmitter>().Emit(loudness);if(locked){if(SpatialAudio.Instance && SpatialAudio.Instance.HasClip("door.rattle"))Cue("door.rattle");else if(rattle&&TryGetComponent<AudioSource>(out var source)){SpatialAudio.Route(source,"SFX","Door");source.PlayOneShot(rattle);}GameEvents.RequestDialogue(new("","(door rattles softly)"));return;}var previous=open?DoorState.Open:DoorState.Closed;open=!open;Cue(doorId=="cellar-door"&&open?"door.cellar":open?"door.open":"door.close");Cue(open?(Random.value<.5f?"door.creak.01":"door.creak.02"):"door.latch",.3f);GameEvents.RaiseDoorStateChanged(new(doorId,previous,open?DoorState.Open:DoorState.Closed));}
void Cue(string id,float gain=.7f)=>GameEvents.RaiseAudioCue(new(id,transform.position,gain));
public void StopInteract()=>held=false;
public void SlamForce()
{
 var previous=open?DoorState.Open:DoorState.Closed;open=false;GetComponent<NoiseEmitter>().Emit(slamLoudness);Cue("door.slam",1f);
 GameEvents.RaiseDoorStateChanged(new(doorId,previous,DoorState.Closed));
}
}}
