using UnityEngine;

namespace TheLightHouse
{
    // Apply torques in actor space after the Humanoid pose. Bone-local axes differ
    // between the Mixamo keeper, his transformed rig and the ferryman.
    internal sealed class ActorBalance
    {
        readonly Transform chest, spine, head, hips, leftShoulder, rightShoulder;
        float lean, bank, turn, lastSpeed, breathTime, weight;
        Vector3 lastForward;
        float arriving, delayed, reserve, carriage, pause;
        readonly Transform leftBoot,rightBoot;

        internal ActorBalance(Animator rig)
        {
            leftBoot=rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightBoot=rig.GetBoneTransform(HumanBodyBones.RightFoot);
            hips=rig.GetBoneTransform(HumanBodyBones.Hips);
            chest=rig.GetBoneTransform(HumanBodyBones.Chest);
            spine=rig.GetBoneTransform(HumanBodyBones.Spine);
            head=rig.GetBoneTransform(HumanBodyBones.Head);
            leftShoulder=rig.GetBoneTransform(HumanBodyBones.LeftShoulder);
            rightShoulder=rig.GetBoneTransform(HumanBodyBones.RightShoulder);
        }

        internal void Move(Transform actor, Vector3 velocity, float scale, bool frail, bool farewell, float surrender, float recognition, float anticipation)
        {
            float dt=Time.deltaTime;
            if(dt<=0 || !chest) return;
            float speed=Vector3.ProjectOnPlane(velocity,Vector3.up).magnitude;
            float gait=Mathf.Clamp01(speed/3.5f);
            float rotation=lastForward==Vector3.zero ? 0 : Vector3.SignedAngle(lastForward,actor.forward,Vector3.up);
            float yaw=Mathf.Abs(rotation)>60 ? 0 : Mathf.Clamp(rotation/(dt*160f),-1,1);
            float acceleration=Mathf.Clamp((speed-lastSpeed)/(dt*9f),-1,1);
            lastForward=actor.forward;
            lastSpeed=speed;
            float ease=1-Mathf.Exp(-dt*6);
            lean=Mathf.Lerp(lean,gait*3.8f+acceleration*2.4f,ease);
            // Lead a human turn with the eyes and sternum. The heavier form trails its path.
            delayed=Mathf.Lerp(delayed,yaw,1-Mathf.Exp(-dt*3));
            float strain = frail ? gait * (Mathf.Sin(breathTime*2.37f)+.38f*Mathf.Sin(breathTime*4.18f)) : 0;
            float intent=frail ? -delayed*8.5f + 2.3f*strain : anticipation*7f-yaw*2.4f;
            turn=Mathf.Lerp(turn,intent,1-Mathf.Exp(-dt*(frail ? 3.3f : 7)));
            arriving=Mathf.Lerp(arriving,recognition,1-Mathf.Exp(-dt*2.7f));
            reserve=Mathf.Lerp(reserve,Mathf.Clamp01(-acceleration),ease);
            bank=Mathf.Lerp(bank,-yaw*gait*5f,1-Mathf.Exp(-dt*4));
            weight=Mathf.Lerp(weight,frail ? 1 : 0,ease);
            breathTime+=dt*(1.52f+gait*.94f)*(1-weight*.29f);
            float breath=Mathf.Sin(breathTime)+.22f*Mathf.Sin(2*breathTime-.8f);
            if(frail) breath=Mathf.Max(-.23f,breath)*(.35f+.65f*gait);
            float drop=farewell ? surrender*4.3f : 0;
            float incline=Mathf.Clamp(velocity.y*.8f,-1,1);
            drop += (incline>0 ? 3.8f : 1.7f)*incline*gait;
            float load=leftBoot && rightBoot ? Mathf.Clamp((leftBoot.position.y-rightBoot.position.y)*7,-1,1)*gait : 0;
            float fatigue=(1-arriving)*(2.9f+weight*1.7f);
            carriage=Mathf.Lerp(carriage,load,1-Mathf.Exp(-dt*10));
            Apply(actor,scale,lean+drop+fatigue+breath*.85f-reserve*2.1f,turn,
                bank+weight*3.4f-carriage*2.8f,breath-arriving*2);
            if(head && !farewell)
            {
                float search = (1-gait)*(1-arriving)*Mathf.Sin(.86f*breathTime)*3.1f;
                float scan=frail ? -turn*.56f+strain : anticipation*9.5f+search;
                head.rotation=Quaternion.AngleAxis(scan*scale,actor.up)*head.rotation;
            }
        }

