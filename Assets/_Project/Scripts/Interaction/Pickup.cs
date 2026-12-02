using UnityEngine;
namespace TheLightHouse {
public class Pickup : MonoBehaviour,IWorldPickup,IDanielInteractionPose {
[SerializeField] string itemId="FuelCan";
[SerializeField] string prompt="Take fuel can";
bool taken;
Transform grabGrip;
public string ItemId => itemId;
internal bool WasTaken => taken;
public virtual bool CanReach => isActiveAndEnabled && !taken;
internal void RestoreTaken(){taken=true;gameObject.SetActive(false);}
public virtual string Prompt=>prompt;
public bool RequiresHold=>false;
DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.Pickup;
Transform IDanielInteractionPose.ViewmodelAnchor => grabGrip;
void Awake()
{
    if(this is FuelCan)ItemDropAudio.Bind(this,ItemDropAudio.ItemKind.Can);
    if (GetComponentInChildren<GameplayPropVisual>() is { } visual) grabGrip = visual.Anchor("MainGrip");
}
public virtual void Interact()
{
    if (!CanReach) return;
    taken = true;
    if (this is FuelCan) GameEvents.RaiseAudioCue(new("item.can.pickup", transform.position, .65f));
    GameEvents.RaiseItemCollected(new(itemId));
    if (FindAnyObjectByType<SaveSystem>() is { } save) PersistPickup(save);
    gameObject.SetActive(false);
}
protected virtual void PersistPickup(SaveSystem save) => save.WritePhysicalState("world-pickup-" + itemId, "1", itemId);
public void StopInteract(){}
}}
