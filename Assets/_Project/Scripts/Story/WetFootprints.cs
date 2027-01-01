using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse {
public sealed class WetFootprints : MonoBehaviour, IInteractable {
[SerializeField] string prompt="Look at the wet footprints";
[SerializeField, Min(.5f)] float endRadius=1.8f;
[Tooltip("Looking at any of the prints is enough. Width, height and the room past the first and last.")]
[SerializeField] Vector3 reach = new(1.1f, .30f, .45f);
BoxCollider focus;
internal Transform LastPrint => focus ? focus.transform : transform;
bool revealed;
public string Prompt=>focus && focus.enabled ? prompt : null;
internal bool NearEnd => eye && focus && Vector3.ProjectOnPlane(eye.position - focus.ClosestPoint(eye.position), Vector3.up).sqrMagnitude < endRadius * endRadius;
internal bool TorchOn => torch && torch.IsOn;
[SerializeField, Range(0,1)] float glint = .24f;
[Tooltip("Wet stone still shines a little when the torch is off or looks elsewhere.")]
[SerializeField, Range(0,1)] float damp = .16f;
[SerializeField, Min(.5f)] float printSize = 1.25f;
MaterialPropertyBlock sheen;
bool[] highlighted;
void Illuminate(int i, bool lit)
{
    if (highlighted[i] == lit) return;
    highlighted[i] = lit;
    var surface = prints[i];
    if (!footprintMaterial) return;
    sheen ??= new MaterialPropertyBlock();
    var property = footprintMaterial.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
    if (!footprintMaterial.HasProperty(property)) return;
    var tint = footprintMaterial.GetColor(property);
    var reflection = new Color(.62f,.69f,.69f,Mathf.Min(1,tint.a*1.1f));
    sheen.SetColor(property, Color.Lerp(tint, reflection, lit ? glint * 2.5f : damp));
    surface.SetPropertyBlock(sheen);
}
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
internal void RestoreInspected()
{
    RestoreFocus();
    focus.enabled = false;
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
    float trail = Mathf.Max(0, count - 1) * spacing;
    focus.size = new(reach.x, reach.y, trail + reach.z * 2);
    focus.center = new(-target.transform.localPosition.x, reach.y * .5f, -trail * .5f);
}
[SerializeField, Min(1)] float inspectionDistance=4;
[SerializeField, Range(.5f,1)] float inspectionAlignment=.94f;
const float Widest=.87f;
FlashlightController torch;
Transform eye;
float inspectAt;
void Update()
{
    if(!focus || !focus.enabled || Time.time<inspectAt || Time.timeScale==0)return;
    inspectAt=Time.time+.15f;
    if(!eye && Camera.main is {} camera)eye=camera.transform;
    if(!torch && eye)torch=eye.GetComponentInParent<FirstPersonController>()?.GetComponentInChildren<FlashlightController>(true);
    for (int i=0; i<prints.Length; i++)
        Illuminate(i, eye && TorchOn && prints[i].enabled && Lit(prints[i].transform.position));
    if(!eye || !TorchOn)return;
    if(highlighted[0])WatchLog.Current?.Track(true);
    else if(highlighted[^1])WatchLog.Current?.Track(false);
}
bool Lit(Vector3 point)
{
    Vector3 ray=point-eye.position;
    return ray.sqrMagnitude<=inspectionDistance*inspectionDistance &&
        Vector3.Dot(eye.forward,ray.normalized)>=Mathf.Min(inspectionAlignment,Widest) &&
        !Physics.Linecast(eye.position,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
}
internal bool OwnsFocus(Collider collider) => isActiveAndEnabled && focus == collider && focus.enabled;
public void Interact()
{
    if (!focus || !focus.enabled) return;
    FinishTrail();
    for (int i=0; i<prints.Length; i++) Illuminate(i,false);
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

[Tooltip("Silt and salt dry pale on the black stone, so the prints read before the torch finds them.")]
[SerializeField] Color silt = new(.44f, .52f, .53f, .74f);
[SerializeField, Range(0,.2f)] float ownLight = .035f;
Material wet;
void OnDestroy() { if (wet) Destroy(wet); }
// The painted boot fills a square. These prints have their own bare shape, so they take only its wetness.
Material Wet(Material source)
{
    wet = new Material(source) { name = "Wet sole", hideFlags = HideFlags.HideAndDontSave };
    foreach (var map in new[] { "_BaseMap", "_MainTex", "_BumpMap" }) if (wet.HasProperty(map)) wet.SetTexture(map, null);
    wet.DisableKeyword("_NORMALMAP");
    wet.SetColor("_BaseColor", silt);
    if (wet.HasProperty("_EmissionColor"))
    {
        wet.EnableKeyword("_EMISSION");
        wet.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        wet.SetColor("_EmissionColor", silt * ownLight);
    }
    return wet;
}

public void Reveal()
{
    if (revealed) return;
    revealed = true;
    if (!footprintMaterial)
    {
        footprintMaterial = PlayerKit.Current ? PlayerKit.Current.footprint : null;
    }

    if (footprintMaterial && footprintMaterial.HasProperty("_BaseColor")) footprintMaterial = Wet(footprintMaterial);
    highlighted = new bool[count];
    prints = new Renderer[count];
    for (int i = 0; i < count; i++)
    {
        var foot = GameObject.CreatePrimitive(PrimitiveType.Quad);
        foot.name = $"WetFootprint_{i + 1}";
        foot.transform.SetParent(transform, false);
        foot.transform.localPosition = FootPosition(i);
        foot.transform.localRotation = Quaternion.Euler(90f, (i % 2 == 0 ? 5f : -8f), 0f);
        float heel = printSize;
        foot.transform.localScale = new Vector3(width*heel, length*heel, 1f);
        foot.GetComponent<MeshFilter>().sharedMesh = HarrowJoinery.Sole(i % 2 == 0);
        var r = prints[i] = foot.GetComponent<Renderer>();
        if (r && footprintMaterial)
        {
            r.sharedMaterial = footprintMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
        highlighted[i] = true;
        Illuminate(i, false);
        var c = foot.GetComponent<Collider>();
        if (c)
        {
            c.enabled = false;
            Destroy(c);
        }
    }
}
}}
