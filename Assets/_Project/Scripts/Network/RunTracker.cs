using System;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class RunTracker : MonoBehaviour
    {
        [SerializeField] CloudSaveClient cloud;
        int deaths, retries;
        bool ranked;
        readonly System.Collections.Generic.List<string> pending=new();
        void Beat(StoryBeatTriggeredEvent value)=>Report(value.Id);
        void Retry(){if(ranked){retries++;Report("");}}
        void Report(string beat)
        {
            if(!ranked)return;
            if(string.IsNullOrEmpty(ActiveRunId))
            {
                if(pending.Count<40)pending.Add(beat);
                return;
            }
            var client=CoastClient.Current;
            if(client && client.Signed) client.Request("/v2/runs/"+ActiveRunId,
                new(){beat=beat,deaths=deaths,retries=retries,assisted=client.Assisted});
        }
        float startedAt;
        internal string ActiveRunId { get; private set; }
        int generation;
        string previousId, owner;
        int slot;
        float suspendedAt;
        void Awake() { DontDestroyOnLoad(gameObject); if (!cloud) cloud = FindAnyObjectByType<CloudSaveClient>(); }
        void OnEnable() { GameEvents.StoryBeatTriggered+=Beat; GameEvents.PlayerRespawned+=Retry; GameEvents.CatchRequested += Death; GameEvents.GameStateChanged += State; Application.quitting += Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted += AccountChanged; }
        void OnDisable() { GameEvents.StoryBeatTriggered-=Beat; GameEvents.PlayerRespawned-=Retry; GameEvents.CatchRequested -= Death; GameEvents.GameStateChanged -= State; Application.quitting -= Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted -= AccountChanged; }
        public void StartRun()=>Begin(true);
        void Begin(bool fresh)
        {
            ranked=fresh && CoastClient.Current && CoastClient.Current.Signed;
            pending.Clear();
            retries=0;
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
                if(!string.IsNullOrEmpty(value))
                {
                    foreach(var beat in pending)Report(beat);
                    pending.Clear();
                }
                GetComponent<ServerEventBridge>()?.PublishContext();
            }, ranked);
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
                Begin(false);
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
        void Death() { if (!string.IsNullOrEmpty(ActiveRunId)) {deaths++;Report("");} }
        void State(GameStateChangedEvent e) { if (e.Current == GameState.Ending) End("completed"); }
        void Quit() { if (!string.IsNullOrEmpty(ActiveRunId)) End("quit"); }
        void End(string outcome)
        {
            int duration = Mathf.Max(0, Mathf.RoundToInt(Time.realtimeSinceStartup - startedAt));
            string id=ActiveRunId;
            int losses=deaths;
            if(ranked && !string.IsNullOrEmpty(id) && outcome=="completed" && CoastClient.Current)
            {
                // The ending can fire inside the final beat callback before our own listener.
                int request=generation;
                CoastClient.Current.Request("/v2/runs/"+id,new(){beat="A5-B06",deaths=losses,retries=retries,assisted=CoastClient.Current.Assisted},
                    _=>{if(request==generation)cloud?.EndRun(id,outcome,losses,duration);});
            }
            else cloud?.EndRun(id,outcome,losses,duration);
            ranked=false;
            ActiveRunId=null;
        }
    }
}
