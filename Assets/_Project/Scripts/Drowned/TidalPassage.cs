using System;
using UnityEngine;

namespace TheLightHouse
{
    // The surveyed curves include shoreline meshes without gameplay colliders.
    // Distance along one curve is reversible, including midway through a step.
    internal sealed class TidalPassage
    {
        [Serializable] internal sealed class Lane
        {
            public string id = "";
            public Vector3[] p = Array.Empty<Vector3>();
        }
        [Serializable] internal sealed class Atlas
        {
            public Lane[] lanes = Array.Empty<Lane>();
        }

        readonly Vector3[] points;
        readonly float[] metres;
        readonly float[] stations;
        readonly Transform root;
        readonly ShallowsPresentation actor;
        readonly ShoreWake wake;
        readonly float delay, returnDelay, pace, retreatPace, water;
        float at, goal, age, speed, stride, retreatTime, turnTime;
        int segment;
        bool outward, door, emerged, wet, retreating;
        public bool Live { get; private set; }
        public bool Concealed => retreating && at<=0 && root.position.y<water-2.05f;

        internal TidalPassage(Lane lane, int ordinal, Transform owner, ShallowsPresentation model,
            Vector3[] path, ShoreWake surface, float walkSpeed, float returnSpeed, float stagger)
        {
            root=owner;
            actor=model;
            wake=surface;
            water=surface.Level;
            points=lane.p;
            metres=new float[points.Length];
            for(int i=1;i<points.Length;i++)
                metres[i]=metres[i-1]+Vector3.Distance(points[i-1],points[i]);
            stations=new float[path.Length];
            for(int i=0;i<stations.Length;i++)
            {
                stations[i]=Mathf.Lerp(0,metres[^1],i/(float)(stations.Length-1));
                path[i]=Sample(stations[i]);
            }
            segment=0;
            // Interleave the coasts so neighbours do not break the surface together.
            delay=((ordinal*5+3)%14)*stagger;
            returnDelay=((ordinal*9+1)%14)*stagger;
            pace=walkSpeed*Mathf.Lerp(.89f,1.10f,((ordinal*3+7)%14)/13f);
            retreatPace=returnSpeed*Mathf.Lerp(.88f,1.09f,((ordinal*11+3)%14)/13f);
            stride=ordinal*.37f%1;
        }

        internal void Begin()
        {
            if(Live) return;
            Live=true;
            actor?.BeginPassage();
            root.position=points[0];
        }

        internal void Target(int index, bool atDoor)
        {
            goal=stations[index];
            door=atDoor;
        }

        internal void Divert(Vector3 target,float distance)
        {
            // Step towards the lure along the lane. A committed door step can be rejoined.
            Vector3 tangent=Sample(at+.4f)-Sample(at-.4f);
            bool towards=Vector3.Dot(target-root.position,tangent)>0 && !door;
            goal=Mathf.Clamp(at+(towards ? distance : -distance),Mathf.Min(at,3),metres[^1]);
            door=false;
        }

        internal void Return()
        {
            Begin();
            retreating=true;
            goal=0;
            door=false;
            speed=0;
            actor?.BeginDawnRetreat(Vector3.zero,1);
        }

        Vector3 Sample(float distance)
        {
            while(segment>0 && metres[segment]>distance) segment--;
            while(segment<points.Length-2 && metres[segment+1]<distance) segment++;
            float t=Mathf.InverseLerp(metres[segment],metres[segment+1],distance);
            return Vector3.Lerp(points[segment],points[segment+1],t);
        }

        internal void Tick(float dt,bool authorized)
        {
            if(!Live || dt<=0) return;
            age+=dt;
            if(retreating) retreatTime+=dt;
            bool emerging=!emerged && !retreating;
            if(!retreating && (age<delay || !authorized && !emerging))
            {
                actor?.HoldPassage();
                speed=0;
                return;
            }
            if(retreating && retreatTime<returnDelay) return;
            float destination=retreating ? 0 : Mathf.Max(2.8f,goal);
            float gap=Mathf.Abs(destination-at);
            bool reverse=destination<at;
            if(gap>.01f && outward!=reverse)
            {
                outward=reverse;
                turnTime=0;
                speed=0;
            }
            turnTime+=dt;
            float waterLoad=Mathf.InverseLerp(water+.16f,water-1.45f,root.position.y);
            float rate=(retreating ? retreatPace : pace)*Mathf.Lerp(1,.60f,waterLoad);
            float turn=outward ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1.14f,turnTime)) : 1;
            speed=Mathf.MoveTowards(speed,Mathf.Min(rate*turn,Mathf.Sqrt(6*gap)),dt*3.9f);
            float next=Mathf.MoveTowards(at,destination,speed*dt);
            Vector3 previous=root.position;
            root.position=Sample(next);
            at=next;
            float direction=outward ? -1 : 1;
            Vector3 ahead=Sample(at+direction*.66f)-Sample(at-direction*.22f);
            Vector3 step=root.position-previous;
            float distance=step.magnitude;
            if(at>=2.79f) emerged=true;
            bool submerged=retreating && at<2.65f;
            actor?.MovePassage(ahead,step/dt,waterLoad,submerged,door && gap<.05f);
            bool contact=root.position.y<water+.05f && root.position.y>water-1.88f;
            stride+=distance;
            if(contact && !wet || stride>.79f && distance>0)
            {
                stride=0;
                wake.Contact(root.position,contact,contact && !wet,retreating);
            }
            wet=contact;
        }
    }
}
