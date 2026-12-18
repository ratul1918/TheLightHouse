using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class WatchRadio : MonoBehaviour
    {
        static readonly string[] Calls={"Standing by","Request device guidance","Moving quietly","Returning to the tower"};
        [SerializeField] Vector2 nightChannelSpan = new(.38f,.79f);
        CoastClient client;
        Text label;
        RectTransform panel;
        static readonly string[] Needs={"Distress","Navigation","Low health","Generator failure","Low charge","Device"};
        int selected,need,lastMessage;
        string channel;
        float refresh;
        void Start()
        {
            client=GetComponent<CoastClient>();
            var canvas=DeviceSkin.Canvas(transform,"Watch radio",95);
            panel=DeviceSkin.Rect(canvas,"Watch channel",new(.5f,1),new(.5f,1),new(-274,-133),new(274,-15));
            DeviceSkin.Plate(panel,DeviceSkin.Midnight);
            panel.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            label=DeviceSkin.Label(DeviceSkin.Rect(panel,"Transmission",new(.03f,.04f),new(.97f,.96f)),"",17,DeviceSkin.Bone);
            label.supportRichText=false;
            panel.gameObject.SetActive(false);
        }
        void Update()
        {
            var room=client.State;
            bool visible=room!=null && room.kind=="companion" && room.owner==client.User &&
                SceneManager.GetActiveScene().name.StartsWith("Act") && !(CinematicView.Current && CinematicView.Current.Busy) && Time.timeScale>0;
            if(panel.gameObject.activeSelf!=visible)panel.gameObject.SetActive(visible);
            if(!visible)return;
            var keys=Keyboard.current;
            var messages=room.messages;
            var incoming=messages==null?null:System.Array.Find(messages,m=>m.sender!=client.User && !m.acknowledged) ??
                System.Array.FindLast(messages,m=>m.sender!=client.User);
            if(channel!=room.code){lastMessage=0;channel=room.code;}
            if(incoming!=null && incoming.id>lastMessage){
                lastMessage=incoming.id;
                if(!incoming.acknowledged && Camera.main)
                    GameEvents.RaiseAudioCue(new("device.radio",Camera.main.transform.position,.35f,1f));
            }
            if(keys!=null)
            {
                if(!string.IsNullOrEmpty(room.pending))
                {
                    if(keys.f6Key.wasPressedThisFrame)client.Command("approve",target:room.pending);
                    if(keys.f7Key.wasPressedThisFrame)client.Command("deny",target:room.pending);
                }
                else if(keys.f7Key.wasPressedThisFrame && incoming!=null && !incoming.acknowledged)
                    client.Command("ack",target:incoming.id.ToString());
                if(keys.f2Key.wasPressedThisFrame)need=(need+1)%Needs.Length;
                if(keys.f8Key.wasPressedThisFrame && client.Assisted)
                    client.Command(room.distress=="clear"?"sos":"resolve",target:Needs[need]);
                if(keys.f6Key.wasPressedThisFrame && client.Assisted && keys.shiftKey.isPressed)
                    client.Command("disconnect");
                if(keys.f9Key.wasPressedThisFrame)selected=(selected+1)%Calls.Length;
                if(keys.f3Key.wasPressedThisFrame && client.Assisted)client.Command("radio",Calls[selected]);
            }
            if(Time.unscaledTime<refresh)return;
            refresh=Time.unscaledTime+.25f;
            if(MiniGameScreen.IsOpen){
                panel.anchorMin=panel.anchorMax=new Vector2(.5f,1f);
                panel.sizeDelta=new Vector2(900,32);
                panel.anchoredPosition=new Vector2(0,-16);
                label.text=incoming==null?"COASTGUARD  /  F2 category    F8 request    F7 acknowledge":
                    "COASTGUARD  /  "+incoming.text+(incoming.acknowledged?"  ✓":"   F7 acknowledge");
                return;
            }
            bool night = SceneManager.GetActiveScene().name == "Act2";
            float center = night ? (nightChannelSpan.x + nightChannelSpan.y) * .5f : .5f;
            panel.anchorMin = panel.anchorMax = new Vector2(center, 1f);
            float width = night ? ((RectTransform)panel.parent).rect.width * (nightChannelSpan.y - nightChannelSpan.x) : 548;
            panel.sizeDelta=new Vector2(width,118);
            panel.anchoredPosition=new Vector2(0,-74);
            label.text=!string.IsNullOrEmpty(room.pending)?room.pending+" requests access   ·   F6 Approve    F7 Deny":
                !client.Assisted?"Coastguard   /   "+room.code+"   ·   Waiting for operator":
                $"{(client.Live?"LIVE":"RECONNECTING")} / {room.@operator}   F2 {(room.distress=="clear"?Needs[need]:room.incident)}   F8 {room.distress}\n"+
                (incoming==null?room.response ?? "Radio clear":night && incoming.acknowledged?"Message acknowledged":incoming.text+(incoming.acknowledged?"  ✓":"  [F7 Ack]"))+
                "\nF9 Cycle   F3 Send · "+Calls[selected];
        }
    }
}
