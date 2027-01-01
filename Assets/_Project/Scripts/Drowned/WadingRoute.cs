using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    // Retain the story's waypoint index while the body follows the actual walkable route.
    internal sealed class WadingRoute
    {
        readonly TidalFooting tide;
        readonly ShallowsPresentation actor;
        readonly Transform root;
        readonly NavMeshPath path = new();
        readonly Vector3[] corners = new Vector3[64];
        readonly float pace;
        int count,index;
        float stride, speed;
        internal bool Arrived => index >= count;

        internal WadingRoute(TidalFooting water, ShallowsPresentation model, Transform body, float rate)
        {
            tide=water;
            actor=model;
            root=body;
            pace=rate;
            actor?.BeginPassage();
            root.position=Ground(root.position);
        }

        Vector3 Ground(Vector3 at)
        {
            if (at.x>12 && tide.Floor(at,out var floor)) return floor;
            return at;
        }

        internal bool Reachable(Vector3 start, Vector3 point) =>
            NavMesh.SamplePosition(Ground(start),out var from,1.5f,NavMesh.AllAreas) &&
            NavMesh.SamplePosition(Ground(point),out var to,1.6f,NavMesh.AllAreas) &&
            NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path) &&
            path.status==NavMeshPathStatus.PathComplete;

        internal bool Set(Vector3 point)
        {
            if (!Reachable(root.position,point)) return false;
            count=path.GetCornersNonAlloc(corners);
            index=1;
            return true;
        }

        internal void Tick(bool allowed,bool atDoor)
        {
            float dt=Time.deltaTime;
            if (dt<=0) return;
            bool last=!allowed && actor && actor.Completing(); // Let the boot he is swinging come down.
            if (!allowed && !last)
            {
                speed=0;
                actor?.HoldPassage();
                return;
            }
            if (Arrived)
            {
                actor?.MovePassage(root.forward,Vector3.zero,0,false,atDoor);
                return;
            }
            var before=root.position;
            var delta=Vector3.ProjectOnPlane(corners[index]-before,Vector3.up);
            float load=Mathf.Clamp01(tide.Depth(before)/.52f);
            float facing=actor ? actor.Alignment(delta) : 1;
            float want=pace*Mathf.Lerp(1,.52f,load)*facing*(last ? .75f : 1);
            if (index==count-1) want=Mathf.Min(want,Mathf.Sqrt(2.4f*delta.magnitude)+.05f);
            speed=Mathf.MoveTowards(speed,want,dt*(want>speed ? 1.8f : 3));
            var next=Vector3.MoveTowards(before,before+delta,speed*dt);
            if (next.x>12) next=Ground(next);
            else if (NavMesh.SamplePosition(next,out var hit,.6f,NavMesh.AllAreas)) next.y=hit.position.y;
            root.position=next;
            if (delta.magnitude<=speed*dt+.005f) index++;
            var velocity=(next-before)/dt;
            actor?.MovePassage(delta,velocity,load*.62f,false,Arrived && atDoor);
            stride+=Vector3.Distance(next,before);
            var boot=next;
            bool plant=actor && actor.Footfall(out boot);
            if (load>0 && (plant && stride>.16f || stride>.78f))
            {
                tide.Wake.Contact(plant ? boot : next,true,false,false,velocity,load);
                stride=0;
            }
        }
    }
}
