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
        [SerializeField,Range(0,1)] float subjectFill=.67f;
        [SerializeField,Range(1,3)] float moonGain=2.25f;
        [SerializeField,Range(0,1)] float coverage=.64f;
        [SerializeField,Min(1)] float pairRange=6;
        [SerializeField,Min(.1f)] float followResponse=4;
        [SerializeField,Min(.1f)] float shoulderClearance=.48f;
        [SerializeField,Min(.1f)] float foregroundClearance=1.15f;
        [SerializeField,Range(0,14)] float consoleTilt=8.5f;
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
                : DeviceSkin.Rect(canvas,"Crane",Vector2.zero,Vector2.one,default,default);
            if(shore) bounds.gameObject.AddComponent<RectMask2D>().softness=new Vector2Int(76,44);
            picture=DeviceSkin.Rect(bounds,"Through the mist",Vector2.zero,Vector2.one,default,default).gameObject.AddComponent<RawImage>();
            picture.raycastTarget=false;
            // Fill the world behind the existing higher-order console, including its margins.
            int width=shore?512:896;
            int height=shore?200:Mathf.RoundToInt(width*(float)Screen.height/Mathf.Max(1,Screen.width));
            target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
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
            shot.fieldOfView=shore?43:54;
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
            bool refresh=time>=reframeAt;
            if (refresh)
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
            // Maintain a readable silhouette on the upper strip while the crank remains interactive.
            float range=distance+lead.magnitude*.62f;
            float height=lift*coverage;
            var point=focus+axis*range+Vector3.up*height;
            const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
            int mask=CollisionLayers.PlayerClearanceMask;
            var chest = subject.position + Vector3.up;
            if(refresh || Physics.CheckSphere(point, shoulderClearance, mask, ignore) ||
               Physics.Linecast(chest,point,mask,ignore))
            {
                float best=float.NegativeInfinity;
                var chosen=axis;
                for(int i=0;i<8;i++)
                {
                    var side=Quaternion.Euler(0,i*45,0)*axis;
                    var test=focus+side*range+Vector3.up*height;
                    if(Physics.CheckSphere(test,.24f,mask,ignore) ||
                       Physics.Linecast(test,subject.position+Vector3.up,mask,ignore) ||
                       (partner && Physics.Linecast(test,partner.transform.position+Vector3.up,mask,ignore)) ||
                       Physics.SphereCast(focus,.15f,(test-focus).normalized,out _,(test-focus).magnitude,mask,ignore))continue;
                    float score=1-Mathf.Abs(Vector3.Dot(side,pair.normalized))+(i==0?.52f:0);
                    if(Physics.Linecast(test,subject.position+Vector3.up*.45f,mask,ignore))score-=.8f;
                    if(Physics.Linecast(test,subject.position+Vector3.up*1.55f,mask,ignore))continue;
                    // Prefer a clear two-shot over a valid centre ray beside a bright stone corner.
                    if (Physics.CheckSphere(test,foregroundClearance,mask,ignore)) score-=.92f;
                    if (Physics.SphereCast(test,shoulderClearance,(chest-test).normalized,out _,
                            Vector3.Distance(test,chest)*.78f,mask,ignore)) score-=.64f;
                    if(score<=best)continue;
                    best=score;
                    chosen=side;
                    point=test;
                }
                if(float.IsNegativeInfinity(best)){picture.enabled=bounce.enabled=shot.enabled=false;return;}
                axis=chosen;
            }
            float length=(point-focus).magnitude;
            var framing=Quaternion.LookRotation(focus-point);
            shot.transform.SetPositionAndRotation(point,framing*Quaternion.Euler(consoleTilt,0,0));
            float fade=Mathf.Clamp01(Mathf.Min(time,end-time)/ease);
            float opacity=Mathf.SmoothStep(0,1,fade)*Mathf.InverseLerp(.7f,1.6f,length);
            var fill=Vector3.Lerp(focus,subject.position+Vector3.up,subjectFill);
            bounce.transform.position=fill+axis*1.35f+Vector3.up*1.2f+shot.transform.right*.65f;
            bounce.intensity=moonGain*bounceIntensity*opacity*(1+lead.magnitude*.32f);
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
