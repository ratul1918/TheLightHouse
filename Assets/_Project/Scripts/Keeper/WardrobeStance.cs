using UnityEngine;

namespace TheLightHouse
{
    internal sealed class WardrobeStance
    {
        [System.Serializable]
        sealed class Guide
        {
            public Vector3[] spine=null, leftArm=null, rightArm=null, gaze=null;
        }

        readonly Guide guide;
        readonly Transform chest, neck, head;
        readonly Arm left, right;
        readonly struct Arm
        {
            readonly Transform upper, lower, wrist, knuckle;
            public Arm(Animator actor, bool left)
            {
                upper=actor.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                lower=actor.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                wrist=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                knuckle=actor.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
            }

            public void Fit(Vector3[] path,Quaternion view,float weight)
            {
                Aim(upper,lower,view*(path[1]-path[0]),weight);
                Aim(lower,wrist,view*(path[2]-path[1]),weight);
                if(knuckle) Aim(wrist,knuckle,view*(path[3]-path[2]),weight);
            }
        }

        internal WardrobeStance(Animator actor)
        {
            guide=JsonUtility.FromJson<Guide>(Resources.Load<TextAsset>("KeeperStance").text);
            chest=actor.GetBoneTransform(HumanBodyBones.Chest);
            neck=actor.GetBoneTransform(HumanBodyBones.Neck);
            head=actor.GetBoneTransform(HumanBodyBones.Head);
            left=new Arm(actor,true);
            right=new Arm(actor,false);
        }

        // Rotate each existing segment toward the Sculta sweep without scaling the skin.
        static void Aim(Transform joint,Transform end,Vector3 direction,float weight)
        {
            var turn=Quaternion.FromToRotation(end.position-joint.position,direction);
            joint.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*joint.rotation;
        }

        internal void Apply(Quaternion view,float weight,float idleYaw,float idleRoll)
        {
            var spine=guide.spine;
            var original=head.rotation;
            Aim(chest,neck,view*(spine[2]-spine[1]),weight);
            Aim(neck,head,view*(spine[3]-spine[2]),weight);
            var gaze=guide.gaze[1]-guide.gaze[0];
            var turn=Quaternion.FromToRotation(Vector3.back,gaze)*Quaternion.Euler(0,-idleYaw,idleRoll);
            head.rotation=Quaternion.Slerp(Quaternion.identity,view*turn*Quaternion.Inverse(view),weight)*original;
            left.Fit(guide.leftArm,view,weight);
            right.Fit(guide.rightArm,view,weight);
        }
    }
}
