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

        void Start()
        {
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

        void CreateLayer(Transform anchor,bool sea=false)
        {
            var layer=new GameObject("Fog Layer",typeof(ParticleSystem));layer.transform.SetParent(anchor,false);
            var particles=layer.GetComponent<ParticleSystem>();var main=particles.main;main.loop=true;main.startLifetime=lifetime;main.startSpeed=scrollSpeed;main.startSize3D=true;main.startSizeX=new ParticleSystem.MinMaxCurve(particleSizeRange.x,particleSizeRange.y);main.startSizeY=new ParticleSystem.MinMaxCurve(particleSizeRange.x*.35f,particleSizeRange.y*.35f);main.startColor=new Color(1f,1f,1f,opacity);main.maxParticles=particlesPerLayer;
            var emission=particles.emission;emission.rateOverTime=particlesPerLayer/lifetime;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(layerWidth,layerHeight,.5f);
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.x=scrollSpeed;
            var renderer=layer.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.material=fogMaterial;renderer.sortingFudge=-1f;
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
