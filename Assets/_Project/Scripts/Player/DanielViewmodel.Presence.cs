using UnityEngine;

namespace TheLightHouse
{
    public sealed partial class DanielViewmodel
    {
        [SerializeField, Range(.08f,.35f)] float releaseDuration=.16f;
        [SerializeField, Range(.01f,.13f)] float armSwing=.079f;
        [SerializeField, Range(.1f,.35f)] float armWidth=.207f;
        [SerializeField, Range(.02f,.12f)] float palmClearance=.066f;
        float presence,effort,alarm,pain,shelter,respiration,air,progress;
        bool hunted;
        Vector3 drift,prior;
        int surfaceMask;

        void Threat(StalkerAI.StalkerState state) =>
            hunted=state is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot;

        void UpdatePresence(float dt,bool reduced,bool empty)
        {
            if(surfaceMask==0) surfaceMask=CollisionLayers.PlayerClearanceMask;
            float Ease(float a,float b,float rate) => Mathf.Lerp(a,b,1-Mathf.Exp(-rate*dt));
            effort=Ease(effort,1-player.Stamina.Normalized,2.2f);
            alarm=Ease(alarm,hunted ? 1 : 0,hunted ? 6 : 1.2f);
            pain=Ease(pain,health ? Mathf.Max(1-health.NormalizedHealth,health.IsBleeding ? .45f : 0) : 0,4);
            shelter=Ease(shelter,player.IsHidden ? 1 : 0,9);
            float down=Mathf.InverseLerp(.46f,.96f,-view.forward.y);
            float moving=player.Grounded ? Mathf.Clamp01(player.Speed/player.Settings.walkSpeed) : 0;
            float want=Mathf.Max(down,Mathf.Max(moving*.83f,Mathf.Max(pain,alarm)));
            bool covered=player.IsHidden && !reading && !(health && health.IsCaught);
            if(!empty && !covered) presence=0;
            else presence=Ease(presence,covered ? 1 : want,9-3*effort);
            var world=player.transform.position;
            Vector3 delta=world-prior;
            prior=world;
            if(delta.sqrMagnitude>.9f) { drift=Vector3.zero; delta=Vector3.zero; }
            delta.y=0;
            drift=Vector3.Lerp(drift,player.transform.InverseTransformDirection(delta.normalized)*moving,1-Mathf.Exp(-dt*7));
            progress=Ease(progress,player.IsSprinting ? 1 : 0,7);
            respiration+=dt*Mathf.Lerp(1.42f+effort*1.9f+alarm*1.6f,1.18f,shelter);
            air=reduced ? 0 : Mathf.Sin(respiration)*(.003f+effort*.007f+alarm*.004f)*(1-.72f*shelter);
        }

        void FreeHands(bool reduced)
        {
            float swing=reduced ? 0 : player.VisualStride*(1-shelter);
            float low=player.IsCrouching ? .018f : 0;
            float stress=Mathf.Max(alarm,pain);
            float rise=.034f*progress+.038f*stress+.066f*shelter;
            float y=-.258f+rise+low+air-.19f*(1-presence);
            float width=armWidth-.045f*shelter-.025f*stress;
            float curl=.19f+.15f*progress+.2f*stress+.14f*shelter+air;
            float bias=reduced ? 0 : drift.x*.034f;
            Present(left,-1,swing,width,y,bias,curl);
            Present(right,1,-swing,width,y,bias,curl);
        }

        void Present(Hand hand,float side,float beat,float width,float y,float bias,float curl)
        {
            float forward=beat*armSwing*Mathf.Lerp(.68f,1.26f,progress);
            Vector3 offset=new(side*width-bias,y+forward*.44f,.38f+forward-.027f*shelter);
            if(side<0) offset+=new Vector3(.058f,.029f,-.032f)*pain;
            Vector3 ray=view.TransformDirection(offset);
            if(Physics.SphereCast(view.position,palmClearance,ray.normalized,out var hit,ray.magnitude+.09f,
                surfaceMask,QueryTriggerInteraction.Ignore))
            {
                float obstruction=Mathf.Clamp01((ray.magnitude+.09f-hit.distance)/.22f);
                offset.z-=obstruction*.13f;
                offset.y-=obstruction*.17f;
            }
            hand.Pose(curl,view.TransformPoint(offset),1,gripTravel,forearmTravel,sleeveReachDegrees,Grip.Palm);
            hand.Twist(Quaternion.Euler(7-beat*5,side*3,side*(9+beat*5)));
            hand.LowerSleeveEdge(poseCamera,maximumSleeveSpan);
        }
    }
}
