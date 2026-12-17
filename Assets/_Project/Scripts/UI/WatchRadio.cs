using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class WatchRadio : MonoBehaviour
    {
        static readonly string[] Calls={"Standing by","Request device guidance","Moving quietly","Returning to the tower"};
        CoastClient client;
        Text label;
        RectTransform panel;
        int selected;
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
            if(keys!=null)
            {
                if(!string.IsNullOrEmpty(room.pending))
                {
                    if(keys.f6Key.wasPressedThisFrame)client.Command("approve",target:room.pending);
                    if(keys.f7Key.wasPressedThisFrame)client.Command("deny",target:room.pending);
                }
                else if(keys.f7Key.wasPressedThisFrame && incoming!=null && !incoming.acknowledged)
                    client.Command("ack",target:incoming.id.ToString());
                if(keys.f8Key.wasPressedThisFrame)client.Command(room.distress=="clear"?"sos":"resolve");
                if(keys.f9Key.wasPressedThisFrame)selected=(selected+1)%Calls.Length;
                if(keys.f3Key.wasPressedThisFrame && client.Assisted)client.Command("radio",Calls[selected]);
            }
            if(Time.unscaledTime<refresh)return;
            refresh=Time.unscaledTime+.25f;
            label.text=!string.IsNullOrEmpty(room.pending)?room.pending+" requests access   ·   F6 Approve    F7 Deny":
                !client.Assisted?"Coastguard   /   "+room.code+"   ·   Waiting for operator":
                $"COASTGUARD   /   {room.@operator}      F8 Distress · {room.distress}\n"+
                (incoming==null?"Radio clear":incoming.text+(incoming.acknowledged?"  ✓":"  [F7 Ack]"))+
                "\nF9 Cycle    F3 Send · "+Calls[selected];
        }
    }
}
