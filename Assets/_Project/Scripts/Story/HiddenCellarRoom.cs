using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter))]
    public sealed class HiddenCellarRoom : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform shelf;
        [SerializeField] ActFourSettings settings;
        [SerializeField] string prompt="Slide the false shelf";
        Vector3 closed,open;
        NavMeshObstacle obstacle;
        bool held,revealed,initialized;
        public bool IsRevealed => revealed;
        public string Prompt=>revealed?"Hidden room revealed":prompt;
        public bool RequiresHold=>false;
        void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (!shelf) shelf = transform;
            closed = shelf.localPosition;
            open = closed + Vector3.right * (settings ? settings.shelfTravel : 1.8f);
            if (Application.isPlaying && shelf.TryGetComponent<BoxCollider>(out var bounds))
            {
                obstacle = shelf.GetComponent<NavMeshObstacle>();
                if (!obstacle) obstacle = shelf.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = bounds.center;
                obstacle.size = bounds.size;
                obstacle.carving = true;
            }
        }

        internal void Restore(bool value)
        {
            Initialize();
            revealed = value;
            held = false;
            shelf.localPosition = revealed ? open : closed;
            if (obstacle) obstacle.enabled = !revealed;
        }
        void Update()
        {
            if (!revealed) return;
            shelf.localPosition = Vector3.MoveTowards(shelf.localPosition, open,
                (settings ? settings.shelfSpeed : 1.2f) * Time.deltaTime);
            if (obstacle && shelf.localPosition == open) obstacle.enabled = false;
        }
        public void Interact(){if(held||revealed)return;held=true;revealed=true;GameEvents.RaiseAudioCue(new("door.shelf",transform.position,.75f));GetComponent<NoiseEmitter>().EmitAt(transform.position, settings?settings.shelfNoise:10f, true);GameEvents.RaiseStorySignal("hidden-room-found");if(gameObject.scene.name=="Act4")ActFourGate.Guide("Find the source of Marta's voice");}
        public void StopInteract()=>held=false;
    }
}
