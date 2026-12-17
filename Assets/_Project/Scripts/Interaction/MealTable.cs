using UnityEngine;
namespace TheLightHouse {
public sealed class MealTable : MonoBehaviour,IInteractable {
[SerializeField] string prompt="Inspect warm meal";
[SerializeField, Min(0)] float healing = 20;
public string Prompt=>prompt;
public bool RequiresHold=>false;
public void Interact()
{
    FindAnyObjectByType<PlayerHealthState>()?.EatMeal(healing);
    GameEvents.RaiseAudioCue(new("item.meal",transform.position,.32f));
    GameEvents.RaiseStorySignal("meal");
}
public void StopInteract(){}
}}
