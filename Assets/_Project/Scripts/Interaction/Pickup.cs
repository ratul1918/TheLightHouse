using UnityEngine;
namespace TheLightHouse {
public class Pickup : MonoBehaviour,IWorldPickup,IDanielInteractionPose {
[SerializeField] string itemId="FuelCan";
[SerializeField] string prompt="Take fuel can";
bool taken;
Transform grabGrip;
GameplayPropVisual visual;
public string ItemId => itemId;
internal bool IsFireAxe => itemId == CampaignAxeEquipment.ItemId;
internal Transform AxeGrip => IsFireAxe ? grabGrip : null;
internal GameplayPropVisual AxeVisual => IsFireAxe ? visual : null;
internal bool WasTaken => taken;
public virtual bool CanReach => isActiveAndEnabled && !taken;
internal void RestoreTaken(){taken=true;gameObject.SetActive(false);}
public virtual string Prompt=>prompt;
public bool RequiresHold=>false;
DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.Pickup;
Transform IDanielInteractionPose.ViewmodelAnchor => grabGrip;
void Awake()
{
    if(IsFireAxe){RestoreTaken();return;}
    if(this is FuelCan)ItemDropAudio.Bind(this,ItemDropAudio.ItemKind.Can);
    visual = GetComponentInChildren<GameplayPropVisual>();
    if (visual) grabGrip = visual.Anchor("MainGrip");
}
public virtual void Interact()
{
    if (!CanReach) return;
    taken = true;
    string material = this is FuelCan ? "item.can.pickup" : IsFireAxe ? "item.axe.pickup" : itemId switch
    {
        "Battery" or "TorchBattery" => "item.battery.pickup",
        "AuxiliarySpareFuse" => "device.fuse.seat",
        _ => "item.tool.pickup"
    };
    GameEvents.RaiseAudioCue(new(material, transform.position, .55f));
    GameEvents.RaiseItemCollected(new(itemId));
    if (FindAnyObjectByType<SaveSystem>() is { } save) PersistPickup(save);
    gameObject.SetActive(false);
}
protected virtual void PersistPickup(SaveSystem save) => save.WritePhysicalState("world-pickup-" + itemId, "1", itemId);
public void StopInteract(){}
}}
