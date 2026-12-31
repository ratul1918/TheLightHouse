using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    public sealed class DoorwayBlock : MonoBehaviour
    {
        [SerializeField] FinaleSettings settings;
        [SerializeField] Transform crane;
        [SerializeField] Transform blockPose;
        [SerializeField] Transform stepAsidePose;
        [SerializeField] CatchSequence catchSequence;
        internal bool IsBlocking { get; private set; }
        void OnEnable()=>GameEvents.StoryBeatTriggered+=Beat;
        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            StopAllCoroutines();
            IsBlocking = false;
        }
        void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A5-B04")StartCoroutine(Block());}
        internal void RestoreClearance()
        {
            StopAllCoroutines();
            IsBlocking = false;
            if (catchSequence) catchSequence.enabled = false;
            if (crane && stepAsidePose) crane.SetPositionAndRotation(stepAsidePose.position, stepAsidePose.rotation);
        }

        [SerializeField,Min(.1f)] float stepSeconds=1.12f;
        [SerializeField,Min(.1f)] float turnSpeed=225;
        [SerializeField,Min(.1f)] float anchorSearch=1.35f;

        internal void ReleaseForShore()
        {
            StopAllCoroutines();
            IsBlocking=false;
        }

        IEnumerator Block()
        {
            IsBlocking=true;
            if(catchSequence) catchSequence.enabled=false;
            GameEvents.RaiseObjectiveChanged("Get to the dock");
            if (KeeperChoice.CraneGone) { yield return new WaitForSeconds(1.5f); IsBlocking=false; yield break; }
            GameEvents.RequestDialogue(new("","Crane braces himself in the doorway."));
            float until=Time.time+(settings ? settings.doorwayBlockDuration : 4);
            // The pursuit agent releases at dawn. Walk its baked corridors without
            // reactivating pursuit or extending the escape gate on a long path.
            yield return null;
            if(crane && blockPose)
                yield return Cross(blockPose,settings ? settings.craneSpeed : 4,until);
            while(Time.time<until-stepSeconds) yield return null;
            if(crane && stepAsidePose)
                yield return Cross(stepAsidePose,2.35f,until);
            while(Time.time<until) yield return null;
            IsBlocking=false;
        }

        IEnumerator Cross(Transform destination,float pace,float until)
        {
            var agent=crane.GetComponent<NavMeshAgent>();
            if(!agent) yield break;
            var filter=new NavMeshQueryFilter { agentTypeID=agent.agentTypeID,areaMask=agent.areaMask };
            var route=new NavMeshPath();
            if(!NavMesh.SamplePosition(crane.position,out var from,anchorSearch,filter) ||
               !NavMesh.SamplePosition(destination.position,out var to,anchorSearch,filter) ||
               !NavMesh.CalculatePath(from.position,to.position,filter,route) ||
               route.status!=NavMeshPathStatus.PathComplete) yield break;
            var corners=route.corners;
            float speed=0;
            for(int i=0;i<corners.Length;i++)
            {
                while(Vector3.Distance(crane.position,corners[i])>.015f)
                {
                    if(Time.time>=until) IsBlocking=false;
                    float dt=Time.deltaTime;
                    var delta=corners[i]-crane.position;
                    var tangent=Vector3.ProjectOnPlane(delta,Vector3.up);
                    var facing=tangent.sqrMagnitude>.001f ? Quaternion.LookRotation(tangent) : crane.rotation;
                    float arrival=i==corners.Length-1 ? Mathf.InverseLerp(1.1f,.15f,delta.magnitude) : 0;
                    crane.rotation=Quaternion.RotateTowards(crane.rotation,Quaternion.Slerp(facing,destination.rotation,arrival),turnSpeed*dt);
                    speed=Mathf.MoveTowards(speed,Mathf.Lerp(pace,.76f,arrival),dt*8);
                    crane.position=Vector3.MoveTowards(crane.position,corners[i],speed*dt);
                    yield return null;
                }
            }
        }
    }
}
