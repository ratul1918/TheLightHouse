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
        readonly Image scrim;
        internal WatchInstrument(RectTransform canvas,RectTransform frame,Image backdrop,
            ArcadeBoard board,Text objective,Text resource,Text status,Text controls,RectTransform commands)
        {
            scrim=backdrop;
            scrim.color=Color.clear;
            caseRoot=(RectTransform)frame.parent;
            bar=Rect(canvas,"Dynamo console",new(.5f,0),new(.5f,0),new(-598,9),new(598,222));
            Plate(bar,new Color32(5,13,17,238),true);
            Plate(Rect(bar,"Brass lip",Vector2.up,Vector2.one,new(0,-2)),Brass);
            parts=new[]{(RectTransform)board.transform.parent,objective.rectTransform,
                resource.rectTransform,status.rectTransform,controls.rectTransform,commands};
            layout=new (Transform,Vector2,Vector2,Vector2,Vector2)[parts.Length];
            Move(0,8,6,486,206);
            Move(1,508,166,1184,206);
            Move(2,508,134,1184,166);
            Move(3,508,95,1184,134);
            Move(4,508,59,1184,95);
            Move(5,189,9,1179,54);
            caseRoot.gameObject.SetActive(false);
        }

        void Move(int i,int x,int y,int right,int top)
        {
            var part=parts[i];
            layout[i]=(part.parent,part.anchorMin,part.anchorMax,part.offsetMin,part.offsetMax);
            part.SetParent(bar,false);
            part.anchorMin=part.anchorMax=Vector2.zero;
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
            scrim.color=new(0,0,0,.63f);
            caseRoot.gameObject.SetActive(true);
            Object.Destroy(bar.gameObject);
        }
    }
}
