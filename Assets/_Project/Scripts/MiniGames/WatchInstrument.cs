using UnityEngine;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    // Reuse the original board and input targets. Nothing here drives the dynamo.
    internal sealed class WatchInstrument
    {
        readonly RectTransform bar;
        readonly RectTransform[] parts;
        readonly RectTransform caseRoot;
        readonly (Transform parent,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi)[] layout;
        readonly Image scrim, charge, stamina;
        readonly Text reserve;
        readonly TextAnchor alignment;
        readonly Text title;
        readonly Image threshold;
        float lastLevel = -1, trendUntil;
        int direction, shownDirection=-2, shownLevel=-1, shownLimit=-1;
        internal WatchInstrument(RectTransform canvas,RectTransform frame,Image backdrop,
            ArcadeBoard board,Text objective,Text resource,Text status,Text controls,RectTransform commands)
        {
            scrim=backdrop;
            scrim.color=Color.clear;
            caseRoot=(RectTransform)frame.parent;
            bar=Rect(canvas,"Dynamo console",Vector2.zero,Vector2.one);
            title=objective;
            alignment=title.alignment;
            title.alignment=TextAnchor.MiddleCenter;
            var ink=new Color32(6,15,19,209);
            // Keep charge, remaining time, the stroke and the release button in
            // reading order. Leave the light and the player's hands unobstructed.
            var meters=Rect(bar,"Flywheel",Vector2.zero,Vector2.zero,new(28,14),new(422,474));
            Plate(meters,ink,false,true);
            Label(Rect(meters,"Watch",Vector2.zero,Vector2.zero,new(14,417),new(380,453)),
                "KEEP THE BEACON POWERED",22,Bone,TextAnchor.MiddleCenter);
            charge=Gauge(meters,300,Brass);
            threshold=Plate(Rect(charge.transform.parent as RectTransform,"Minimum",new(.35f,0),new(.35f,1),new(-2,-4),new(2,4)),Bone);
            threshold.raycastTarget=false;
            stamina=Gauge(meters,56,Success);
            reserve=Label(Rect(meters,"Stamina",Vector2.zero,Vector2.zero,new(16,62),new(375,88)),"",18,Bone);
            parts=new[]{(RectTransform)board.transform.parent,objective.rectTransform,
                resource.rectTransform,status.rectTransform,controls.rectTransform,commands};
            layout=new (Transform,Vector2,Vector2,Vector2,Vector2)[parts.Length];
            Move(0,Vector2.zero,29,140,421,300);
            Move(1,Vector2.zero,36,398,414,431);
            Move(2,Vector2.zero,44,324,413,356);
            Move(3,Vector2.zero,37,358,413,398);
            Move(4,Vector2.zero,44,104,412,139);
            // The two live actions span .666..1 of the original command row.
            Move(5,Vector2.zero,-736,21,414,64);
            caseRoot.gameObject.SetActive(false);
        }

        static Image Gauge(RectTransform panel,int y,Color tint)
        {
            var track=Rect(panel,"Range",Vector2.zero,Vector2.zero,new(16,y),new(378,y+6));
            Plate(track,Slate);
            return Plate(Rect(track,"Level",Vector2.zero,Vector2.one),tint);
        }

        int shownEnergy = -1;
        internal void Refresh(CrankStation station, int minimum, Text readout)
        {
            float level=Mathf.Clamp01(station.Charge);
            if(lastLevel>=0 && Mathf.Abs(level-lastLevel)>.0001f)
            {
                direction=level>lastLevel ? 1 : -1;
                trendUntil=Time.time+.4f;
            }
            else if(Time.time>=trendUntil) direction=0;
            lastLevel=level;
            int percent=Mathf.FloorToInt(level*100);
            bool safe=percent>=minimum;
            if(percent!=shownLevel || minimum!=shownLimit || direction!=shownDirection)
            {
                string trend=direction>0 ? "↑" : direction<0 ? "↓" : "–";
                string state=safe ? "Safe" : percent<minimum/2 ? "Critical" : "Low";
                readout.text=$"Charge {percent}% {trend}  ·  Min {minimum}%  ·  {state}";
                readout.color=charge.color=safe ? Success : percent<minimum/2 ? Error : Brass;
                shownLevel=percent;
                shownDirection=direction;
                shownLimit=minimum;
                var x=Mathf.Clamp01(minimum*.01f);
                threshold.rectTransform.anchorMin=new(x,0);
                threshold.rectTransform.anchorMax=new(x,1);
            }
            charge.rectTransform.anchorMax=new(level,1);
            stamina.rectTransform.anchorMax=new(Mathf.Clamp01(station.StaminaFraction),1);
            stamina.color=station.StaminaFraction<.2f ? Error : Success;
            int energy = Mathf.RoundToInt(station.StaminaFraction * 100);
            if (shownEnergy != energy)
            {
                shownEnergy = energy;
                reserve.text = $"Stamina    {energy}%";
            }
        }

        void Move(int i,Vector2 anchor,int x,int y,int right,int top)
        {
            var part=parts[i];
            layout[i]=(part.parent,part.anchorMin,part.anchorMax,part.offsetMin,part.offsetMax);
            part.SetParent(bar,false);
            part.anchorMin=part.anchorMax=anchor;
            part.offsetMin=new(x,y);
            part.offsetMax=new(right,top);
        }

        internal void Restore()
        {
            for(int i=0;i<parts.Length;i++)
            {
                var r=parts[i];
                var old=layout[i];
                r.SetParent(old.parent,false);
                r.anchorMin=old.min;
                r.anchorMax=old.max;
                r.offsetMin=old.lo;
                r.offsetMax=old.hi;
            }
            title.alignment=alignment;
            scrim.color=new(0,0,0,.63f);
            caseRoot.gameObject.SetActive(true);
            Object.Destroy(bar.gameObject);
        }
    }
}
