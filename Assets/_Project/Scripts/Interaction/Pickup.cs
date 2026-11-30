using UnityEngine;
namespace TheLightHouse {
public class Pickup : MonoBehaviour,IInteractable {
[SerializeField] string itemId="FuelCan";
[SerializeField] string prompt="Take fuel can";
bool taken;
public string Prompt=>prompt;
public bool RequiresHold=>false;
void Awake(){if(this is FuelCan)ItemDropAudio.Bind(this,ItemDropAudio.ItemKind.Can);}
public void Interact(){if(taken)return;taken=true;if(this is FuelCan)GameEvents.RaiseAudioCue(new("item.can.pickup",transform.position,.65f));GameEvents.RaiseItemCollected(new(itemId));gameObject.SetActive(false);}
public void StopInteract(){}
}}
