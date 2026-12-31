using UnityEngine;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    /// <summary>The coast behind the account gate. The sea, the sky and the lamp keep moving while the keeper signs in.</summary>
    internal sealed class AccountAtmosphere : MonoBehaviour
    {
        RawImage coast;
        Texture2D vignette;
        Material sea;
        float clock, sweep = 3.5f;
        [SerializeField, Min(2)] float turnSeconds = 14;
        static readonly int Clock = Shader.PropertyToID("_Clock"), Sweep = Shader.PropertyToID("_Sweep"), Swell = Shader.PropertyToID("_Swell");

        void OnRectTransformDimensionsChange()
        {
            if(!coast || !coast.texture) return;
            var size=((RectTransform)transform).rect.size;
            if(size.y<=0 || size.x<=0) return;
            float ratio=size.x*coast.texture.height/(size.y*coast.texture.width);
            float w=Mathf.Min(1,ratio), h=Mathf.Min(1,1/ratio);
            coast.uvRect=new Rect(.76f*(1-w),1-h,w,h);
        }

        internal void Build(RectTransform frame)
        {
            var backdrop=Rect(frame,"Station backdrop",Vector2.zero,Vector2.one);
            backdrop.SetAsFirstSibling();
            coast=backdrop.gameObject.AddComponent<RawImage>();
            var living=Resources.Load<Material>("Interface/LivingCoast");
            var night=living && living.shader.isSupported?Resources.Load<Texture2D>("Interface/WatchCoastNight"):null;
            // The still painting stands in where the moving one cannot run.
            coast.texture=night?night:Resources.Load<Texture2D>("Interface/WatchCoast");
            if(night)
            {
                sea=new Material(living);
                coast.material=sea;
                clock=Random.Range(20f,600f);
            }
            coast.raycastTarget=false;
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
                tint.a=Mathf.Clamp01(side*.46f+lower*.26f+border*.14f);
                pixels[y*256+x]=tint;
            }
            vignette.SetPixels32(pixels);
            vignette.Apply(false,true);
            wash.texture=vignette;
        }

        void Update()
        {
            if(!sea) return;
            bool calm=GameSettingsManager.Instance?.CurrentOptions.motionSicknessReduction==true;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            clock+=dt*(calm?.35f:1);
            // Reduced motion rests the lamp where the painting had it.
            sweep=calm?Mathf.PI:Mathf.Repeat(sweep+dt*2*Mathf.PI/turnSeconds,2*Mathf.PI);
            sea.SetFloat(Clock,clock);
            sea.SetFloat(Sweep,sweep);
            sea.SetFloat(Swell,calm?.4f:1);
        }

        void OnDestroy()
        {
            if(vignette) Destroy(vignette);
            if(sea) Destroy(sea);
        }
    }
}
