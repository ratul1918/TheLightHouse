using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// Act IV. The ones that stand in the yard are always in the same places. These are not: whenever Daniel is
    /// under the open sky long enough, one comes on foot, and never from the side the last ones took.
    /// </summary>
    public sealed class YardHunt : MonoBehaviour
    {
        [SerializeField, Min(0)] float first = 3.5f;
        [SerializeField, Min(1)] float every = 15;
        [SerializeField] Vector2 from = new(7, 16);
        [SerializeField, Min(.1f)] float pace = 2.2f;
        [SerializeField, Min(1)] float stays = 16;
        FirstPersonController player;
        PlayerHealthState health;
        DrownedManager shore;
        StoryDirector story;
        StalkerAI crane;
        float outside, next, nextLook;
        bool open;

        internal static void Begin(GameObject host, int act) { if (act == 4 && !DeviceShowcase.Active) host.AddComponent<YardHunt>(); }

        void OnEnable() => GameEvents.PlayerRespawned += Again;
        void OnDisable() => GameEvents.PlayerRespawned -= Again;

        void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            shore = FindAnyObjectByType<DrownedManager>();
            story = FindAnyObjectByType<StoryDirector>();
            crane = FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            if (!player || !shore || !story) { enabled = false; return; }
            health = player.GetComponent<PlayerHealthState>();
            next = first * Peril.Grace;
        }

        void Again()
        {
            outside = 0;
            next = first * Peril.Grace;
            if (shore) foreach (var walker in shore.Callers) Destroy(walker.gameObject);
        }

        // He is busy with Crane, or with the gate. One thing at a time.
        bool Spared => health.IsCaught || health.IsHidden || health.IsRecoveringFromCheckpoint || health.Suspended || !player.MovementEnabled ||
            MiniGameScreen.IsOpen || LogbookReaderUI.Reading || GateInterception.AwaitingExit || GateInterception.Defending || story.HasCompleted("A4-B06") ||
            crane && crane.isActiveAndEnabled && !crane.PostRevealMode && crane.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot;

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + .4f;
                var feet = player.transform.position;
                bool was = open;
                open = feet.y < 1.6f && feet.y > -1 && !Physics.Raycast(feet + Vector3.up * 1.9f, Vector3.up, 14, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore);
                if (was && !open) foreach (var walker in shore.Callers) walker.Leave();
            }
            if (!open || Spared) return;
            outside += Time.deltaTime;
            if (outside < next || shore.Callers.Count > 0) return;
            next = outside + (shore.Send(player.transform, from, pace / Peril.Reach, stays) ? every * Peril.Between : 1.5f);
        }
    }
}
