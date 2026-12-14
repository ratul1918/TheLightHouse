using UnityEngine;

namespace TheLightHouse
{
    public sealed class LogbookPickup : MonoBehaviour, IWorldPickup
    {
        static readonly Vector3 legacyWreckPosition = new(-5f, 3.35f, 6.8f);
        static readonly Vector3 legacyLeashPosition = new(-7f, .45f, 5.5f);
        static readonly Vector3 legacyKeeperSelectionPosition = new(10.42f, .66f, -14f);
        static readonly Vector3 legacyRebuiltFinalEntryPosition = new(-1.5f, 10.17f, 1.2f);
        static readonly Vector3 legacyFinalEntryPosition = new(-1.5f, 26.92f, 1.2f);
        const float LegacyPlacementTolerance = .03f;
        [SerializeField] LogbookPage page;
        [SerializeField] LogbookJournal journal;
        [SerializeField, Min(0f)] float surfaceClearance = .012f;
        [SerializeField] Color finalEntryPaper = new(.67f, .57f, .39f);
        internal string PageId => page ? page.id : null;
        bool held;
        public string Prompt => page && journal ? journal.CanRead(page) ? "Read logbook page" : "The entry is sealed" : null;
        public bool RequiresHold=>false;
        public bool CanReach => isActiveAndEnabled && !held && journal && journal.CanRead(page);
        void Awake()
        {
            PlaceLegacyClue();
            ItemDropAudio.Bind(this, ItemDropAudio.ItemKind.Page);
            if (!page || !page.lockedUntilPhoto || !TryGetComponent<MeshRenderer>(out var surface)) return;
            var paper = new MaterialPropertyBlock();
            surface.GetPropertyBlock(paper);
            paper.SetTexture("_BaseMap", Texture2D.whiteTexture);
            paper.SetColor("_BaseColor", finalEntryPaper);
            paper.SetFloat("_BumpScale", 0f);
            paper.SetFloat("_DetailNormalMapScale", 0f);
            paper.SetFloat("_OcclusionStrength", 0f);
            paper.SetFloat("_Smoothness", .22f);
            surface.SetPropertyBlock(paper);
        }

        void Start()
        {
            if (AtFormerLanternLanding()) FitCraneFinalEntry();
        }

        void PlaceLegacyClue()
        {
            if (!page || gameObject.scene.name != "Act4" || !TryGetComponent<Collider>(out var paper)) return;

            if (page.id == "keeper-selection" && IsAtLegacyPosition(legacyKeeperSelectionPosition) &&
                KeyItem.TryGetShedEvidenceSpot(out var shed))
            {
                PlaceOnSurface(paper, shed + Vector3.right * .42f, shed.y);
                return;
            }

            bool wreck = page.id == "marguerite-wreck" && IsAtLegacyPosition(legacyWreckPosition);
            bool leash = page.id == "lighthouse-leash" && IsAtLegacyPosition(legacyLeashPosition);
            if (!wreck && !leash) return;

            if (wreck && GameObject.Find("Window bench seat") is { } bench &&
                bench.TryGetComponent<Collider>(out var seat))
            {
                PlaceOnSurface(paper, seat.bounds.center, seat.bounds.max.y);
                return;
            }

            string roomId = wreck ? "keeper-room" : "storeroom";
            foreach (var room in FindObjectsByType<RoomTrigger>())
            {
                if (room.RoomId != roomId || room.gameObject.scene != gameObject.scene ||
                    !room.TryGetComponent<Collider>(out var volume)) continue;
                var bounds = volume.bounds;
                PlaceOnSurface(paper, bounds.center, bounds.min.y);
                return;
            }
        }

        public bool FitCraneFinalEntry()
        {
            if (!page || page.id != "crane-final-entry" || gameObject.scene.name != "Act4" ||
                !TryGetComponent<Collider>(out var paper)) return false;

            var stand = GameObject.Find("/Architecture Collision Overhaul/Keeper Bedroom Quarters Furnishings/Nightstand Body");
            if (!stand || !stand.TryGetComponent<Collider>(out var top)) return false;

            transform.localScale = new Vector3(.29f, .04f, .28f);
            Physics.SyncTransforms();
            var surface = top.bounds;
            var front = surface.center - new Vector3(.05f, 0f, .09f);
            PlaceOnSurface(paper, front, surface.max.y);
            return true;
        }

        bool AtFormerLanternLanding() =>
            page && page.id == "crane-final-entry" &&
            (IsAtLegacyPosition(legacyFinalEntryPosition) || IsAtLegacyPosition(legacyRebuiltFinalEntryPosition));

        bool IsAtLegacyPosition(Vector3 position) =>
            (transform.position - position).sqrMagnitude <= LegacyPlacementTolerance * LegacyPlacementTolerance;

        void PlaceOnSurface(Collider paper, Vector3 position, float surfaceHeight)
        {
            position.y = surfaceHeight + paper.bounds.extents.y + surfaceClearance;
            transform.position = position;
            paper.isTrigger = true;
        }

        public void Interact()
        {
            if (!CanReach) return;
            held = true; GameEvents.RaiseAudioCue(new("item.page.pickup",transform.position,.55f)); journal.CollectAndRead(page);
        }
        public void StopInteract() => held = false;
    }
}
