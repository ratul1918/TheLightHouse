using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter))]
    public sealed class HiddenCellarRoom : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform shelf;
        [SerializeField] ActFourSettings settings;
        [SerializeField] string prompt="Slide the false shelf";
        Vector3 closed,open;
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
        }

        internal void Restore(bool value)
        {
            Initialize();
            revealed = value;
            held = false;
            shelf.localPosition = revealed ? open : closed;
        }
        void Update(){if(revealed)shelf.localPosition=Vector3.MoveTowards(shelf.localPosition,open,(settings?settings.shelfSpeed:1.2f)*Time.deltaTime);}
        public void Interact(){if(held||revealed)return;held=true;revealed=true;GameEvents.RaiseAudioCue(new("door.shelf",transform.position,.75f));GetComponent<NoiseEmitter>().Emit(settings?settings.shelfNoise:10f);GameEvents.RaiseStorySignal("hidden-room-found");GameEvents.RaiseObjectiveChanged("Find the source of Marta's voice");}
        public void StopInteract()=>held=false;
    }
}
