using UnityEngine;
namespace TheLightHouse {
public sealed class MealTable : MonoBehaviour,IInteractable {
[SerializeField] string prompt="Inspect warm meal";
[SerializeField, Min(0)] float healing = 20;
[Tooltip("The bread, the stew and the mug, in metres from the middle of the old box that covered the whole table.")]
[SerializeField] Vector3 served = new(.02f, .03f, -.17f);
[SerializeField] Vector3 servedSize = new(.72f, .16f, .46f);
void Awake()
{
    if (!TryGetComponent<BoxCollider>(out var box)) return;
    var scale = transform.lossyScale;
    box.center += new Vector3(served.x / scale.x, served.y / scale.y, served.z / scale.z);
    box.size = new(servedSize.x / scale.x, servedSize.y / scale.y, servedSize.z / scale.z);
}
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
