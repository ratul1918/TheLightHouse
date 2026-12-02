using System.Collections;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class BoatEnding : MonoBehaviour, IInteractable
    {
        [SerializeField] LogbookReaderUI reader;
        [SerializeField] Boatman boatman;
        [SerializeField] string nextKeeperName = "Elias Ward";
        [SerializeField] string ledgerTitle = "Harbor Board Keeper Ledger";
        bool available, started;
        FirstPersonController player;

        public string Prompt => available && !started ? "Board the morning boat" : null;
        public bool RequiresHold => false;

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            if (player) player.UnlockControls(this);
        }
        void Beat(StoryBeatTriggeredEvent e) { if (e.Id == "A5-B05") available = true; }

        public void Interact()
        {
            if (!available || started || !boatman || !boatman.CanDepartInFinale || !reader) return;
            started = true;
            StartCoroutine(DepartureAndEpilogue());
        }

        IEnumerator DepartureAndEpilogue()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            if (player) player.LockControls(this, lockLook: true);
            yield return boatman.DepartInFinale(new("Boatman", "Sit down. We leave Harrow Rock behind."));
            reader.Show(ledgerTitle, $"Daniel Hale\n\nMarta's hand: Next keeper — {nextKeeperName}", strikeFirstLine: true);
            if (!reader.IsOpen)
            {
                if (player) player.UnlockControls(this);
                yield break;
            }
            while (reader.IsOpen) yield return null;
            GameEvents.RaiseLedgerEndingRead();
            GameEvents.RaiseStorySignal("next-keeper");
        }

        public void StopInteract() { }
    }
}
