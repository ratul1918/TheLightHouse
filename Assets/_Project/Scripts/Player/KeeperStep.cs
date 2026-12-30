using UnityEngine;

namespace TheLightHouse
{
    // Use the retargeted knee as the bend plane, then place the boot along actual travel.
    internal sealed class KeeperStep
    {
        readonly Transform thigh,shin,foot,toe;
        readonly int groundMask=CollisionLayers.PlayerClearanceMask;
        readonly float side;
        Vector3 anchor;
        bool planted;
        float contact;

        internal KeeperStep(Animator rig,bool left)
        {
            side=left ? -1 : 1;
            thigh=rig.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            shin=rig.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            toe=rig.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
            foot=rig.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
        }

        internal void Release() { planted=false; contact=0; }

        internal void Climb(GalleryEscape ladder)
        {
            Release();
            thigh.rotation=Quaternion.AngleAxis(-24,ladder.transform.right)*thigh.rotation;
            CraneFootPlant.SolveLimb(thigh,shin,foot,ladder.Contact(side>0,false));
        }

        internal void Fit(Transform root,Vector3 travel,float phase,float moving,float sprint,float crouch,
            float height,bool grounded,float dt,float cycle)
        {
            if(!grounded) { Release(); return; }
            // A planted boot must travel back exactly as fast as Daniel moves forward.
            float reach=Mathf.Lerp(.34f,.42f,sprint);
            float stance=Mathf.Clamp(2*reach/Mathf.Max(cycle,.1f),.2f,.6f);
            float swing=Mathf.InverseLerp(stance,1,phase);
            float progress=swing>0 ? Mathf.SmoothStep(-1,1,swing) : 1-2*phase/stance;
            var local=new Vector3(side*(.143f+crouch*.03f),0,-.036f+crouch*.07f);
            local+=travel*(reach*progress);
            local.x=side*Mathf.Max(.072f,side*local.x);
            var goal=root.TransformPoint(local);
            if(!Physics.Raycast(goal+Vector3.up*.49f,Vector3.down,out var ground,1.08f,
                groundMask,QueryTriggerInteraction.Ignore) || ground.normal.y<.53f)
            { Release(); return; }
            goal.y=ground.point.y+height;
            float lift=Mathf.Sin(swing*Mathf.PI)*moving;
            goal.y+=lift*Mathf.Lerp(.115f,.245f,sprint);
            bool support=moving<.08f || phase<stance;
            if(planted && (!support || (anchor-goal).sqrMagnitude>.034f)) planted=false;
            if(!planted && support) { anchor=goal; planted=true; }
            contact=Mathf.MoveTowards(contact,planted ? 1 : 0,dt*18);
            var target=Vector3.Lerp(goal,anchor,contact);
            // Deep crouches need a forward bend even when the rest knee is almost straight.
            var bend=Vector3.ProjectOnPlane(shin.position-thigh.position,target-thigh.position);
            if(Vector3.Dot(bend,root.forward)<.04f)
                thigh.rotation=Quaternion.AngleAxis(-10,root.right)*thigh.rotation;
            CraneFootPlant.SolveLimb(thigh,shin,foot,target);
            if(toe)
            {
                var aim=Vector3.ProjectOnPlane(toe.position-foot.position,Vector3.up);
                float yaw=Vector3.SignedAngle(aim,root.forward,Vector3.up)+side*7;
                foot.rotation=Quaternion.AngleAxis(Mathf.Clamp(yaw,-42,42)*(1-lift),Vector3.up)*foot.rotation;
            }
            var align=Quaternion.FromToRotation(Vector3.up,ground.normal);
            foot.rotation=Quaternion.Slerp(Quaternion.identity,align,.72f*(1-lift))*foot.rotation;
        }
    }
}
