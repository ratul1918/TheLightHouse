using System;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class RunTracker : MonoBehaviour
    {
        [SerializeField] CloudSaveClient cloud;
        int deaths;
        float startedAt;
        internal string ActiveRunId { get; private set; }
        int generation;
        string previousId, owner;
        int slot;
        float suspendedAt;
        void Awake() { DontDestroyOnLoad(gameObject); if (!cloud) cloud = FindAnyObjectByType<CloudSaveClient>(); }
        void OnEnable() { GameEvents.CatchRequested += Death; GameEvents.GameStateChanged += State; Application.quitting += Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted += AccountChanged; }
        void OnDisable() { GameEvents.CatchRequested -= Death; GameEvents.GameStateChanged -= State; Application.quitting -= Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted -= AccountChanged; }
        public void StartRun()
        {
            generation++;
            previousId = ActiveRunId = null;
            owner = cloud ? cloud.Username : null;
            slot = FindAnyObjectByType<SaveSystem>()?.CurrentSlot ?? 1;
            deaths = 0;
            startedAt = Time.realtimeSinceStartup;
            int request = generation;
            cloud?.StartRun(value =>
            {
                if (request != generation) return;
                ActiveRunId = value;
                GetComponent<ServerEventBridge>()?.PublishContext();
            });
        }
        void AccountChanged(string token)
        {
            generation++;
            if (!string.IsNullOrEmpty(ActiveRunId))
            {
                previousId = ActiveRunId;
                suspendedAt = Time.realtimeSinceStartup;
                ActiveRunId = null;
            }
        }

        internal void ContinueRun(int requestedSlot)
        {
            if (!cloud || string.IsNullOrEmpty(cloud.SessionToken)) return;
            if (slot != requestedSlot || owner != cloud.Username ||
                string.IsNullOrEmpty(ActiveRunId) && string.IsNullOrEmpty(previousId))
            {
                StartRun();
                return;
            }
            if (string.IsNullOrEmpty(ActiveRunId))
            {
                startedAt += Time.realtimeSinceStartup - suspendedAt;
                ActiveRunId = previousId;
                previousId = null;
            }
            GetComponent<ServerEventBridge>()?.PublishContext();
        }
        void Death() { if (!string.IsNullOrEmpty(ActiveRunId)) deaths++; }
        void State(GameStateChangedEvent e) { if (e.Current == GameState.Ending) End("completed"); }
        void Quit() { if (!string.IsNullOrEmpty(ActiveRunId)) End("quit"); }
        void End(string outcome)
        {
            int duration = Mathf.Max(0, Mathf.RoundToInt(Time.realtimeSinceStartup - startedAt));
            cloud?.EndRun(ActiveRunId, outcome, deaths, duration); ActiveRunId = null;
        }
    }
}
