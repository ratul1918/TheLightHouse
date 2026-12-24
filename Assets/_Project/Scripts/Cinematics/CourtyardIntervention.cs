using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    // A short reverse angle on the live lure. No second listener or input ownership.
    internal sealed class CourtyardIntervention : MonoBehaviour
    {
        [SerializeField,Min(1)] float distance=4.4f;
        [SerializeField,Min(.1f)] float ease=.38f;
        [SerializeField,Min(1)] float maxSeconds=10;
        [SerializeField,Min(.5f)] float aftermath=2.3f;
        [SerializeField,Min(1)] float lift=2.3f;
        [SerializeField,Min(0)] float bounceIntensity=2.4f;
        [SerializeField,Min(1)] float bounceRange=5.8f;
        [SerializeField] Color moonBounce=new(.68f,.82f,1f);
        Light bounce;
        [SerializeField] Vector3 westShore=new(-14f, .2f, -31f);
        [SerializeField] Vector3 shoreOffset=new(1,2.3f,6.5f);
        [SerializeField,Min(0)] float approachDelay=3.5f;
        [SerializeField,Min(1)] float retreatTimeout=24f;
        [SerializeField] Vector3 shoreWindow=new(5.6f,1.65f,4f);
        DrownedFigure[] returning;
        float waiting;
        [SerializeField,Min(1)] float shoreSeconds=8;
        bool shore;
        Camera shot;
        RawImage picture;
        RenderTexture target;
        Transform subject;
        float time, end;
        Vector3 axis, lead;
        [SerializeField,Min(1)] float pairRange=6;
        [SerializeField,Min(.1f)] float followResponse=4;
        DrownedFigure[] crowd;
        DrownedFigure partner;
        float reframeAt;

        internal void Shore(bool dawn)
        {
            shore=true;
            if(dawn) returning=FindObjectsByType<DrownedFigure>();
            else time=-approachDelay;
            end=shoreSeconds;
            subject=transform;
        }

        internal void Follow(Transform crane)
        {
            subject=crane;
            crowd=FindObjectsByType<DrownedFigure>();
            end=maxSeconds;
            axis=Vector3.back;
            GameEvents.StoryBeatTriggered+=Beat;
        }

        void Beat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A5-B03") { end=Mathf.Min(end,time+aftermath); }
            if(e.Id=="A5-B04") Destroy(this);
        }

        void Begin()
        {
            var canvas=DeviceSkin.Canvas(transform,"Courtyard",79);
            var bounds=shore
                ? DeviceSkin.Rect(canvas,"West shallows",new(.5f,1),new(.5f,1),new(-220,-192),new(220,-20))
                : DeviceSkin.Rect(canvas,"Crane",Vector2.zero,Vector2.one,new(0,218),default);
            var edge=bounds.gameObject.AddComponent<RectMask2D>();
            edge.softness=shore ? new Vector2Int(76,44) : new Vector2Int(140,118);
            picture=DeviceSkin.Rect(bounds,"Through the mist",Vector2.zero,Vector2.one,default,default).gameObject.AddComponent<RawImage>();
            picture.raycastTarget=false;
            target=new RenderTexture(shore?512:1024,shore?200:400,24,RenderTextureFormat.ARGB32);
            picture.texture=target;
            shot=new GameObject("Courtyard lens").AddComponent<Camera>();
            shot.transform.SetParent(transform,false);
            bounce=new GameObject("Courtyard moon bounce").AddComponent<Light>();
            bounce.transform.SetParent(shot.transform,false);
            bounce.type=LightType.Point;
            bounce.color=moonBounce;
            bounce.shadows=LightShadows.None;
            bounce.range=bounceRange;
            shot.targetTexture=target;
            shot.fieldOfView=43;
            shot.nearClipPlane=.09f;
            shot.farClipPlane=110;
            shot.depth=-20;
            var eye=CinematicView.Current ? CinematicView.Current.Eye : Camera.main;
            if(eye) shot.cullingMask=eye.cullingMask & ~(1<<5);
        }

        bool InFrame()
        {
            foreach(var figure in returning)
            {
                if(!figure || !figure.isActiveAndEnabled) continue;
                var offset=figure.transform.position-westShore;
                if(Mathf.Abs(offset.x)<shoreWindow.x && Mathf.Abs(offset.z)<shoreWindow.z &&
                    Mathf.Abs(offset.y)<shoreWindow.y) return true;
            }
            return false;
        }

        void LateUpdate()
        {
            if(!subject || time>=end) { Destroy(this); return; }
            if(returning!=null && !shot)
            {
                waiting+=Time.deltaTime;
                if(waiting>=retreatTimeout) { Destroy(this); return; }
                if(!InFrame()) return;
            }
            time+=Time.deltaTime;
            if(time<0) return;
            if(!shore && !MiniGameScreen.IsOpen)
            {
                if(shot) { shot.enabled=bounce.enabled=picture.enabled=false; }
                return;
            }
            if(!shot) Begin();
            shot.enabled=bounce.enabled=picture.enabled=true;
            if(shore)
            {
                shot.transform.SetPositionAndRotation(westShore+shoreOffset,Quaternion.LookRotation(-shoreOffset));
                float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(time,end-time)/ease));
                bounce.transform.position=westShore+Vector3.up*2;
                bounce.range=bounceRange*1.7f;
                bounce.intensity=bounceIntensity*blend;
                picture.color=new Color(1,1,1,blend);
                return;
            }
            var focus=subject.position+Vector3.up;
            if (time>=reframeAt)
            {
                reframeAt=time+.3f;
                float best=pairRange*pairRange;
                partner=null;
                foreach (var candidate in crowd)
                {
                    if(!candidate || !candidate.isActiveAndEnabled) continue;
                    var offset=candidate.transform.position-subject.position;
                    if(offset.sqrMagnitude>=best || Mathf.Abs(offset.y)>1 ||
                       Physics.Linecast(focus,focus+offset,CollisionLayers.PlayerClearanceMask,QueryTriggerInteraction.Ignore)) continue;
                    partner=candidate;
                    best=offset.sqrMagnitude;
                }
            }
            var pair=partner ? Vector3.ClampMagnitude(partner.transform.position-subject.position,pairRange) : Vector3.zero;
            float blendPair=1-Mathf.Exp(-followResponse*Time.deltaTime);
            lead=Vector3.Lerp(lead,pair*.45f,blendPair);
            focus+=lead;
            var sight=axis*(distance+lead.magnitude*.62f)+Vector3.up*lift;
            float length=sight.magnitude;
            var dir=sight/length;
            if(Physics.SphereCast(focus,.16f,dir,out var hit,length,CollisionLayers.PlayerClearanceMask,QueryTriggerInteraction.Ignore))
                length=Mathf.Max(.2f,hit.distance-.08f);
            var point=focus+dir*length;
            shot.transform.SetPositionAndRotation(point,Quaternion.LookRotation(focus-point));
            float fade=Mathf.Clamp01(Mathf.Min(time,end-time)/ease);
            float opacity=Mathf.SmoothStep(0,1,fade)*Mathf.InverseLerp(.7f,1.6f,length);
            bounce.transform.position=Vector3.Lerp(focus,point,.32f)+Vector3.up+shot.transform.right;
            bounce.intensity=bounceIntensity*opacity*(1+lead.magnitude*.32f);
            picture.color=new Color(1,1,1,opacity);
        }

        void OnDestroy()
        {
            GameEvents.StoryBeatTriggered-=Beat;
            if(picture && picture.canvas) Destroy(picture.canvas.gameObject);
            if(shot) { shot.targetTexture=null;Destroy(shot.gameObject); }
            if(target) { target.Release();Destroy(target); }
        }
    }
}
