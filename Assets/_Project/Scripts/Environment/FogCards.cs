using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class FogCards : MonoBehaviour
    {
        [SerializeField] Transform[] anchors;
        [SerializeField] Material fogMaterial;
        [SerializeField,Range(1,24)] int particlesPerLayer=8;
        [SerializeField,Min(1f)] float layerWidth=18f;
        [SerializeField,Min(.1f)] float layerHeight=3f;
        [SerializeField] Vector2 particleSizeRange=new(3f,7f);
        [SerializeField,Min(.1f)] float lifetime=18f;
        [SerializeField,Min(0f)] float scrollSpeed=.12f;
        [SerializeField,Range(0f,1f)] float opacity=.14f;

        readonly List<Material> banks=new();
        float tintAt, parted;
        ShorelineEnding farewell;

        void Update()
        {
            if(banks.Count==0 || Time.time<tintAt)return;
            tintAt=Time.time+.1f;
            // The mist opens over the shallows for the farewell, so Daniel can watch Crane all the way down.
            parted=Mathf.MoveTowards(parted,farewell && farewell.IsPresenting ? 1 : 0,.04f);
            Tint();
        }

        // At night it has to be lighter than whatever stands before it. By dawn it is only the air.
        void Tint()
        {
            var air=RenderSettings.fogColor;
            float day=Mathf.InverseLerp(.18f,.36f,air.maxColorComponent);
            // Moonlit water vapour has far less blue in it than the haze it stands in.
            float grey=air.r*.3f+air.g*.55f+air.b*.15f;
            air=Color.Lerp(air,new Color(grey*.93f,grey*1.02f,grey*1.06f),.93f*(1-day))*Mathf.Lerp(3.3f,1,day);
            air.a=Mathf.Lerp(.9f,.12f,day)*(1-.94f*parted);
            foreach(var bank in banks)if(bank)bank.SetColor("_BaseColor",air);
        }

        Material vapour;
        // Fades out against whatever stands in it. The authored card was sliced by the ground.
        Material Vapour => vapour ? vapour : vapour = Resources.Load<Material>("HarrowDress/Mist") ?? fogMaterial;

        void OnDestroy(){foreach(var bank in banks)Destroy(bank);}

        void Start()
        {
            farewell=FindAnyObjectByType<ShorelineEnding>();
            if(anchors==null)return;
            foreach(Transform anchor in anchors)if(anchor)CreateLayer(anchor);
        }

        internal void SeaMist(Vector3 at)
        {
            if (!fogMaterial) return;
            var anchor=new GameObject("Low sea mist").transform;
            anchor.SetParent(transform,false);
            anchor.position=at;
            CreateLayer(anchor,true);
        }

        /// <summary>A tall bank with the moon in it.</summary>
        internal void Bank(Vector3 at,float strength)
        {
            if (!fogMaterial) return;
            var anchor=new GameObject("Moonlit bank").transform;
            anchor.SetParent(transform,false);
            anchor.position=at;
            CreateLayer(anchor);
            var particles=anchor.GetComponentInChildren<ParticleSystem>();
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;
            main.maxParticles=24;
            main.prewarm=true;
            main.startSizeX=new ParticleSystem.MinMaxCurve(8,13);
            main.startSizeY=new ParticleSystem.MinMaxCurve(2.4f,4.2f);
            main.startColor=new Color(.60f,.65f,.68f,.8f*strength);
            var emission=particles.emission;emission.rateOverTime=24/lifetime;
            var shape=particles.shape;shape.scale=new Vector3(15,1.2f,5);
            anchor.position+=Vector3.up*1.3f;
            banks.Add(particles.GetComponent<ParticleSystemRenderer>().material);
            Tint();
            particles.Play();
        }

        void CreateLayer(Transform anchor,bool sea=false)
        {
            var layer=new GameObject("Fog Layer",typeof(ParticleSystem));layer.transform.SetParent(anchor,false);
            var particles=layer.GetComponent<ParticleSystem>();var main=particles.main;main.loop=true;main.startLifetime=lifetime;main.startSpeed=scrollSpeed;main.startSize3D=true;main.startSizeX=new ParticleSystem.MinMaxCurve(particleSizeRange.x,particleSizeRange.y);main.startSizeY=new ParticleSystem.MinMaxCurve(particleSizeRange.x*.35f,particleSizeRange.y*.35f);main.startColor=new Color(1f,1f,1f,opacity);main.maxParticles=particlesPerLayer;
            var emission=particles.emission;emission.rateOverTime=particlesPerLayer/lifetime;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(layerWidth,layerHeight,.5f);
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.x=scrollSpeed;
            var renderer=layer.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.material=Vapour;renderer.material.SetTexture("_BaseMap",Resources.Load<Texture2D>("HarrowDress/MistPuff"));renderer.sortingFudge=-1f;
            if(sea)
            {
                particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                shape.scale=new Vector3(layerWidth*.48f,.13f,1.6f);
                main.startSizeY=new ParticleSystem.MinMaxCurve(.25f,.57f);
                main.startColor=new Color(.66f,.83f,.95f,opacity*.52f);
                main.prewarm=true;
                renderer.alignment=ParticleSystemRenderSpace.Facing;
            }
            particles.Play();
        }
    }
}
