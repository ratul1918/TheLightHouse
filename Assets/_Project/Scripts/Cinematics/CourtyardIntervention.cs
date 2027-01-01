using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    // A short reverse angle on the live lure. No second listener or input ownership.
    internal sealed class CourtyardIntervention : MonoBehaviour
    {
        [SerializeField,Min(1)] float distance=3.65f;
        [SerializeField,Min(1)] float maxSeconds=10;
        [SerializeField,Min(.5f)] float aftermath=2.3f;
        [SerializeField,Min(1)] float lift=1.6f;
        static CourtyardIntervention owner;
        internal static bool Showing => owner && owner.isActiveAndEnabled && owner.eye;
        // The base camera is borrowed only while URP renders it. LOD and
        // ankle fitting run earlier, when the Transform is still in the tower.
        internal static Vector3 PresentationEye(Vector3 fallback) => Showing ? owner.viewpoint : fallback;
        internal static Vector3 Threat(Vector3 fallback) =>
            Showing && owner.partner ? owner.partner.transform.position+Vector3.up*1.35f : fallback;
        internal static Vector3 Decoy(Vector3 fallback) =>
            Showing && owner.subject ? owner.subject.position : fallback;
        Camera eye, hiddenOverlay;
        Vector3 viewpoint, savedPosition;
        Quaternion angle, savedRotation;
        float savedFov, savedNear, savedFar;
        bool applied;
        /// <summary>Shown although Daniel is not at the crank.</summary>
        internal bool Unattended { get; set; }
        Transform subject;
        CraneFinale keeper;
        float time, end;
        Vector3 axis, lead;
        [SerializeField,Range(0,1)] float coverage=.64f;
        [SerializeField,Min(1)] float pairRange=6;
        [SerializeField,Min(.1f)] float followResponse=4;
        [SerializeField,Min(.1f)] float shoulderClearance=.48f;
        [SerializeField,Min(.1f)] float foregroundClearance=1.15f;
        DrownedFigure[] crowd;
        DrownedFigure partner;
        float reframeAt;
        int scenery;
        SkinnedMeshRenderer coat;
        LightProbeUsage originalUsage;
        MaterialPropertyBlock previous;
        void CatchWindowLight()
        {
            coat=subject.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!coat || coat.lightProbeUsage==LightProbeUsage.CustomProvided){coat=null;return;}
            originalUsage=coat.lightProbeUsage;
            previous=new MaterialPropertyBlock();
            coat.GetPropertyBlock(previous);
            var warmed=new MaterialPropertyBlock();
            coat.GetPropertyBlock(warmed);
            LightProbes.GetInterpolatedProbe(coat.bounds.center,coat,out var probe);
            // Raking light on the coat from the existing courtyard windows.
            probe.AddDirectionalLight(new Vector3(.64f,.52f,-.57f).normalized,
                new Color(1f,.73f,.47f),.46f);
            // A cooler sky return on the seam opposite the window. This
            // changes only the keeper's probe during the existing cutaway.
            probe.AddDirectionalLight(new Vector3(-.65f,.64f,.37f).normalized,
                new Color(.44f,.61f,.83f),.22f);
            probe.AddAmbientLight(new Color(.044f,.042f,.039f));
            warmed.CopySHCoefficientArraysFrom(new[]{probe});
            coat.lightProbeUsage=LightProbeUsage.CustomProvided;
            coat.SetPropertyBlock(warmed);
        }
        static bool Blocked(Vector3 eyePoint,Vector3 subjectPoint,int mask)
        {
            var ray=subjectPoint-eyePoint;
            return Physics.SphereCast(eyePoint,.29f,ray.normalized,out _,
                Mathf.Max(.01f,ray.magnitude-.39f),mask,QueryTriggerInteraction.Ignore);
        }

        internal void Follow(CraneFinale crane, DrownedFigure[] participants)
        {
            subject=crane.transform;
            keeper=crane;
            scenery=Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Viewmodel","Triggers","Drowned");
            // Use the exact read-only roster selected for this intervention.
            crowd=participants;
            end=maxSeconds;
            axis=Vector3.back;
            GameEvents.StoryBeatTriggered+=Beat;
        }

        void Beat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A5-B03") { end=Mathf.Min(end,time+aftermath); }
            if(e.Id=="A5-B04") Destroy(this);
        }

        // Borrow the existing URP base view only for culling and rendering. Keep the
        // stack, output, listener, post effects and gameplay transform intact.
        void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != eye || applied || owner != this || !eye) return;
            eye.transform.GetLocalPositionAndRotation(out savedPosition, out savedRotation);
            savedFov=eye.fieldOfView;
            savedNear=eye.nearClipPlane;
            savedFar=eye.farClipPlane;
            applied=true;
            eye.transform.SetPositionAndRotation(viewpoint,angle);
            eye.fieldOfView=53f;
            eye.nearClipPlane=.09f;
            eye.farClipPlane=Mathf.Min(savedFar,110f);
        }

        void AfterCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera==eye) Restore();
        }

        void Restore()
        {
            if (applied && eye)
            {
                eye.transform.SetLocalPositionAndRotation(savedPosition,savedRotation);
                eye.fieldOfView=savedFov;
                eye.nearClipPlane=savedNear;
                eye.farClipPlane=savedFar;
            }
            applied=false;
        }

        void Hide()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            RenderPipelineManager.endCameraRendering-=AfterCamera;
            Restore();
            if(coat)
            {
                coat.lightProbeUsage=originalUsage;
                coat.SetPropertyBlock(previous.isEmpty ? null : previous);
                coat=null;
            }
            if (hiddenOverlay) hiddenOverlay.enabled=true;
            hiddenOverlay=null;
            if (owner!=this) return;
            owner=null;
            MiniGameScreen.SetWatchView(false);
        }

        internal static void EndView()
        {
            if (!owner) return;
            var view=owner;
            view.Hide();
            Destroy(view);
        }

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered-=Beat;
            Hide();
        }

        void LateUpdate()
        {
            if(!subject || time>=end || !Unattended && !MiniGameScreen.IsOpen && !CrankStation.InHand)
            {
                Hide();
                Destroy(this);
                return;
            }
            if(Time.deltaTime<=0) return;
            time+=Time.deltaTime;
            if(!eye) eye=CinematicView.Current ? CinematicView.Current.Eye : Camera.main;
            if(!eye) { Hide(); Destroy(this); return; }
            var focus=subject.position+Vector3.up;
            // Keep a clear angle through the catch and follow-through. Re-score
            // only if the existing view is occluded while the pair is engaged.
            bool paired=keeper && keeper.Attacker;
            bool refresh=!paired && time>=reframeAt;
            if (refresh)
            {
                reframeAt=time+.3f;
                float best=pairRange*pairRange*1.8f;
                partner=null;
                foreach (var candidate in crowd)
                {
                    if(!candidate || !candidate.isActiveAndEnabled) continue;
                    var offset=candidate.transform.position-subject.position;
                    if(offset.sqrMagnitude>=best || Mathf.Abs(offset.y)>1 ||
                       Physics.Linecast(focus,focus+offset,scenery,QueryTriggerInteraction.Ignore)) continue;
                    partner=candidate;
                    best=offset.sqrMagnitude;
                }
            }
            if(keeper && keeper.Attacker)partner=keeper.Attacker;
            var pair=partner ? Vector3.ClampMagnitude(partner.transform.position-subject.position,pairRange) : Vector3.zero;
            float blendPair=1-Mathf.Exp(-followResponse*Time.deltaTime);
            lead=Vector3.Lerp(lead,pair*.45f,owner==this ? blendPair : 1);
            focus+=lead;
            // Centre both actors and retain room for the approaching attacker.
            // Tighten the moving two-shot as the attacker closes. Retain feet and headroom.
            float close = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.30f,lead.magnitude)) * (1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,1.65f,lead.magnitude)));
            float range=distance+lead.magnitude*.48f - .36f*close;
            // Keep the horizon behind the silhouette while Crane is alone, then
            // gain enough height to see the figures close around him.
            float height=lift*coverage*Mathf.Lerp(.38f,1f,Mathf.Clamp01(lead.magnitude));
            var point=focus+axis*range+Vector3.up*height;
            const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
            int mask=scenery;
            var chest = subject.position + Vector3.up;
            if(refresh || Physics.CheckSphere(point, shoulderClearance, mask, ignore) ||
               (paired && Blocked(point,partner.transform.position+Vector3.up,mask)) ||
               Blocked(point,chest,mask) ||
               Blocked(point,chest+Vector3.up*.52f,mask))
            {
                float best=float.NegativeInfinity;
                var chosen=axis;
                for(int i=0;i<16;i++)
                {
                    var side=Quaternion.Euler(0,i*22.5f,0)*axis;
                    var test=focus+side*range+Vector3.up*height;
                    if(Physics.CheckSphere(test,shoulderClearance,mask,ignore) ||
                       Physics.Linecast(test,subject.position+Vector3.up,mask,ignore) ||
                       (partner && Physics.Linecast(test,partner.transform.position+Vector3.up,mask,ignore)) ||
                       Physics.SphereCast(focus,.15f,(test-focus).normalized,out _,(test-focus).magnitude,mask,ignore))continue;
                    float score=1-1.57f*Mathf.Abs(Vector3.Dot(side,pair.normalized))+.31f*Vector3.Dot(side,axis)+(i==0?.31f:0);
                    if(Blocked(test,chest,mask) || Blocked(test,chest+Vector3.up*.52f,mask))score-=3;
                    if(partner && Blocked(test,partner.transform.position+Vector3.up,mask))score-=1.35f;
                    if(Physics.Linecast(test,chest-Vector3.up*.87f,mask,ignore))score-=.65f;
                    // Favour a clear background over a nearby dark stone wall.
                    if (Physics.Raycast(chest,-side,3f,mask,ignore)) score-=.42f;
                    if(Physics.Linecast(test,subject.position+Vector3.up*.45f,mask,ignore))score-=.8f;
                    if(Physics.Linecast(test,subject.position+Vector3.up*1.55f,mask,ignore))continue;
                    // Prefer a clear two-shot over a valid centre ray beside a bright stone corner.
                    if (Physics.CheckSphere(test,foregroundClearance,mask,ignore)) score-=.92f;
                    if (Physics.SphereCast(test,shoulderClearance,(chest-test).normalized,out _,
                            Vector3.Distance(test,chest)*.78f,mask,ignore)) score-=.64f;
                    // Avoid another actor crossing the foreground of the two-shot.
                    foreach(var extra in crowd)
                    {
                        if(!extra || extra==partner || !extra.isActiveAndEnabled)continue;
                        var line=focus-test;
                        var off=extra.transform.position+Vector3.up-test;
                        float along=Vector3.Dot(off,line)/line.sqrMagnitude;
                        if(along>0 && along<.89f && (off-line*along).sqrMagnitude<.53f)score-=2;
                    }
                    if(score<=best)continue;
                    best=score;
                    chosen=side;
                    point=test;
                }
                if(float.IsNegativeInfinity(best)){Hide();Destroy(this);return;}
                // Never ease through masonry. Only blend short arcs with a safe sightline.
                if(owner==this && Vector3.Dot(axis,chosen)>.7f)
                {
                    Vector3 turn=Vector3.Slerp(axis,chosen,blendPair);
                    Vector3 between=focus+turn*range+Vector3.up*height;
                    if(!Physics.CheckSphere(between,shoulderClearance,mask,ignore) &&
                        !Blocked(between,chest,mask) && !Blocked(between,chest+Vector3.up*.52f,mask))
                    {
                        chosen=turn;
                        point=between;
                    }
                }
                axis=chosen;
            }

            viewpoint=point;
            angle=Quaternion.LookRotation(focus-point);
            if (owner==this) return;
            if (owner) owner.Hide();
            owner=this;
            CatchWindowLight();
            MiniGameScreen.SetWatchView(true);
            var torch=eye.GetComponentInChildren<TorchViewmodel>(true);
            if (torch && torch.HandCamera && torch.HandCamera.enabled)
            {
                hiddenOverlay=torch.HandCamera;
                hiddenOverlay.enabled=false;
            }
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
            RenderPipelineManager.endCameraRendering+=AfterCamera;
        }
    }
}
