using UnityEngine;
using UnityEngine.AI;
namespace TheLightHouse
{
    public sealed class StalkerSpawner : MonoBehaviour
    {
        [SerializeField] GameObject stalker;
        [SerializeField] Transform spawn;
        [SerializeField] string beatId="A2-B03";
        void OnEnable()=>GameEvents.StoryBeatTriggered+=Beat;
        void OnDisable()=>GameEvents.StoryBeatTriggered-=Beat;
        void Awake(){if(stalker)stalker.SetActive(false);}
        void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == beatId) Spawn();
        }
        internal void Spawn()
        {
            if(!stalker||!spawn||stalker.activeSelf)return;
            var agent=stalker.GetComponent<NavMeshAgent>();
            var filter=new NavMeshQueryFilter { agentTypeID=agent.agentTypeID, areaMask=agent.areaMask };
            if (!NavMesh.SamplePosition(spawn.position, out var hit, spawnSnapDistance, filter))
            {
                Debug.LogError("Crane's spawn has no nearby baked navigation surface.", this);
                return;
            }
            stalker.transform.SetPositionAndRotation(hit.position,spawn.rotation);
            stalker.SetActive(true);
        }
        [SerializeField, Min(.1f)] float spawnSnapDistance = 2f;
    }
}
