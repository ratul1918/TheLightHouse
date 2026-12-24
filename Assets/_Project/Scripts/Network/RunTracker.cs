using System;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class RunTracker : MonoBehaviour
    {
        [SerializeField] CloudSaveClient cloud;
        [Serializable] class Recovery { public int deaths,retries,difficulty; }
        int deaths, retries;
        bool ranked,usedAssist;
        internal void RecordAssist()
        {
            if(!ranked || usedAssist)return;
            usedAssist=true;
            Report("");
        }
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
                new(){beat=beat,deaths=deaths,retries=retries,assisted=usedAssist || client.Assisted});
        }
        float startedAt;
        internal string ActiveRunId { get; private set; }
        int generation;
        string owner;
        int slot;
        void Awake() { DontDestroyOnLoad(gameObject); if (!cloud) cloud = FindAnyObjectByType<CloudSaveClient>(); }
        void OnEnable() { GameEvents.StoryBeatTriggered+=Beat; GameEvents.PlayerRespawned+=Retry; GameEvents.CheckpointRetry+=Retry; GameEvents.PlayerDeath += Death; GameEvents.GameStateChanged += State; Application.quitting += Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted += AccountChanged; }
        void OnDisable() { GameEvents.StoryBeatTriggered-=Beat; GameEvents.PlayerRespawned-=Retry; GameEvents.CheckpointRetry-=Retry; GameEvents.PlayerDeath -= Death; GameEvents.GameStateChanged -= State; Application.quitting -= Quit; if (TryGetComponent<AuthClient>(out var auth)) auth.TokenAccepted -= AccountChanged; }
        public void StartRun()=>Begin(true);
        void Begin(bool fresh)
        {
            usedAssist=false;
            ranked=fresh && CoastClient.Current && CoastClient.Current.Signed;
            pending.Clear();
            retries=0;
            generation++;
            ActiveRunId = null;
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
                    var save=FindAnyObjectByType<SaveSystem>();
                    if(ranked && save && save.CurrentSlot==slot)save.Data.rankedRunId=value;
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
                ActiveRunId = null;
            }
        }

        internal void ContinueRun(int requestedSlot)
        {
            if (!cloud || string.IsNullOrEmpty(cloud.SessionToken)) return;
            var save=FindAnyObjectByType<SaveSystem>();
            string stored=save?save.Data.rankedRunId:null;
            if(owner==cloud.Username && slot==requestedSlot && ActiveRunId!=null && (!ranked||stored==ActiveRunId))return;
            var client=CoastClient.Current;
            if(!client || !client.Signed || !Guid.TryParse(stored,out _)){Begin(false);return;}
            int request=++generation;
            owner=cloud.Username;slot=requestedSlot;
            ActiveRunId=null;
            usedAssist=false;
            ranked=true;pending.Clear();deaths=retries=0;
            client.Request("/v2/runs/"+stored,null,json=>{
                if(request!=generation)return;
                if(json==null){Begin(false);return;}
                var state=JsonUtility.FromJson<Recovery>(json);
                if(state.difficulty!=KeeperProfile.Current.difficulty){Begin(false);return;}
                ActiveRunId=stored;
                deaths+=state.deaths;retries+=state.retries;
                foreach(var beat in pending)Report(beat);
                pending.Clear();
                GetComponent<ServerEventBridge>()?.PublishContext();
            });

        }
        void Death() { if (ranked || !string.IsNullOrEmpty(ActiveRunId)) {deaths++;Report("");} }
        void State(GameStateChangedEvent e) { if (e.Current == GameState.Ending) End("completed"); }
        void Quit() { if (!ranked && !string.IsNullOrEmpty(ActiveRunId)) End("quit"); }
        void End(string outcome)
        {
            int duration = Mathf.Max(0, Mathf.RoundToInt(Time.realtimeSinceStartup - startedAt));
            string id=ActiveRunId;
            int losses=deaths;
            if(ranked && !string.IsNullOrEmpty(id) && outcome=="completed" && CoastClient.Current)
            {
                // The ending can fire inside the final beat callback before our own listener.
                int request=generation;
                CoastClient.Current.Request("/v2/runs/"+id,new(){beat="A5-B06",deaths=losses,retries=retries,assisted=usedAssist || CoastClient.Current.Assisted},
                    _=>{if(request==generation)cloud?.EndRun(id,outcome,losses,duration);});
            }
            else cloud?.EndRun(id,outcome,losses,duration);
            ranked=false;
            ActiveRunId=null;
        }
    }
}
