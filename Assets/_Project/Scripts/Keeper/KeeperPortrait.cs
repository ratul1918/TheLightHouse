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
        [SerializeField,Range(.6f,1)] float outfitHeight=.542f;
        [SerializeField] float outfitCentre=1.237f;
        [SerializeField] float bodyAngle=5, cameraLift=6, idleYaw=20, idleRoll=7;
        [SerializeField] float horizontalOffset=.025f;
        WardrobeStance stance;
        [SerializeField] Vector3 lapelOffset=new(-.092f,.207f,.15f);
        Transform mount;
        GameObject lapel;
        int accessory;
        bool outfit;
        float crop, targetCrop, pose;
        static readonly int Studio=Shader.PropertyToID("_Studio");
        Camera lens;
        GameObject studio;
        RenderTexture buffer;
        [SerializeField,Range(.01f,.2f)] float wardrobeIdle=.055f;
        AnimationMixerPlayable mix;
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
            mix=AnimationMixerPlayable.Create(graph,2);
            float weight=reduced?idleWeight*.4f:idleWeight;
            mix.ConnectInput(0,rest,0,1-weight);
            mix.ConnectInput(1,idle,0,weight);
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(mix);
            graph.Play();
            graph.Evaluate(0);
            stance=new WardrobeStance(animator);
            var chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            mount=new GameObject("Lapel").transform;
            mount.SetParent(chest,true);
            mount.position=chest.position+lapelOffset;
            mount.rotation=Quaternion.Euler(82,-12,0);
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
            if(accessory!=profile.accessory)
            {
                accessory=profile.accessory;
                if(lapel) Destroy(lapel);
                if(accessory!=0)
                {
                    lapel=Instantiate(accessory==1?assets.watch:assets.compass,mount,false);
                    lapel.layer=skin.gameObject.layer;
                    var prop=lapel.GetComponent<MeshRenderer>();
                    var atlas=prop.sharedMaterial.mainTexture;
                    prop.sharedMaterial=assets.materials[0];
                    block.Clear();
                    block.SetTexture("_BaseMap",atlas);
                    prop.SetPropertyBlock(block);
                    block.Clear();
                }
            }
            for (int i=0;i<assets.materials.Length;i++)
            {
                block.SetFloat(Studio,outfit?1:0);
                block.SetVector(Dye,profile.Tint(assets.materials[i].name));
                skin.SetPropertyBlock(block,i);
            }
        }

        internal void SetWardrobe(bool active,KeeperProfile draft)
        {
            outfit=active;
            float weight=(active?wardrobeIdle:idleWeight)*(reduced?.4f:1);
            mix.SetInputWeight(0,1-weight);
            mix.SetInputWeight(1,weight);
            Dress(draft);
        }

        internal void FrameOutfit(bool upperBody) => targetCrop=upperBody?1:0;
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
            pose=Mathf.Lerp(pose,outfit?1:0,blend);
            turntable.localRotation=Quaternion.Euler(0,yaw+pose*bodyAngle,0);
            if(pose>.001f) stance.Apply(Quaternion.Euler(0,yaw-facing+12f,0),pose,idleYaw,idleRoll);
            crop=Mathf.Lerp(crop,targetCrop,blend);
            lens.orthographicSize=Mathf.Lerp(Mathf.Lerp(fullHeight,outfitHeight,crop),closeHeight,zoom);
            float centre=Mathf.Lerp(Mathf.Lerp(.855f,outfitCentre,crop),1.45f,zoom);
            lens.transform.localRotation=Quaternion.Euler(-cameraLift*pose,0,0);
            lens.transform.localPosition=Vector3.right*(horizontalOffset*pose)+Vector3.up*centre-lens.transform.localRotation*Vector3.forward*4;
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
