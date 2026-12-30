using UnityEngine;
using UnityEngine.InputSystem;
namespace TheLightHouse
{
 public sealed class AccessibilityOptions:MonoBehaviour
 {
  [SerializeField] bool reduceStormVisuals=true;
  [SerializeField] InputActionAsset inputActions;
  InputAction toggle;
  public bool Reduced=>reduceStormVisuals;
  public void SetReduced(bool value)=>reduceStormVisuals=value;
  void Awake(){useGUILayout=false;if(inputActions)toggle=inputActions.FindAction("Player/StormAccessibility");}
  void OnEnable()=>toggle?.Enable();
  void OnDisable()=>toggle?.Disable();
  void Update()
  {
   if(toggle==null||!toggle.WasPressedThisFrame())return;
   reduceStormVisuals=!reduceStormVisuals;
   noticeUntil=Time.unscaledTime+2.5f;
  }
  // The setting lives in Settings. Only confirm a key press, never sit over the storm.
  float noticeUntil;
  GUIStyle notice;
  void OnGUI()
  {
   if(Time.unscaledTime>=noticeUntil)return;
   notice??=new GUIStyle(GUI.skin.label);
   notice.fontSize=Mathf.RoundToInt(Screen.height*.018f);
   GUI.Label(new Rect(Screen.width*.025f,Screen.height*.45f,Screen.width*.4f,Screen.height*.04f),
    reduceStormVisuals?"Lightning and rain reduced":"Full lightning and rain",notice);
  }
 }
}
