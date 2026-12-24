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
        [SerializeField] Vector3 ledgerInView = new(.46f, -.20f, .68f);
        [SerializeField] Vector3 ledgerTilt = new(-52f, -12f, 7f);
        [SerializeField, Min(.1f)] float ledgerScale = .63f;
        bool available, started;
        GameObject ledgerVisual;
        HudRoot hud;
        FirstPersonController player;

        public string Prompt => available && !started ? "Board the morning boat" : null;
        public bool RequiresHold => false;

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            if (player) player.UnlockControls(this);
            if (hud) hud.SetEpiloguePresentation(false);
            if (ledgerVisual) Destroy(ledgerVisual);
        }
        void Beat(StoryBeatTriggeredEvent e) { if (e.Id == "A5-B05") available = true; }

        internal void RestoreBoarding() => available = !started;

        public void Interact()
        {
            if (!available || started || !boatman || !boatman.CanDepartInFinale || !reader) return;
            started = true;
            StartCoroutine(DepartureAndEpilogue());
        }

        IEnumerator DepartureAndEpilogue()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            hud = FindAnyObjectByType<HudRoot>();
            if (player) player.LockControls(this, lockLook: true);
            if (hud) hud.SetEpiloguePresentation(true);
            yield return boatman.DepartInFinale(new("Boatman", "Sit down. We leave Harrow Rock behind."));
            PresentLedger();
            reader.Show(ledgerTitle, $"Daniel Hale\n\nMarta's hand: Next keeper — {nextKeeperName}", strikeFirstLine: true);
            if (!reader.IsOpen)
            {
                if (ledgerVisual) Destroy(ledgerVisual);
                if (hud) hud.SetEpiloguePresentation(false);
                if (player) player.UnlockControls(this);
                yield break;
            }
            while (reader.IsOpen) yield return null;
            if (ledgerVisual) Destroy(ledgerVisual);
            GameEvents.RaiseLedgerEndingRead();
            GameEvents.RaiseStorySignal("next-keeper");
        }

        void PresentLedger()
        {
            var camera = player ? player.GetComponentInChildren<Camera>() : null;
            var prefab = Resources.Load<GameObject>("Interface/FinalLedgerVisual");
            if (!camera || !prefab) return;
            ledgerVisual = Instantiate(prefab, camera.transform);
            ledgerVisual.transform.SetLocalPositionAndRotation(ledgerInView,
                Quaternion.Euler(ledgerTilt) * Quaternion.Euler(0f, 180f, 0f));
            ledgerVisual.transform.localScale = Vector3.one * ledgerScale;
        }

        public void StopInteract() { }
    }
}
