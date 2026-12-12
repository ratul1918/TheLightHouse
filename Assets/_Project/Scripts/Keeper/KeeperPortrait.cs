using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class KeeperPortrait : MonoBehaviour, IDragHandler
    {
        [SerializeField,Range(.05f,1)] float dragSpeed=.48f;
        [SerializeField,Min(1)] float rotationResponse=12;
        [SerializeField,Range(.9f,1.4f)] float fullHeight=1.09f;
        [SerializeField,Range(.25f,.85f)] float closeHeight=.46f;
        [SerializeField] float facing=180;
        [SerializeField,Range(.05f,1)] float idleWeight=.17f;
        Camera lens;
        GameObject studio;
        RenderTexture buffer;
        PlayableGraph graph;
        SkinnedMeshRenderer skin;
        KeeperAssets assets;
        Transform turntable;
        float yaw, target, zoom, targetZoom;
        MaterialPropertyBlock block;
        static readonly int Dye=Shader.PropertyToID("_Dye");
        bool reduced;

        internal void Open(KeeperProfile profile)
        {
            block=new MaterialPropertyBlock();
            assets=Resources.Load<KeeperAssets>("KeeperAssets");
            reduced=GameSettingsManager.Instance?.CurrentOptions.motionSicknessReduction==true;
            studio=new GameObject("Keeper portrait studio");
            studio.transform.position=new Vector3(2400,1600,0);
            turntable=new GameObject("Turntable").transform;
            turntable.SetParent(studio.transform,false);
            var model=Instantiate(assets.model,turntable,false);
            var animator=model.GetComponent<Animator>();
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create("Daniel idle");
            graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
            var idle=AnimationClipPlayable.Create(graph,assets.idle);
            idle.SetApplyFootIK(false);
            // Keep the lookout clip's broad turns subtle while the player inspects clothing.
            var rest=AnimationClipPlayable.Create(graph,assets.idle);
            rest.SetSpeed(0);
            rest.SetApplyFootIK(false);
            var mix=AnimationMixerPlayable.Create(graph,2);
            float weight=reduced?idleWeight*.4f:idleWeight;
            mix.ConnectInput(0,rest,0,1-weight);
            mix.ConnectInput(1,idle,0,weight);
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(mix);
            graph.Play();
            graph.Evaluate(0);
            skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials=assets.materials;
            skin.updateWhenOffscreen=true;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.gameObject.layer=30;
            lens=new GameObject("Portrait lens").AddComponent<Camera>();
            lens.transform.SetParent(studio.transform,false);
            lens.cullingMask=1<<30;
            lens.orthographic=true;
            lens.nearClipPlane=.1f;
            lens.farClipPlane=8;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.clear;
            lens.allowHDR=false;
            lens.allowMSAA=false;
            lens.depth=-10;
            buffer=new RenderTexture(640,768,24,RenderTextureFormat.ARGB32) {name="Keeper preview"};
            lens.targetTexture=buffer;
            GetComponent<RawImage>().texture=buffer;
            yaw=target=facing-12f;
            Dress(profile);
            LateUpdate();
        }

        internal void Dress(KeeperProfile profile)
        {
            for (int i=0;i<assets.materials.Length;i++)
            {
                block.SetVector(Dye,profile.Tint(assets.materials[i].name));
                skin.SetPropertyBlock(block,i);
            }
        }

        internal void FaceCamera() => target=yaw+Mathf.DeltaAngle(yaw,facing);
        internal void Turn(float degrees) => target+=degrees;
        internal void CloseUp(bool close) => targetZoom=close?1:0;
        public void OnDrag(PointerEventData e) => Turn(-e.delta.x*dragSpeed);
        void LateUpdate()
        {
            if (!lens) return;
            float blend=reduced?1:1-Mathf.Exp(-Time.unscaledDeltaTime*rotationResponse);
            yaw=Mathf.Lerp(yaw,target,blend);
            zoom=Mathf.Lerp(zoom,targetZoom,blend);
            turntable.localRotation=Quaternion.Euler(0,yaw,0);
            lens.orthographicSize=Mathf.Lerp(fullHeight,closeHeight,zoom);
            lens.transform.localPosition=new(0,Mathf.Lerp(.855f,1.45f,zoom),-4);
        }

        void OnDestroy()
        {
            if(graph.IsValid()) graph.Destroy();
            if(lens) { lens.enabled=false; lens.targetTexture=null; }
            if(buffer) { buffer.Release(); Destroy(buffer); }
            if(studio) Destroy(studio);
        }
    }
}
