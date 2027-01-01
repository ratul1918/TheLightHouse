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
            [NonSerialized] internal bool witnessed;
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
        bool released;
        readonly float strideBias, ebbPhase;
        int segment;
        bool outward, door, emerged, wet, retreating;
        public bool Live { get; private set; }
        public bool Arrived => door && at>=metres[^1]-.005f;
        public bool Concealed => retreating && at<=0 && root.position.y<wake.Height(root.position)-2.05f;

        readonly TidalPassage[] traffic;
        readonly int priority;
        readonly bool pierGroup;
        readonly Atlas survey;
        float releaseBlend;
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
                if(delta.sqrMagnitude>2.56f || Vector3.Dot(direction,delta)<=0) continue;
                if(Vector3.Dot(direction,peer.root.forward)<.45f && priority<peer.priority) continue;
                flow=Mathf.Min(flow,Mathf.Lerp(.38f,1,Mathf.InverseLerp(.58f,1.6f,delta.magnitude)));
            }
            return flow;
        }

        internal TidalPassage(Atlas atlas, int ordinal, Transform owner, ShallowsPresentation model,
            Vector3[] path, ShoreWake surface, float walkSpeed, float returnSpeed, float stagger)
        {
            var lane=atlas.lanes[ordinal];
            priority=ordinal;
            survey=atlas;
            traffic=atlas.traffic??=new TidalPassage[atlas.lanes.Length];
            traffic[ordinal]=this;
            nextCheck=.009f*ordinal;
            root=owner;
            actor=model;
            wake=surface;
            water=surface.Level;
            points=lane.p;
            // Retain a rear guard beside the pier, not merely on distant side beaches.
            var apron=points[^1];
            pierGroup=apron.z< -10 && Mathf.Abs(apron.x)<4.5f;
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
            // Keep the surveyed routes. Separate the pivot from the shared dawn signal.
            ebbPhase = Mathf.Repeat((ordinal+1)*.618034f,1f);
            strideBias = Mathf.Repeat((ordinal+3)*.414214f,1f);
            returnDelay=.42f+((ordinal*9+1)%14)*stagger+ebbPhase*.57f;
            pace=walkSpeed*Mathf.Lerp(.89f,1.10f,((ordinal*3+7)%14)/13f);
            retreatPace=returnSpeed*Mathf.Lerp(.84f,1.12f,((ordinal*11+3)%14)/13f);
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

        // Legacy dawn checkpoints store the beat, not individual root transforms.
        // Reconstruct the end of the siege only during scene restoration.
        internal void RestoreSiege()
        {
            Begin();
            at=goal=metres[^1];
            root.position=Sample(at);
            emerged=true;
        }

        internal void Return()
        {
            Begin();
            retreating=true;
            goal=0;
            door=false;
            speed=0;
            // Unobserved lanes may still be in a stride or a door reach.
            // Blend into the retreat independently when that actor is due.
            actor?.HoldPassage();
        }

        Vector3 Sample(float distance)
        {
            while(segment>0 && metres[segment]>distance) segment--;
            while(segment<points.Length-2 && metres[segment+1]<distance) segment++;
            float t=Mathf.InverseLerp(metres[segment],metres[segment+1],distance);
            return Vector3.Lerp(points[segment],points[segment+1],t);
        }

        static readonly Unity.Profiling.ProfilerMarker costRetreatStep=new("Keeper.RetreatStep");
        internal void Tick(float dt,bool authorized)
        {
            using var sample=costRetreatStep.Auto();
            if(!Live || dt<=0) return;
            bool last=!authorized && actor && actor.Completing(); // Let the boot he is swinging come down.
            authorized|=last;
            age+=dt;
            if(retreating) retreatTime+=dt;
            bool emerging=!emerged && !retreating;
            if(!retreating && (age<delay || !authorized && !emerging))
            {
                actor?.HoldPassage();
                speed=0;
                return;
            }
            if(retreating && !released)
            {
                // The rear ranks hesitate, shift weight and turn independently.
                // Neither the objective nor the exit from the lane depends on sight.
                float hesitation=pierGroup ? 6.8f+5.6f*ebbPhase : priority%3==0 ? 0 : priority%3==1 ? 3.4f : 7.6f;
                if(retreatTime<returnDelay+hesitation)
                {
                    Vector3 back=Sample(at-.8f)-root.position;
                    float surveyTurn=Mathf.SmoothStep(0,1,retreatTime/(1+hesitation));
                    actor?.MovePassage(Quaternion.AngleAxis((1-surveyTurn)*105*(priority%2==0?1:-1),Vector3.up)*back,
                        Vector3.zero,0,false,false);
                    return;
                }
                released=true;
                actor?.BeginDawnRetreat(Vector3.zero,1);
                stride=0;
                wet=root.position.y<wake.Height(root.position)+.05f;
            }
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
            // The first loaded step as the shoulders break the surface is shorter.
            if (emerging)
            {
                float rise=Mathf.InverseLerp(1.62f,.42f,surface-root.position.y);
                rate*=1-.29f*Mathf.Sin(Mathf.PI*rise);
            }
            if(retreating)
            {
                // Slow, independent changes of pace over the shelf, separate from
                // the existing boot cadence. Always drive playback from actual travel.
                // Keep the last rank trudging while Daniel descends. Accelerate
                // smoothly on sight, or release unconditionally on the clock.
                if(pierGroup || priority%3==2)
                {
                    releaseBlend=Mathf.MoveTowards(releaseBlend,survey.witnessed || retreatTime>32 ? 1 : 0,dt*.55f);
                    rate*=Mathf.Lerp(pierGroup ? .46f : .52f,1,releaseBlend);
                }
                float swell = Mathf.Sin(at*(.51f+.19f*strideBias)+ebbPhase*6.283185f);
                float depth=surface-root.position.y;
                float knee=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.52f,depth));
                float chest=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.85f,1.38f,depth));
                float check=Mathf.Max(0,-swell);
                // Short hesitation at the wash, staggered by lane. The route
                // distance still drives both the boots and the wake.
                rate *= (1+.07f*swell-.105f*check*check*knee*(1-chest))*
                    (1-.07f*knee-.11f*chest);
            }
            if(actor)rate*=actor.StrideFactor;
            float turn=actor ? actor.Alignment(ahead) : 1;
            rate*=PaceLimit(ahead.normalized)*(1-.28f*Mathf.Abs(ahead.normalized.y));
            // Settle before a switchback instead of skating while the feet turn.
            float limit=Mathf.Min(rate*turn,Mathf.Sqrt(6*gap));
            speed=Mathf.MoveTowards(speed,limit,dt*(speed>limit ? 4.8f : Mathf.Lerp(3.25f,1.8f,waterLoad)));
            if(turn<=.01f)speed=0;
            if(retreating && gap>.01f) speed=Mathf.Min(speed,rate*Mathf.Sqrt(turn));
            if(last) speed=Mathf.Min(speed,rate*.75f);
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
            bool stepDue=(planted && stride>.18f) || stride>Mathf.Lerp(.94f,.59f,waterLoad)*(retreating ? .87f+.2f*strideBias : 1f);
            if(distance>0 && (contact && !wet || stepDue))
            {
                stride=0;
                Vector3 point=planted && waterLoad<.4f ? boot : root.position;
                wake.Contact(point,contact,contact && !wet,retreating,step/dt,waterLoad,actor:root,variant:priority%3);
            }
            wet=contact;
        }
    }
}
