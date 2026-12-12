using UnityEngine;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    internal sealed class AccountAtmosphere : MonoBehaviour
    {
        [SerializeField, Range(.5f,1f)] float portraitHeight=.93f;
        RectTransform portrait;
        Texture2D vignette;

        void OnRectTransformDimensionsChange()
        {
            if(!portrait) return;
            var size=((RectTransform)transform).rect.size;
            float height=Mathf.Min(size.y*portraitHeight,size.x*.56f);
            portrait.sizeDelta=new(height*.75f,height);
            portrait.anchoredPosition=new(height*.115f,-height*.1f);
        }

        internal void Build(RectTransform frame)
        {
            var backdrop=Rect(frame,"Station backdrop",Vector2.zero,Vector2.one);
            backdrop.SetAsFirstSibling();
            portrait=Rect(backdrop,"Thomas Crane",Vector2.right,Vector2.right);
            portrait.pivot=Vector2.right;
            var crane=portrait.gameObject.AddComponent<CranePortrait>();
            crane.texture=Resources.Load<Texture2D>("Interface/CranePortrait");
            crane.raycastTarget=false;
            crane.color=new Color(.83f,.93f,1f,.95f);
            OnRectTransformDimensionsChange();
            var wash=Rect(backdrop,"Sea fret",Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();
            wash.raycastTarget=false;
            vignette=new Texture2D(256,144,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[256*144];
            for(int y=0;y<144;y++)
            for(int x=0;x<256;x++)
            {
                float u=x/255f, v=y/143f;
                float fog=Mathf.PerlinNoise(u*7,v*12);
                float side=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.65f,u+.05f*fog));
                float lower=1-Mathf.SmoothStep(0,1,v*2.45f);
                float border=Mathf.Pow(Mathf.Abs(2*u-1),6);
                var tint=Color.Lerp(new Color32(2,7,11,255),new Color32(13,30,34,255),fog*(1-lower));
                tint.a=Mathf.Clamp01(.06f+side*.86f+lower*.85f+border*.26f);
                pixels[y*256+x]=tint;
            }
            vignette.SetPixels32(pixels);
            vignette.Apply(false,true);
            wash.texture=vignette;
            var quote=Rect(backdrop,"Warning",Vector2.right,Vector2.right,new(-1000,104),new(-114,173));
            Label(quote,"Never answer the singing.",39,Bone,TextAnchor.MiddleRight,true);
            Label(Rect(backdrop,"Source",Vector2.right,Vector2.right,new(-850,66),new(-116,105)),
                "T H E   B O A T M A N",19,Brass,TextAnchor.MiddleRight);
        }

        void OnDestroy(){ if(vignette) Destroy(vignette); }
    }
}
