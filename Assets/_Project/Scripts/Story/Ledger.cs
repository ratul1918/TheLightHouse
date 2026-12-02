using UnityEngine;

namespace TheLightHouse
{
    public sealed class Ledger : MonoBehaviour, IReachInteraction
    {
        [SerializeField] LogbookReaderUI reader;
        [SerializeField] string entryId="HarborBoardLedger";
        [SerializeField] string title="Harbor Board Keeper Ledger";
        [SerializeField,TextArea(8,16)] string entries="03 October 1911 — Daniel Hale — selected weeks before arrival. Carries sufficient guilt: abandoned six sailors in the storm.";
        [SerializeField] RecordedTransmitter recording;
        bool held,read;
        public string Prompt=>recording && !recording.HasDiscovered ? "Identify the recording first" : "Read the harbor ledger";
        public bool RequiresHold=>false;
        public bool CanReach => isActiveAndEnabled && !held && (!recording || recording.HasDiscovered);
        void Awake() => ItemDropAudio.Bind(this, ItemDropAudio.ItemKind.Ledger);
        public void Interact(){if(held || (recording && !recording.HasDiscovered))return;held=true;GameEvents.RaiseAudioCue(new("item.ledger.pickup",transform.position,.6f));reader?.Show(title,entries);if(read)return;read=true;GameEvents.RaiseLedgerRead(new(entryId));GameEvents.RaiseItemCollected(new(entryId));GameEvents.RaiseStorySignal("daniel-chosen");GameEvents.RaiseObjectiveChanged("Find the key to Crane's room");}
        internal void RestoreRead() => read = true;
        public void StopInteract()=>held=false;
    }
}
