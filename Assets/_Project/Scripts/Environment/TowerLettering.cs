using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    internal static class TowerLettering
    {
        internal static void Install(Font font)
        {
            if(!font) return;
            Stamp("Floor 1 Door Lintel","G   •   ENTRY",font);
            Stamp("Floor 2 Door Lintel","1   •   STUDY",font);
            Stamp("Floor 3 Door Lintel","2   •   QUARTERS",font);
        }

        static void Stamp(string name,string words,Font font)
        {
            var beam=GameObject.Find(name);
            if(!beam || beam.transform.Find("Landing stencil"))return;
            foreach(int side in new[]{-1,1})
            {
                var label=new GameObject("Landing stencil",typeof(TextMesh));
                var t=label.transform;
                t.SetParent(beam.transform,false);
                t.localPosition=new(0,0,side*.518f);
                t.localRotation=Quaternion.Euler(0,side==1?180:0,0);
                var scale=beam.transform.lossyScale;
                t.localScale=new(1/scale.x,1/scale.y,1/scale.z);
                var text=label.GetComponent<TextMesh>();
                text.font=font;
                text.anchor=TextAnchor.MiddleCenter;
                text.alignment=TextAlignment.Center;
                text.fontSize=60;
                text.characterSize=.017f;
                text.color=new Color32(231,209,161,255);
                text.text=words;
                var r=label.GetComponent<MeshRenderer>();
                r.sharedMaterial=font.material;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=false;
            }
        }
    }
}
