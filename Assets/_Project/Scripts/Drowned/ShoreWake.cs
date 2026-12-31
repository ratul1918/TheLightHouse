using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    // One pair of bounded world-space emitters serves the entire shoreline.
    internal sealed class ShoreWake : MonoBehaviour
    {
        [SerializeField,Min(1)] float range=32;
        [SerializeField,Min(.05f)] float spacing=.16f;
        [SerializeField,Range(0,1)] float level=.38f;
        internal float Level { get; private set; }=-.55f;
        ParticleSystem rings,drops;
        Material rim, ocean;
        internal float Height(Vector3 point)
        {
            if (RisingWater.Current is { } yard && yard.Surface(point.x,point.z) is var top && top > Level) return top + RisingWater.Swell(point.x,point.z);
            return Level+(ocean ? FerrySwell.Field(point,ocean).y : 0);
        }
        float nextWater,nextBreath,nextStep;
        readonly string[] voices={"Brine1","Brine2","Brine3"};
        float previousNear;
        Transform previousSpeaker;
        int serial;
        Transform listener;

        void Awake()
        {
            var sea=GameObject.Find("Open Sea");
            if(sea && sea.TryGetComponent<Renderer>(out var r)) {
                Level=r.bounds.center.y;
                if(r.sharedMaterial && r.sharedMaterial.HasProperty("_WaveHeight")) ocean=r.sharedMaterial;
            }
            var shader=Resources.Load<Shader>("ShoreRing");
            if(shader)
            {
                rim=new Material(shader);
                rings=Emitter("Wash",rim,24,true);
            }
            var rain=FindAnyObjectByType<ReferenceRain>(FindObjectsInactive.Include);
            if(rain && rain.TryGetComponent<ParticleSystemRenderer>(out var renderer) && renderer.sharedMaterial)
                drops=Emitter("Brine",renderer.sharedMaterial,96,false);
        }

        ParticleSystem Emitter(string label,Material material,int limit,bool flat)
        {
            var go=new GameObject(label);
            go.transform.SetParent(transform,false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=limit;
            main.startSpeed=0;
            main.startLifetime=flat ? 1.38f : .38f;
            main.startSize=flat ? 1.74f : .027f;
            main.gravityModifier=flat ? 0 : 1;
            main.startColor=new Color(.65f,.8f,.86f,flat ? .53f : .7f);
            var shape=ps.shape; shape.enabled=false;
            var emission=ps.emission; emission.enabled=false;
            var fade=ps.colorOverLifetime; fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.09f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            if(flat)
            {
                var size=ps.sizeOverLifetime;
                size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.22f,1,1));
            }
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        internal void Contact(Vector3 point,bool water,bool breaking,bool retreating,Vector3 velocity=default,float depth=0,bool player=false,Transform actor=null,int variant=0,bool farewell=false)
        {
            if(!listener && CinematicView.Current) listener=CinematicView.Current.Eye.transform;
            if (!listener && Camera.main) listener=Camera.main.transform;
            if(!listener || (point-listener.position).sqrMagnitude>range*range) return;
            float now=Time.time;
            float distance=Vector3.Distance(listener.position,point);
            float effort=Mathf.Clamp01(velocity.magnitude*.72f);
            // Give a close approach first choice of the shared vocal slot. A voice
            // follows its owner and fades before the head disappears.
            if(!player && actor && depth<.62f && distance<13f && SpatialAudio.Instance)
            {
                if(distance<6f) previousNear=now;
                if(now>=nextBreath && (distance<6f || now-previousNear>1.3f)
                    && (actor!=previousSpeaker || now>nextBreath+.95f))
                {
                    float voice=level*(variant==0?.68f:variant==1?.47f:.55f);
                    voice*=retreating?.43f:1;
                    voice*=1-Mathf.SmoothStep(0,1,depth/.65f);
                    float duration=SpatialAudio.Instance.Vocal("drowned.exhale",voices[variant],
                        actor.position+Vector3.up*1.26f,voice,actor);
                    nextBreath=now+duration+(variant==1?1.67f:variant==2?.81f:1.24f)+(retreating?1.4f:0);
                    previousSpeaker=actor;
                }
            }
            if(water)
            {
                point.y=Height(point)+.029f;
                Vector3 trail=-Vector3.ProjectOnPlane(velocity,Vector3.up);
                float force=velocity==Vector3.zero ? .82f : Mathf.Clamp01(velocity.magnitude*.6f)*(1-.45f*depth);
                var p=new ParticleSystem.EmitParams { position=point, velocity=Vector3.ClampMagnitude(trail,.95f)*.13f,
                    startSize=Mathf.Lerp(.47f,1.24f,force) };
                if(rings)
                {
                    rings.Emit(p,1);
                    if(force>.42f && trail.sqrMagnitude>.01f)
                    {
                        p.position+=Vector3.ClampMagnitude(trail*.09f,.18f);
                        p.startSize*=.57f;
                        p.startLifetime=.68f;
                        rings.Emit(p,1);
                    }
                }
                p=new ParticleSystem.EmitParams { position=point };
                if(drops)
                {
                    for(int i=0;i<(breaking ? 9 : 2+Mathf.RoundToInt(5*force));i++)
                    {
                        float angle=(i+serial)*2.4f;
                        p.velocity=new Vector3(Mathf.Cos(angle),1.5f+.29f*(i%3),Mathf.Sin(angle))*(.34f+.55f*force)+trail*.25f;
                        drops.Emit(p,1);
                    }
                    p.position+=Vector3.up*Mathf.Lerp(.76f,.08f,depth);
                    p.velocity=Vector3.down*.64f;
                    drops.Emit(p,2);
                }
                if(player) { serial++; return; }
                if(now>=nextWater)
                {
                    // Foot lift ceases to break the surface in deeper water.
                    float lift=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.66f,depth));
                    bool surface=breaking && !farewell;
                    float strength=surface?.76f:lift*Mathf.Lerp(.17f,.8f,effort);
                    if(strength>.048f && distance<22)
                    {
                        nextWater=now+(farewell?.42f:Mathf.Lerp(spacing,.41f,distance/22));
                        float pitch=.89f+.17f*effort-.18f*depth+.053f*Mathf.Sin(serial*2.35f);
                        GameEvents.RaiseAudioCue(new(surface?"drowned.break":"drowned.wade1",
                            point,level*strength*(retreating?.7f:1),pitch));
                    }
                }
            }
            else if(now>=nextStep && point.y>Level)
            {
                nextStep=now+spacing;
                GameEvents.RaiseAudioCue(new("drowned.shuffle",point,level*.78f));
            }
            serial++;
        }

        void OnDestroy() { if(rim) Destroy(rim); }
    }
}