        internal void Shield(Transform actor,Vector3 player,float strength,float speed)
        {
            if(!chest) return;
            Vector3 toPlayer=Vector3.ProjectOnPlane(player-actor.position,Vector3.up);
            float side=Mathf.Clamp(Vector3.Dot(actor.right,toPlayer.normalized)*2,-1,1);
            float ready=strength*(1-.5f*Mathf.Clamp01(speed/4));
            chest.rotation=Quaternion.AngleAxis(-side*11*ready,actor.up)*chest.rotation;
            chest.rotation=Quaternion.AngleAxis(ready*5,actor.right)*chest.rotation;
            if(leftShoulder) leftShoulder.rotation=Quaternion.AngleAxis((1-side)*ready*9,actor.forward)*leftShoulder.rotation;
            if(rightShoulder) rightShoulder.rotation=Quaternion.AngleAxis(-(1+side)*ready*9,actor.forward)*rightShoulder.rotation;
            if(head) head.rotation=Quaternion.AngleAxis(side*19*strength,actor.up)*head.rotation;
        }

        internal void Recognition(Transform actor,float amount)
        {
            if(!chest) return;
            float ease=Mathf.SmoothStep(0,1,amount);
            chest.rotation=Quaternion.AngleAxis(-3.2f*ease,actor.right)*chest.rotation;
            if(leftShoulder) leftShoulder.position-=Vector3.up*(.017f*ease);
            if(rightShoulder) rightShoulder.position-=Vector3.up*(.014f*ease);
        }

        // Keep the kneeling excerpt balanced over the knees when the source
        // clip throws the upper body backwards. Correct only the excess pitch.
        internal void Kneel(Transform actor,float strength)
        {
            if (!spine || !chest || !head || !hips || strength<=0) return;
            Vector3 axis=actor.right;
            Vector3 posture=Vector3.ProjectOnPlane(head.position-hips.position,axis);
            if (posture.sqrMagnitude<.02f) return;
            float pitch=Vector3.SignedAngle(Vector3.up,posture,axis);
            float correction=Mathf.Clamp(6f-pitch,0,45)*strength;
            spine.rotation=Quaternion.AngleAxis(correction*.68f,axis)*spine.rotation;
            chest.rotation=Quaternion.AngleAxis(correction*.32f,axis)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(correction*.23f,axis)*head.rotation;
        }

        internal void Seated(Transform actor,float scale,float warning,float breath,float spoken,float glance)
        {
            float dt=Time.deltaTime;
            if(dt<=0 || !chest) return;
            float roll=Vector3.Dot(actor.right,Vector3.up)*Mathf.Rad2Deg;
            bank=Mathf.Lerp(bank,-roll*.82f,1-Mathf.Exp(-dt*3.1f));
            pause=Mathf.Lerp(pause,spoken,1-Mathf.Exp(-dt*(spoken>pause ? 7 : 2.5f)));
            float pitch=Vector3.Dot(actor.forward,Vector3.up)*Mathf.Rad2Deg;
            lean=Mathf.Lerp(lean,warning*5.4f+pause*2.9f+pitch*.64f,1-Mathf.Exp(-dt*3));
            Apply(actor,scale,lean+.85f*breath,warning*-3.7f+glance*6,bank+.75f*breath+warning*1.4f,breath+pause*1.9f);
        }

        void Apply(Transform actor,float scale,float pitch,float yaw,float roll,float breath)
        {
            Vector3 torque=(actor.right*pitch+Vector3.up*yaw+actor.forward*roll)*scale;
            float angle=torque.magnitude;
            if(angle>.001f)
            {
                if(spine) spine.rotation=Quaternion.AngleAxis(.36f*angle,torque)*spine.rotation;
                chest.rotation=Quaternion.AngleAxis((spine ? .64f : 1)*angle,torque)*chest.rotation;
                if(head) head.rotation=Quaternion.AngleAxis(-.46f*angle,torque)*head.rotation;
            }
            if(leftShoulder) leftShoulder.rotation=Quaternion.AngleAxis(-breath*scale,actor.forward)*leftShoulder.rotation;
            if(rightShoulder) rightShoulder.rotation=Quaternion.AngleAxis(.72f*breath*scale,actor.forward)*rightShoulder.rotation;
        }
    }
}
