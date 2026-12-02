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
        void Awake() { DontDestroyOnLoad(gameObject); if (!cloud) cloud = FindAnyObjectByType<CloudSaveClient>(); }
        void OnEnable() { GameEvents.CatchRequested += Death; GameEvents.GameStateChanged += State; Application.quitting += Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted += AccountChanged; }
        void OnDisable() { GameEvents.CatchRequested -= Death; GameEvents.GameStateChanged -= State; Application.quitting -= Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted -= AccountChanged; }
        public void StartRun()
        {
            AccountChanged(null);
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
        void AccountChanged(string _) { generation++; ActiveRunId = null; }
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
