using UnityEngine;
namespace TheLightHouse {
public sealed class LanternInteract : MonoBehaviour,IInteractable {
[SerializeField] LampController lamp;
[SerializeField] Inventory inventory;
[SerializeField] string fuelItem="FuelCan";
[SerializeField] float fuelAmount=60;
[SerializeField] string fuelObjective="Find fuel in the boat shed";
bool held;bool inspected;
public string Prompt => !lamp || lamp.ChargeMode ? "Inspect lamp" : lamp.CurrentState switch
{
    LampState.FuelLit or LampState.Failing => "Tend lamp",
    _ => "Light lamp"
};
public bool RequiresHold=>false;
public void Interact(){if(held)return;held=true;if(lamp.ChargeMode){GameEvents.RequestDialogue(new("Daniel","Only the crank can keep it lit now."));return;}if(!inspected){inspected=true;GameEvents.RequestDialogue(new("Daniel","Warm."));}if(inventory.Consume(fuelItem)){GameEvents.RaiseAudioCue(new("device.pour",transform.position,.6f));lamp.AddFuel(fuelAmount);}
if(!lamp.TryIgnite()){GameEvents.RequestDialogue(new("Daniel","Not enough fuel."));GameEvents.RaiseObjectiveChanged(fuelObjective);GameEvents.RaiseStorySignal("find-fuel");}}
public void StopInteract()=>held=false;
}}
