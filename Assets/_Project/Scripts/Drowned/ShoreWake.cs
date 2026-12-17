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
        Material rim;
        float nextWater,nextBreath,nextStep;
        int serial;
        Transform listener;

        void Awake()
        {
            var sea=GameObject.Find("Open Sea");
            if(sea && sea.TryGetComponent<Renderer>(out var r)) Level=r.bounds.center.y;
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

        internal void Contact(Vector3 point,bool water,bool breaking,bool retreating)
        {
            if(!listener && CinematicView.Current) listener=CinematicView.Current.Eye.transform;
            if(!listener || (point-listener.position).sqrMagnitude>range*range) return;
            float now=Time.time;
            if(water)
            {
                point.y=Level+.048f;
                var p=new ParticleSystem.EmitParams { position=point };
                if(rings) rings.Emit(p,1);
                if(drops)
                {
                    for(int i=0;i<(breaking ? 9 : 4);i++)
                    {
                        float angle=(i+serial)*2.4f;
                        p.velocity=new Vector3(Mathf.Cos(angle),1.5f+.29f*(i%3),Mathf.Sin(angle))*.79f;
                        drops.Emit(p,1);
                    }
                    p.position+=Vector3.up*.67f;
                    p.velocity=Vector3.down*.64f;
                    drops.Emit(p,2);
                }
                if(now>=nextWater)
                {
                    nextWater=now+spacing;
                    var cue=breaking ? (retreating ? "drowned.retreat" : "drowned.break") : "drowned.wade1";
                    GameEvents.RaiseAudioCue(new(cue,point,level));
                }
            }
            else if(now>=nextStep && point.y>Level)
            {
                nextStep=now+spacing;
                GameEvents.RaiseAudioCue(new("drowned.shuffle",point,level*.78f));
            }
            if(!retreating && now>=nextBreath && point.y>=Level)
            {
                nextBreath=now+1.84f;
                GameEvents.RaiseAudioCue(new("drowned.exhale",point+Vector3.up*1.2f,level*.8f));
            }
            serial++;
        }

        void OnDestroy() { if(rim) Destroy(rim); }
    }
}
