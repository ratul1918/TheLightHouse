using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    // UnityWebRequest completion and all observers stay on Unity's main thread.
    internal sealed class CoastClient : MonoBehaviour
    {
        [Serializable] internal class Vitals
        {
            public int health, stamina, fuel, charge;
            public float noise;
            public string generator, mission, device, act, location;
            public int storm,progress,optional,evidence;
            public int floor,x,y,heading,danger,drowned;
        }
        [Serializable] internal class Operation
        {
            public string action, requestId, text, target, kind, game, beat;
            public int score, deaths, retries,mistakes,difficulty=1;
            public float amount;
            public string code;
            public bool assisted;
            public Vitals vitals;
        }
        [Serializable] internal class Entry
        {
            public string name, outcome;
            public long elapsed;
            public int score,progress,rank,previousRank,mistakes,place,difficulty;
            public string game;
            public long started,ended;
            public bool assisted,ready,online,personalBest;
        }
        [Serializable] internal class Radio
        {
            public int id;
            public string sender,text;
            public bool acknowledged;
        }
        [Serializable] internal class Room
        {
            public string code, owner, kind, phase, game, pending, @operator, distress,incident,response;
            public long now,start,deadline,end,resets;
            public int difficulty,target,seconds,capacity;
            public string rule,config,edition;
            internal bool Timed=>rule=="charge" || rule=="survival";
            public int revision,count,horns,maximum,seed;
            public Entry[] entries;
            public Radio[] messages;
        }
        [Serializable] internal class ListReply { public Room[] rooms; }
        [Serializable] internal class Row { public int place,score,deaths,retries,mistakes; public long elapsed; public string username; }
        [Serializable] internal class Ranking { public Row[] rows; public string me; }
        [Serializable] class ErrorReply { public string message; }

        internal static CoastClient Current { get; private set; }
        internal Room State { get; private set; }
        internal string Error { get; private set; }
        internal bool Signed => auth && auth.AccountVerified && !string.IsNullOrEmpty(auth.Token);
        internal string User => auth.Username;
        internal bool Assisted => State?.kind=="companion" && !string.IsNullOrEmpty(State.@operator);
        internal event Action Changed, BoardChanged;
        internal long ServerNow => clock + (long)((Time.realtimeSinceStartupAsDouble-sampled)*1000);
        long clock;
        double sampled;
        [SerializeField,Range(.25f,.5f)] float interval=.33f;
        NetworkClient socket;
        StormController storm;
        string location="";
        int deviceScore, mistakes;
        float lastSample;
        internal bool Live=>socket && socket.IsConnected;
        internal void Subscribe(string category,int difficulty)
        {
            if(Live)socket.Send("SUBSCRIBE_V2","{\"category\":\""+category+"\",\"difficulty\":"+difficulty+"}");
        }
        float poll, sendAt, noise, noiseAt;
        string objective="", attempt, device="";
        bool refreshing, playing, usedAssist;
        AuthClient auth;
        NetworkConfig config;
        FirstPersonController player;
        PlayerHealthState health;
        LampController lamp;
        Generator generator;
        readonly Queue<(string path,string body,Action<string> done)> queue=new();
        Coroutine worker;

        void Awake()
        {
            Current=this;socket=GetComponent<NetworkClient>();
            auth=GetComponent<AuthClient>();
            config=Resources.Load<NetworkConfig>("NetworkConfig");
            auth.TokenAccepted+=ResetSession;
            NetworkRuntimeState.DirectorMessage+=Signal;
            GameEvents.RoomEntered+=Enter;
            GameEvents.NoiseHeard+=Sound;
            GameEvents.ObjectiveChanged+=Mission;
            GameEvents.MiniGameLifecycle+=Game;
            SceneManager.sceneLoaded+=Loaded;
        }
        void OnDestroy()
        {
            if(health)health.HealthChanged-=VitalsChanged;
            if(Current==this) Current=null;
            auth.TokenAccepted-=ResetSession;
            NetworkRuntimeState.DirectorMessage-=Signal;
            GameEvents.RoomEntered-=Enter;
            GameEvents.NoiseHeard-=Sound;
            GameEvents.ObjectiveChanged-=Mission;
            GameEvents.MiniGameLifecycle-=Game;
            SceneManager.sceneLoaded-=Loaded;
        }
        void ResetSession(string token)
        {
            if(worker!=null)StopCoroutine(worker);
            joining=false;worker=null;queue.Clear();refreshing=false;
            State=null;attempt=null;playing=false;Error=null;
            Changed?.Invoke();
        }
        int connection;
        [SerializeField,Range(.25f,1f)] float raceInterval=.5f;
        internal void Competition(string type,Room room)
        {
            if(room==null||room.code!=State?.code||room.revision<State.revision)return;
            if(Application.isEditor && Environment.GetEnvironmentVariable("LIGHTHOUSE_NETWORK_TRACE")=="1")
                Debug.Log($"Competition {type} revision={room.revision} server={room.now}");
            State=room;
            Changed?.Invoke();
        }
        void Signal(string type,string payload,long sequence)
        {
            if(type=="ROOM_V2")poll=0;
            if(type=="BOARD_V2")BoardChanged?.Invoke();
        }
        void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(mode==LoadSceneMode.Additive)return;
            location=scene.name;storm=FindAnyObjectByType<StormController>();
            player=FindAnyObjectByType<FirstPersonController>();
            if(health)health.HealthChanged-=VitalsChanged;
            health=player?player.GetComponent<PlayerHealthState>():null;
            if(health)health.HealthChanged+=VitalsChanged;
            lamp=FindAnyObjectByType<LampController>();
            generator=FindAnyObjectByType<Generator>();
            device="";noise=0;
            objective="";
        }
        void VitalsChanged(float current,float maximum)=>sendAt=0;
        void Enter(RoomEnteredEvent room){location=room.DisplayName??room.RoomId;sendAt=0;}
        void Mission(string value){objective=value??"";sendAt=0;}
        internal void Monitor(int score,int errors)
        {
            if(!string.IsNullOrEmpty(device) && deviceScore!=score){deviceScore=score;sendAt=0;}
            if(Racing)mistakes=errors;
        }
        void Sound(NoiseEmittedEvent sound)
        {
            if(!sound.PlayerAction)return;
            if(sound.Loudness>noise || Time.time-noiseAt>.5f)sendAt=0;
            noise=sound.Loudness;noiseAt=Time.time;
        }
        internal void Request(string path,Operation op,Action<string> done=null)
        {
            if(!Signed||queue.Count>=48){Error=Signed?"Network queue full":"Sign in to connect";done?.Invoke(null);return;}
            if(op!=null)op.requestId=Guid.NewGuid().ToString();
            queue.Enqueue((path,op==null?null:JsonUtility.ToJson(op),done));
            worker??=StartCoroutine(Drain());
        }
        IEnumerator Drain()
        {
            yield return null;
            while(queue.Count>0)
            {
                var (path,body,done)=queue.Dequeue();
                string reply=null;
                for(int n=0;n<3;n++)
                {
                    using var req=new UnityWebRequest(config.BaseUrl+path,body==null?"GET":"POST");
                    req.downloadHandler=new DownloadHandlerBuffer();
                    req.timeout=5;
                    req.SetRequestHeader("Authorization","Bearer "+auth.Token);
                    if(body!=null)
                    {
                        req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                        req.SetRequestHeader("Content-Type","application/json");
                    }
                    double before=Time.realtimeSinceStartupAsDouble;
                    yield return req.SendWebRequest();
                    if(req.result==UnityWebRequest.Result.Success)
                    {
                        reply=req.downloadHandler.text;
                        Error=null;
                        if(path.StartsWith("/v2/rooms/") && path!="/v2/rooms/mine" || path=="/v2/rooms" && body!=null)
                        {
                            var room=JsonUtility.FromJson<Room>(reply);
                            if(room!=null && room.now>0)
                            {
                                sampled=(before+Time.realtimeSinceStartupAsDouble)*.5;
                                clock=room.now;
                            }
                        }
                        break;
                    }
                    Error=n==2||body==null?"Server unavailable · check connection":"Connection lost · retrying";
                    if(req.responseCode>=400 && req.responseCode<500)
                    {
                        Error=req.responseCode switch {401=>"Session expired · sign in",403=>"Room unavailable or action denied",429=>"Slow down and retry",_=>"Check the room and try again"};
                        try { var msg=JsonUtility.FromJson<ErrorReply>(req.downloadHandler.text)?.message;if(!string.IsNullOrWhiteSpace(msg))Error=msg; }
                        catch(ArgumentException){}
                        if(req.responseCode==403 && State!=null && path=="/v2/rooms/"+State.code && body==null)State=null;
                        break;
                    }
                    if(path=="/v2/rooms" || body==null)break;
                    yield return new WaitForSecondsRealtime(.5f*(n+1));
                }
                done?.Invoke(reply);
            }
            worker=null;
        }
        bool joining;
        internal void Create(string kind,string game=null,int difficulty=1)
        {
            if(joining || State!=null)return;
            joining=true;
            Request("/v2/rooms",new(){kind=kind,game=game,difficulty=difficulty},json=>{joining=false;Receive(json);});
        }
        internal void Join(string code,bool restore=false)
        {
            if(joining||State!=null)return;
            if(string.IsNullOrEmpty(code)||(code.Length!=10 && code.Length!=6)){Error="Check invitation code";return;}
            joining=true;
            Request("/v2/rooms/"+UnityWebRequest.EscapeURL(code.ToUpperInvariant()),restore?null:new(){action="join"},json=>{joining=false;Receive(json);});
        }
        internal void Command(string action,string text=null,string target=null,int score=0,bool assisted=false,float amount=0)
        {
            if(State==null)return;
            string code=State.code;
            Request("/v2/rooms/"+code,new(){action=action,text=text,target=target,score=score,assisted=assisted,mistakes=mistakes,amount=amount},
                json=>{if(State?.code==code)Receive(json);});
        }
        internal void Leave()
        {
            if(State?.kind=="companion")Command("close");
            else if(State!=null && State.phase is "lobby" or "ready" or "running" or "countdown")Command("leave");
            State=null;playing=false;Changed?.Invoke();
        }
        void Receive(string json)
        {
            if(json!=null)
            {
                var room=JsonUtility.FromJson<Room>(json);
                if(room.phase=="closed")State=null;
                else if(State==null || room.code!=State.code || room.revision>=State.revision)State=room;
            }
            Changed?.Invoke();
        }
        IslandChartData chart;
        DrownedManager shore;
        StalkerAI crane;
        int level=-1;
        /// <summary>Where the operator's map puts him, in thousandths of the sheet for that floor.</summary>
        void Place(Vitals data)
        {
            chart??=JsonUtility.FromJson<IslandChartData>(Resources.Load<TextAsset>("Charts/atlas").text);
            if(!shore)shore=FindAnyObjectByType<DrownedManager>();
            if(!crane)crane=FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            var at=player.transform.position;
            level=chart.Locate(at,level,out _);
            var sheet=chart.layers[level].Project(at);
            data.floor=level;
            data.x=Mathf.RoundToInt(Mathf.Clamp01(sheet.x)*1000);
            data.y=Mathf.RoundToInt(Mathf.Clamp01(sheet.y)*1000);
            data.heading=Mathf.RoundToInt(Mathf.Repeat(player.transform.eulerAngles.y,360));
            data.drowned=shore?shore.Ashore:0;
            var grasp=DrownedGrasp.Current;
            bool hunting=crane && crane.isActiveAndEnabled && !crane.PostRevealMode;
            data.danger=hunting && crane.CurrentState==StalkerAI.StalkerState.Hunt || grasp && (grasp.Reaching || grasp.Holding) ? 2 :
                hunting && crane.CurrentState is StalkerAI.StalkerState.Investigate or StalkerAI.StalkerState.Search or StalkerAI.StalkerState.CheckHidingSpot ||
                shore && shore.Advancing && data.drowned>0 ? 1 : 0;
        }
        void Update()
        {
            if(!Signed||State==null)return;
            var room=State;
            float now=Time.unscaledTime;
            if(Live && connection!=NetworkRuntimeState.ConnectionNumber){
                connection=NetworkRuntimeState.ConnectionNumber;poll=0;
                if(room.kind!="companion" && room.phase!="finished")Command("reconnect");
            }
            if(room.phase=="countdown" && ServerNow>=room.start && poll>now+.25f)poll=now;
            if(!refreshing && now>=poll && queue.Count<3)
            {
                refreshing=true;poll=now+2;
                Request("/v2/rooms/"+room.code,null,json=>{
                    refreshing=false;
                    if(State?.code==room.code)Receive(json);
                    else Changed?.Invoke();
                });
            }
            if(room.kind=="companion")
            {
                if(player && health && Assisted && room.owner==User && now>=sendAt && now-lastSample>=.16f && Time.timeScale>0)
                {
                    lastSample=now;sendAt=now+interval;
                    int Percent(float v)=>Mathf.RoundToInt(Mathf.Clamp01(v)*100);
                    WatchLog.Current?.Assisted();
                    string task = IslandChart.CurrentBrief ?? objective;
                    var data=new Vitals{
                        optional=WatchLog.Current?.Goals??0,evidence=WatchLog.Current?.Found??0,
                        health=Percent(health.NormalizedHealth),stamina=player.Stamina?Percent(player.Stamina.Normalized):0,
                        fuel=lamp?Percent(lamp.CurrentFuel/Mathf.Max(.001f,lamp.FuelCapacity)):0,charge=lamp?Percent(lamp.Charge):0,
                        location=location,storm=storm?Percent(storm.Intensity):0,progress=deviceScore,
                        noise=Time.time-noiseAt<1?noise:0,mission=task.Length>200?task.Substring(0,200):task,
                        device=device,act=SceneManager.GetActiveScene().name,
                        generator=generator?generator.IsDead?"Offline":"Running":"Unavailable"};
                    Place(data);
                    if(data.act.StartsWith("Act")){
                        var sample=new Operation{code=room.code,action="telemetry",vitals=data};
                        if(!socket.Send("WATCH_V2",JsonUtility.ToJson(sample)) && queue.Count==0)
                            Request("/v2/rooms/"+room.code,sample);
                    }
                }
                return;
            }
            if(room.phase=="running" && attempt!=room.code && room.entries!=null &&
                Array.Exists(room.entries,e=>e.name==User && e.outcome=="waiting") &&
                SceneManager.GetActiveScene().name=="MainMenu" && !DeviceShowcase.Active)
            {
                var menu=FindAnyObjectByType<MainMenu>();
                if(menu && menu.TryGetComponent<ConnectedMenu>(out var modes) && modes.ChallengeOpen && DeviceShowcase.Race(menu,room.game=="beacon-survival"?"power-rush":room.game))
                {
                    attempt=room.code;playing=true;fuelTransferred=0;usedAssist=false;mistakes=0;sendAt=0;Changed?.Invoke();
                }
            }
        }
        internal float fuelTransferred;
        internal bool Racing=>playing && State!=null && State.code==attempt;
        internal void Progress(int score,bool assist)
        {
            if(!Racing)return;
            usedAssist|=assist;
            if(Time.unscaledTime<sendAt || queue.Count>1)return;
            sendAt=Time.unscaledTime+raceInterval;
            if(!socket.Send("CHALLENGE_PROGRESS",JsonUtility.ToJson(new Operation{
                code=State.code,score=score,assisted=usedAssist,mistakes=mistakes})) && queue.Count==0)
                Command("progress",score:score,assisted:usedAssist);
        }
        void Game(MiniGameResult result)
        {
            if(result.mode=="campaign"){sendAt=0;deviceScore=0;device=result.outcome=="started"?result.gameId:"";return;}
            if(!Racing || result.gameId!=(State.game=="beacon-survival"?"power-rush":State.game) || result.outcome=="started")return;
            if(result.outcome is "completed" or "failed" or "cancelled" or "interrupted")
            {
                Command(result.outcome=="completed"?"finish":"fail",score:result.score,assisted:usedAssist,amount:fuelTransferred);
                playing=false;
                Changed?.Invoke();
            }
        }
    }
}
