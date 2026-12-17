using UnityEngine;
namespace TheLightHouse {
public sealed class MealTable : MonoBehaviour,IInteractable {
[SerializeField] string prompt="Inspect warm meal";
public string Prompt=>prompt;
public bool RequiresHold=>false;
public void Interact()
{
    GameEvents.RaiseAudioCue(new("item.meal",transform.position,.32f));
    GameEvents.RaiseStorySignal("meal");
}
public void StopInteract(){}
}}
