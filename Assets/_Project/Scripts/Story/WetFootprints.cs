using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse {
public sealed class WetFootprints : MonoBehaviour, IInteractable {
[SerializeField] string prompt="Inspect footprints";
[SerializeField] Vector3 focusSize = new(.45f, .10f, .50f);
BoxCollider focus;
internal Transform LastPrint => focus ? focus.transform : transform;
bool revealed;
public string Prompt=>focus && focus.enabled ? prompt : null;
public bool RequiresHold=>false;
void OnEnable()=>GameEvents.StoryBeatTriggered+=Beat;
void OnDisable()
{
    GameEvents.StoryBeatTriggered -= Beat;
    FinishTrail();
}
void Beat(StoryBeatTriggeredEvent beat)
{
    if (beat.Id != "A2-B02") return;
    bool fresh = !revealed;
    RestoreFocus();
    if (fresh && prints.Length > 0) sequence = StartCoroutine(Walk());
}
internal void RestoreFocus()
{
    FinishTrail();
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
[SerializeField, Min(1)] float inspectionDistance=4;
[SerializeField, Range(.5f,1)] float inspectionAlignment=.94f;
FlashlightController torch;
Transform eye;
float inspectAt;
void Update()
{
    if(!focus || !focus.enabled || Time.time<inspectAt || Time.timeScale==0)return;
    inspectAt=Time.time+.15f;
    if(!eye && Camera.main is {} camera)eye=camera.transform;
    if(!torch && eye)torch=eye.GetComponentInParent<FirstPersonController>()?.GetComponentInChildren<FlashlightController>(true);
    if(!eye || !torch || !torch.IsOn)return;
    Vector3 start=transform.TransformPoint(FootPosition(0));
    if(Lit(start))WatchLog.Current?.Track(true);
    else if(Lit(LastPrint.position))WatchLog.Current?.Track(false);
}
bool Lit(Vector3 point)
{
    Vector3 ray=point-eye.position;
    return ray.sqrMagnitude<=inspectionDistance*inspectionDistance &&
        Vector3.Dot(eye.forward,ray.normalized)>=inspectionAlignment &&
        !Physics.Linecast(eye.position,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
}
internal bool OwnsFocus(Collider collider) => isActiveAndEnabled && focus == collider && focus.enabled;
public void Interact()
{
    if (!focus || !focus.enabled) return;
    FinishTrail();
    focus.enabled = false;
    GameEvents.RaiseStorySignal("footprints");
}
public void StopInteract(){}
[SerializeField, Min(.05f)] float stepSeconds = .39f;
[SerializeField, Range(0,1)] float stepGain = .46f;
Renderer[] prints;
Coroutine sequence;

IEnumerator Walk()
{
    foreach (var print in prints) print.enabled = false;
    var pause = new WaitForSeconds(stepSeconds);
    for (int i = 0; i < prints.Length; i++)
    {
        prints[i].enabled = true;
        float gain = stepGain * (GameSettingsManager.Instance?.CurrentOptions?.footstepsVolume ?? 1f);
        GameEvents.RaiseAudioCue(new(i % 2 == 0 ? "footstep.water.walk.01" : "footstep.water.walk.02",
            prints[i].transform.position, gain, .88f));
        yield return pause;
    }
    sequence = null;
}

void FinishTrail()
{
    if (sequence == null) return;
    StopCoroutine(sequence);
    sequence = null;
    foreach (var print in prints) if (print) print.enabled = true;
}

[SerializeField, Min(1)] int count=8;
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

    prints = new Renderer[count];
    for (int i = 0; i < count; i++)
    {
        var foot = GameObject.CreatePrimitive(PrimitiveType.Quad);
        foot.name = $"WetFootprint_{i + 1}";
        foot.transform.SetParent(transform, false);
        foot.transform.localPosition = FootPosition(i);
        foot.transform.localRotation = Quaternion.Euler(90f, (i % 2 == 0 ? 5f : -8f), 0f);
        foot.transform.localScale = new Vector3(width, length, 1f);
        var r = prints[i] = foot.GetComponent<Renderer>();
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
