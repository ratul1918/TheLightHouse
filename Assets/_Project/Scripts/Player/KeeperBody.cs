using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    [DefaultExecutionOrder(130), DisallowMultipleComponent]
    public sealed class KeeperBody : MonoBehaviour
    {
        [SerializeField, Range(.08f,.36f)] float eyeLead=.335f;
        [SerializeField, Range(.2f,.6f)] float squat=.44f;
        [SerializeField, Range(10,60)] float displayPitch=28;
        [SerializeField, Range(2,15)] float blendRate=9;
        [SerializeField, Range(.04f,.16f)] float ankleHeight=.084f;

        FirstPersonController player;
        PlayerHealthState health;
        Transform eye,model,hips,chest,leftHip,rightHip;
        SkinnedMeshRenderer skin;
        Material[] clothes;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable idle,walk,run;
        KeeperStride clips;
        KeeperStep left,right;
        Vector3 previous,travel;
        float stride,weight,sprint,lower,yaw;
        bool shown;

        void Start()
        {
            player=GetComponent<FirstPersonController>();
            health=GetComponent<PlayerHealthState>();
            eye=GetComponentInChildren<Camera>()?.transform;
            clips=Resources.Load<KeeperStride>("KeeperStride");
            var assets=Resources.Load<KeeperAssets>("KeeperAssets");
            if(!player || !eye || !assets || !clips || !clips.torsoAndLegs) { enabled=false; return; }
            model=Instantiate(assets.model,transform,false).transform;
            model.name="Daniel clothing";
            var rig=model.GetComponent<Animator>();
            rig.applyRootMotion=false;
            skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.enabled=false;
            skin.sharedMesh=clips.torsoAndLegs;
            var hands=GetComponentInChildren<DanielViewmodel>();
            var fabric=hands ? hands.Fabric : null;
            // Own materials, not property blocks: a texture held only by a block is unloaded after a scene change
            // and the clothes turn white.
            clothes=new Material[assets.materials.Length];
            for(int i=0;i<clothes.Length;i++)
            {
                var source=assets.materials[i];
                var cloth=clothes[i]=new Material(fabric ? fabric : source) { name="Daniel "+source.name };
                cloth.SetVector("_Dye",KeeperProfile.Current.Tint(source.name));
                if(!fabric) continue;
                cloth.SetColor("_BaseColor",KeeperProfile.Current.Tint(source.name));
                cloth.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
                cloth.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));
                cloth.SetTexture("_MetallicGlossMap",null);
                // Brown trousers would otherwise pass for skin.
                cloth.SetFloat("_Flesh",0);
            }
            skin.sharedMaterials=clothes;
            skin.shadowCastingMode=ShadowCastingMode.Off;
            graph=PlayableGraph.Create("Keeper stance");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,3);
            AnimationClipPlayable Add(AnimationClip clip,int index)
            {
                var play=AnimationClipPlayable.Create(graph,clip);
                play.SetApplyFootIK(false);
                play.SetSpeed(0);
                mixer.ConnectInput(index,play,0,index==0 ? 1 : 0);
                return play;
            }
            idle=Add(assets.idle,0);
            walk=Add(clips.walk,1);
            run=Add(clips.run,2);
            AnimationPlayableOutput.Create(graph,"Keeper",rig).SetSourcePlayable(mixer);
            graph.Play();
            hips=rig.GetBoneTransform(HumanBodyBones.Hips);
            chest=rig.GetBoneTransform(HumanBodyBones.Chest);
            leftHip=rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightHip=rig.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            left=new KeeperStep(rig,true);
            right=new KeeperStep(rig,false);
            previous=transform.position;
        }

        void LateUpdate()
        {
            float dt=Time.deltaTime;
            if(!skin || dt<=0) return;
            var delta=Vector3.ProjectOnPlane(transform.position-previous,Vector3.up);
            previous=transform.position;
            var view=CinematicView.Current;
            bool visible=!player.IsHidden && !(health && health.IsCaught) && (!view || !view.Busy) &&
                -eye.forward.y>Mathf.Sin(displayPitch*Mathf.Deg2Rad) && (eye.position-transform.position).sqrMagnitude<4;
            if(!visible)
            {
                if(shown) skin.enabled=false;
                shown=false;
                return;
            }
            if(!shown || delta.sqrMagnitude>1)
            {
                left.Release(); right.Release();
                travel=Vector3.zero;
                yaw=transform.eulerAngles.y;
                delta=Vector3.zero;
                shown=skin.enabled=true;
            }
            bool quiet=player.Settings.disableBobAndFov || view && view.Reduced;
            float blend=1-Mathf.Exp(-dt*blendRate);
            float speed=player.Grounded ? player.Speed : 0;
            float move=Mathf.Clamp01(speed/player.Settings.walkSpeed);
            weight=Mathf.Lerp(weight,Mathf.Clamp01(move*1.6f),blend);
            sprint=Mathf.Lerp(sprint,Mathf.InverseLerp(player.Settings.walkSpeed,player.Settings.sprintSpeed,speed),blend);
            lower=Mathf.Lerp(lower,player.IsCrouching ? 1 : 0,blend);
            var local=transform.InverseTransformDirection(delta.normalized);
            travel=Vector3.Lerp(travel,local*move,blend);
            float yawGap=Mathf.DeltaAngle(yaw,transform.eulerAngles.y);
            float turn=Mathf.Clamp(yawGap*(1-blend),-24,24);
            yaw=transform.eulerAngles.y-turn;
            // Share the footstep clock, so each boot lands with its sound and the dip of the eye.
            var gait=player.GaitClock;
            stride=gait.Phase/(Mathf.PI*2);
            walk.SetTime(stride*clips.walk.length);
            run.SetTime(stride*clips.run.length);
            mixer.SetInputWeight(0,1-weight);
            mixer.SetInputWeight(1,weight*(1-sprint));
            mixer.SetInputWeight(2,weight*sprint);
            model.localPosition=new Vector3(0,-lower*squat,-eyeLead-.09f*lower);
            model.localRotation=Quaternion.Euler(0,-turn+travel.x*12,0);
            graph.Evaluate(0);
            var across=Vector3.ProjectOnPlane(rightHip.position-leftHip.position,Vector3.up);
            float bias=Vector3.SignedAngle(across,model.right,Vector3.up);
            hips.rotation=Quaternion.AngleAxis(Mathf.Clamp(bias,-35,35)*(1-.5f*weight),Vector3.up)*hips.rotation;
            if(!quiet)
            {
                float transfer=Mathf.Sin(stride*Mathf.PI*2)*weight;
                hips.position+=transform.right*(transfer*.017f-travel.x*.025f);
                chest.rotation=Quaternion.AngleAxis(6*travel.z+lower*10,transform.right)*chest.rotation;
            }
            if(player.Escape && player.Escape.OnRungs)
            {
                model.localPosition=new Vector3(0,-.16f,.14f);
                left.Climb(player.Escape);right.Climb(player.Escape);
                return;
            }
            left.Fit(transform,travel,stride,weight,sprint,lower,ankleHeight,player.Grounded,dt,gait.CycleDistance);
            right.Fit(transform,travel,Mathf.Repeat(stride+.5f,1),weight,sprint,lower,ankleHeight,player.Grounded,dt,gait.CycleDistance);
        }

        void OnDisable() { if(skin) skin.enabled=false; shown=false; }
        void OnDestroy()
        {
            if(graph.IsValid()) graph.Destroy();
            if(clothes!=null) foreach(var cloth in clothes) Destroy(cloth);
        }
    }
}
