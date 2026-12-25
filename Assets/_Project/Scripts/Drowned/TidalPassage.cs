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
            [NonSerialized] internal TidalPassage[] traffic;
            public Lane[] lanes = Array.Empty<Lane>();
        }

        readonly Vector3[] points;
        readonly float[] metres;
        readonly float[] stations;
        readonly Transform root;
        readonly ShallowsPresentation actor;
        readonly ShoreWake wake;
        readonly float shelf, delay, returnDelay, pace, retreatPace, water;
        float at, goal, age, speed, stride, retreatTime;
        int segment;
        bool outward, door, emerged, wet, retreating;
        public bool Live { get; private set; }
        public bool Arrived => door && at>=metres[^1]-.005f;
        public bool Concealed => retreating && at<=0 && root.position.y<wake.Height(root.position)-2.05f;

        readonly TidalPassage[] traffic;
        readonly int priority;
        float nextCheck, flow=1;

        // Yield along the surveyed path, never sidestep into a wall or onto a different shelf.
        float PaceLimit(Vector3 direction)
        {
            if (age<nextCheck) return flow;
            nextCheck=age+.11f;
            flow=1;
            foreach(var peer in traffic)
            {
                if(peer==null || peer==this || !peer.Live || !peer.root || peer.Concealed) continue;
                var delta=peer.root.position-root.position;
                if(delta.sqrMagnitude>1.44f || Vector3.Dot(direction,delta)<=0) continue;
                if(Vector3.Dot(direction,peer.root.forward)<.45f && priority<peer.priority) continue;
                flow=Mathf.Min(flow,Mathf.Lerp(.38f,1,Mathf.InverseLerp(.5f,1.2f,delta.magnitude)));
            }
            return flow;
        }

        internal TidalPassage(Atlas atlas, int ordinal, Transform owner, ShallowsPresentation model,
            Vector3[] path, ShoreWake surface, float walkSpeed, float returnSpeed, float stagger)
        {
            var lane=atlas.lanes[ordinal];
            priority=ordinal;
            traffic=atlas.traffic??=new TidalPassage[atlas.lanes.Length];
            traffic[ordinal]=this;
            nextCheck=.009f*ordinal;
            root=owner;
            actor=model;
            wake=surface;
            water=surface.Level;
            points=lane.p;
            metres=new float[points.Length];
            for(int i=1;i<points.Length;i++)
                metres[i]=metres[i-1]+Vector3.Distance(points[i-1],points[i]);
            // The first shallow shelf is a staging point, never an attack step.
            int shore=1;
            float level=water-Mathf.Lerp(.18f,.44f,(ordinal*5%14)/13f);
            while(shore<points.Length-1 && points[shore].y<level) shore++;
            shelf=Mathf.Lerp(metres[shore-1],metres[shore],Mathf.InverseLerp(points[shore-1].y,points[shore].y,level));
            stations=new float[path.Length];
            for(int i=0;i<stations.Length;i++)
            {
                stations[i]=Mathf.Lerp(shelf,metres[^1],i/(float)(stations.Length-1));
                path[i]=Sample(stations[i]);
            }
            path[0]=points[0];
            segment=0;
            // Interleave the coasts so neighbours do not break the surface together.
            delay=((ordinal*5+3)%14)*stagger;
            returnDelay=.72f+((ordinal*9+1)%14)*stagger;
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
            goal=Mathf.Clamp(at+(towards ? distance : -distance),Mathf.Min(at,shelf),metres[^1]);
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
            float destination=retreating ? 0 : emerging ? shelf : Mathf.Max(shelf,goal);
            float gap=Mathf.Abs(destination-at);
            bool reverse=destination<at;
            if(gap>.01f && outward!=reverse)
            {
                outward=reverse;
                speed=0;
            }
            float surface=wake.Height(root.position);
            float waterLoad=Mathf.InverseLerp(surface+.04f,surface-1.45f,root.position.y);
            float direction=outward ? -1 : 1;
            Vector3 ahead=Sample(at+direction*.66f)-Sample(at-direction*.22f);
            float rate=(retreating ? retreatPace : pace)*Mathf.Lerp(1,.60f,waterLoad);
            if(actor)rate*=actor.StrideFactor;
            float turn=actor ? actor.Alignment(ahead) : 1;
            rate*=PaceLimit(ahead.normalized)*(1-.28f*Mathf.Abs(ahead.normalized.y));
            speed=Mathf.MoveTowards(speed,Mathf.Min(rate*turn,Mathf.Sqrt(6*gap)),dt*3.9f);
            float next=Mathf.MoveTowards(at,destination,speed*dt);
            Vector3 previous=root.position;
            root.position=Sample(next);
            at=next;
            Vector3 step=root.position-previous;
            float distance=step.magnitude;
            if(at>=shelf-.001f) emerged=true;
            bool submerged=retreating && root.position.y<surface-1.58f && at<2.65f;
            actor?.MovePassage(ahead,step/dt,waterLoad,submerged,Arrived);
            bool contact=root.position.y<surface+.05f && root.position.y>surface-1.88f;
            stride+=distance;
            Vector3 boot=root.position;
            bool planted=actor && actor.Footfall(out boot);
            // Culled skeletons have no boot samples. Bound their cadence by arc length.
            bool stepDue=(planted && stride>.18f) || stride>Mathf.Lerp(.94f,.59f,waterLoad);
            if(distance>0 && (contact && !wet || stepDue))
            {
                stride=0;
                Vector3 point=planted && waterLoad<.4f ? boot : root.position;
                wake.Contact(point,contact,contact && !wet,retreating,step/dt,waterLoad);
            }
            wet=contact;
        }
    }
}
