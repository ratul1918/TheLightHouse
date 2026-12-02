using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse {
public sealed class WetFootprints : MonoBehaviour, IInteractable {
[SerializeField] string prompt="Inspect footprints";
[SerializeField] Vector3 focusSize = new(.45f, .10f, .50f);
BoxCollider focus;
bool revealed;
public string Prompt=>focus && focus.enabled ? prompt : null;
public bool RequiresHold=>false;
void OnEnable()=>GameEvents.StoryBeatTriggered+=Beat;
void OnDisable()=>GameEvents.StoryBeatTriggered-=Beat;
void Beat(StoryBeatTriggeredEvent beat)
{
    if (beat.Id == "A2-B02") RestoreFocus();
}
internal void RestoreFocus()
{
    if (focus) return;
    Reveal();
    var target = new GameObject("Final Footprint Focus");
    target.layer = LayerMask.NameToLayer("Triggers");
    target.transform.SetParent(transform, false);
    target.transform.localPosition = FootPosition(Mathf.Max(0, count - 1));
    focus = target.AddComponent<BoxCollider>();
    focus.isTrigger = true;
    focus.size = focusSize;
    focus.center = Vector3.up * (focusSize.y * .5f);
}
internal bool OwnsFocus(Collider collider) => isActiveAndEnabled && focus == collider && focus.enabled;
public void Interact()
{
    if (!focus || !focus.enabled) return;
    focus.enabled = false;
    GameEvents.RaiseStorySignal("footprints");
}
public void StopInteract(){}
[SerializeField] int count=8;
[SerializeField] float spacing=.45f;
[SerializeField] float width=.12f;
[SerializeField] float length=.28f;
[SerializeField] float alternatingOffset=.12f;
[SerializeField] Material footprintMaterial;

Vector3 FootPosition(int index) => new(index % 2 == 0 ? alternatingOffset : -alternatingOffset, .02f, index * spacing);

public void Reveal()
{
    if (revealed) return;
    revealed = true;
    if (!footprintMaterial)
    {
        footprintMaterial = Resources.Load<Material>("WetFootprintDecal");
#if UNITY_EDITOR
        if (!footprintMaterial)
        {
            footprintMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/WetFootprintDecal.mat");
        }
#endif
    }

    for (int i = 0; i < count; i++)
    {
        var foot = GameObject.CreatePrimitive(PrimitiveType.Quad);
        foot.name = $"WetFootprint_{i + 1}";
        foot.transform.SetParent(transform, false);
        foot.transform.localPosition = FootPosition(i);
        foot.transform.localRotation = Quaternion.Euler(90f, (i % 2 == 0 ? 5f : -8f), 0f);
        foot.transform.localScale = new Vector3(width, length, 1f);
        var r = foot.GetComponent<Renderer>();
        if (r && footprintMaterial)
        {
            r.sharedMaterial = footprintMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
        var c = foot.GetComponent<Collider>();
        if (c)
        {
            c.enabled = false;
            Destroy(c);
        }
    }
}
}}
