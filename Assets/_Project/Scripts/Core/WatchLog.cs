using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    internal sealed class WatchLog : MonoBehaviour
    {
        internal static WatchLog Current { get; private set; }
        [SerializeField, Min(1)] int healthySeconds = 15;
        [SerializeField] int excellent = 5, good = 4, fair = 3;
        internal static readonly string[] Awards = {"First Light", "Silent Keeper", "Storm Survivor",
            "Master Mechanic", "The Truth", "Explorer", "Last Light", "Beacon Master"};
        internal static readonly string[] Evidence = {"A1-B05","A4-B01","A4-B02","A4-B03","A4-B04","A4-B05","A4-B06"};
        internal static readonly string[] Clues = {"Radio greeting","Marguerite page","Keeper’s warning",
            "Marta’s recording","Harbor ledger","Family photograph","Final diary"};
        static readonly (int a,int b,string lead)[] Links = {
            (1,2,"The light holds the Drowned back. Search the cellar for the source of the voice."),
            (0,3,"The greeting was rehearsed. Look beside the transmitter for records."),
            (3,4,"The voice and the ledger both anticipated my arrival. Search the keeper’s quarters."),
            (5,6,"My father stayed behind so I could leave.")};
        SaveSystem save;
        int act;
        double entered;
        int carried;
        float healthy;
        LampController lamp;
        FinaleDirector finale;
        bool dirty;
        string Prefix => "watch/"+act+"/";
        bool Active => act>0 && save.CommittedAct=="Act"+act && !Has(Prefix+"summary");
        internal bool Has(string key) => save.KnowsChartEntry(key);
        internal int Found => Evidence.Count(Has);
        internal int Goals => act==0 ? 0 : CountGoals(act);
        int CountGoals(int n) => (Has($"watch/{n}/first")?1:0)+(Has($"watch/{n}/second")?1:0);
        void Awake(){save=GetComponent<SaveSystem>();Current=this;}
        void OnEnable()
        {
            SceneManager.sceneLoaded+=Enter;
            GameEvents.MiniGameLifecycle+=Device;
            GameEvents.PlayerDeath+=Death;
            GameEvents.CheckpointRetry+=Retry;
            GameEvents.PlayerRespawned+=Retry;
            GameEvents.NoiseRegistered+=Heard;
            GameEvents.PlayerSpotted+=Seen;
            GameEvents.HidingEntered+=Cover;
        }
        void OnDisable()
        {
            SceneManager.sceneLoaded-=Enter;
            GameEvents.MiniGameLifecycle-=Device;
            GameEvents.PlayerDeath-=Death;
            GameEvents.CheckpointRetry-=Retry;
            GameEvents.PlayerRespawned-=Retry;
            GameEvents.NoiseRegistered-=Heard;
            GameEvents.PlayerSpotted-=Seen;
            GameEvents.HidingEntered-=Cover;
        }
        void OnDestroy(){if(Current==this)Current=null;}
        internal void Assisted()
        {
            if(Active && !Has("watch/assisted"))Mark("watch/assisted");
        }
        void Enter(Scene scene,LoadSceneMode mode)
        {
            if(mode==LoadSceneMode.Additive)return;
            act=SaveSystem.IsAct(scene.name)?scene.name[3]-'0':0;
            entered=Time.realtimeSinceStartupAsDouble;
            carried=act>0?Number("time"):0;
            dirty=false; healthy=0;
            finale=act==5 ? FindAnyObjectByType<FinaleDirector>() : null;
            lamp=act>0 ? FindAnyObjectByType<LampController>() : null;
        }
        internal void Snapshot()
        {
            if(Active)save.WatchValue(Prefix+"time=",Seconds.ToString());
        }
        int Seconds => carried+(int)(Time.realtimeSinceStartupAsDouble-entered);
        int Number(string key)=>int.TryParse(save.WatchRead(Prefix+key+"="),out int n)?n:0;
        void Mark(string key)
        {
            if(Has(key))return;
            save.DiscoverChartEntry(key);
            if(!dirty){dirty=true;Invoke(nameof(Flush),.4f);}
        }
        void Flush(){if(dirty && Active)save.Save();dirty=false;}
        void Award(int i)
        {
            if (Has("watch/award/"+i)) return;
            Mark("watch/award/"+i);
            WaxStamp.Press(Awards[i]);
        }
        internal void Keep(int i)
        {
            if (!Active) return;
            Mark(Keepsake.Key+i);
            if (Keepsake.Count == Keepsake.All.Length) WaxStamp.Press("All Hands Named");
        }
        /// <summary>Lines for the page Daniel writes when an act ends.</summary>
        internal string Page(int n)
        {
            if (!Has($"watch/{n}/summary")) return "";
            int Read(string key) => int.TryParse(save.WatchRead($"watch/{n}/{key}="), out int v) ? v : 0;
            int time = Read("time"), seen = Read("seen"), deaths = Read("deaths");
            int due = Keepsake.All.Count(k => k.Act <= n), left = due - Enumerable.Range(0, Keepsake.All.Length).Count(i => Keepsake.All[i].Act <= n && Has(Keepsake.Key+i));
            int open = 2 - CountGoals(n);
            string page = $"On watch {time/60}:{time%60:00}.   " + (seen == 0 ? "Nobody saw me." : seen == 1 ? "Seen once." : $"Seen {seen} times.") +
                (deaths == 0 ? "" : deaths == 1 ? "   Lost the light once." : $"   Lost the light {deaths} times.");
            page += "\n" + (left == 0 ? "Everything the sea returned is accounted for." : left == 1 ? "One keepsake is still out there." : $"{left} keepsakes are still out there.");
            if (open > 0) page += open == 1 ? "   One piece of fieldwork left undone." : "   Both pieces of fieldwork left undone.";
            return page;
        }
        void Increment(string key)
        {
            if(!Active)return;
            save.WatchValue(Prefix+key+"=",(Number(key)+1).ToString());
            save.Save();
        }
        void Death(){Alarm();Increment("deaths");}
        void Retry()=>Increment("retries");
        void Alarm(){if(Active && act==2 && Has("A2-B05"))Mark(Prefix+"alarm");}
        void Heard(NoiseEmittedEvent e){if(e.PlayerAction)Alarm();}
        float seenAt = float.NegativeInfinity;
        void Seen(PlayerSpottedEvent e)
        {
            Alarm();
            // One chase counts once. The next checkpoint stores it.
            if (Active && Time.unscaledTime - seenAt > 12) save.WatchValue(Prefix+"seen=",(Number("seen")+1).ToString());
            seenAt = Time.unscaledTime;
        }
        void Cover(HidingEnteredEvent e)
        {
            if(!Active)return;
            if(act is 1 or 3)Mark(Prefix+"first");
            if(act==2 && Has("A2-B05"))Mark(Prefix+"cover");
        }
        internal void Landmark(string id)
        {
            if(!Active || act!=1)return;
            if(id is "entry-hall" or "boat-shed" or "courtyard" or "vestibule")
                Mark("watch/site/"+id);
            if(Has("watch/site/boat-shed") && Has("watch/site/courtyard") && (Has("watch/site/vestibule") || Has("watch/site/entry-hall")))
            {Mark(Prefix+"second");Award(5);}
        }
        internal void Track(bool start)
        {
            if(!Active || act!=2)return;
            if(start)Mark(Prefix+"trail");
            else if(Has(Prefix+"trail"))Mark(Prefix+"first");
        }
        void Device(MiniGameResult e)
        {
            if(e.mode!="campaign" || !Active)return;
            // Power Rush is continuous and may deliver charge before the player leaves for cover.
            if(e.gameId=="power-rush" ? e.outcome!="reward_committed" : e.outcome!="completed")return;
            Mark(Prefix+"device/"+e.gameId);
            Mark("watch/tool/"+e.gameId);
            if(MiniGameDefinition.All.All(d=>Has("watch/tool/"+d.Id)))Award(3);
            if(act==3 && e.gameId=="gear-factory")Mark(Prefix+"second");
            if(act==5 && e.gameId=="power-rush")Mark(Prefix+"second");
        }
        void Update()
        {
            if(!lamp || !finale || !finale.ThreatActive || healthy>=healthySeconds || Time.deltaTime<=0)return;
            if(lamp.CurrentState!=LampState.CrankPowered){healthy=0;return;}
            healthy+=Time.deltaTime;
            if(healthy>=healthySeconds && Active)
            {Mark(Prefix+"first");Award(7);}

        }
        internal string Link(int a,int b)
        {
            if(!Active || !Has(Evidence[a]) || !Has(Evidence[b]))return "More evidence required.";
            for(int i=0;i<Links.Length;i++){
                var pair=Links[i];
                if(!(pair.a==a && pair.b==b || pair.b==a && pair.a==b))continue;
                string key="watch/link/"+i;
                bool known=Has(key);
                Mark(key);
                if(act==4)Mark(Prefix+(i==0?"first":"second"));
                return (known?"Connection established":"New lead discovered")+"\n\n"+pair.lead;
            }
            return "Incorrect association. Choose another pair.";
        }
        internal string Leads => string.Join("\n\n",Links.Where((p,i)=>Has("watch/link/"+i) &&
            Has(Evidence[p.a]) && Has(Evidence[p.b])).Select(p=>p.lead));
        internal string Condition(PlayerHealthState health,FirstPersonController player)
        {
            string note="";
            if(health){
                note+=$"Health   {health.CurrentHealth:0} / {health.MaxHealth:0}\n";
                if(health.NormalizedHealth<.25f)note+="Critical. Use medical supplies if available.\n";
                if(health.RecoveryUnsafe)note+="Recovery interrupted. Get clear of danger.\n";
                else if(health.Recovering)note+="Recovering health.\n";
            }
            if(player && player.Stamina){
                float reserve=player.Stamina.Normalized;
                note+=$"Stamina   {reserve:P0}\n";
                if(reserve<.2f)note+="Rest before sprinting or cranking.\n";
            }
            if(lamp){
                note+=lamp.ChargeMode?$"Beacon   {lamp.Charge:P0}":$"Fuel   {lamp.CurrentFuel:0.0} / {lamp.FuelCapacity:0.0} L";
                if(lamp.CurrentState is LampState.Failing or LampState.Extinguished)
                    note+=lamp.ChargeMode?"\nLow charge. Crank in short bursts.":"\nCheck the fuel reserve.";
            }
            return note;
        }
        internal string Tasks()
        {
            string[] notes=act switch {
                1=>new[]{"Try a hiding place before dark.","Chart the courtyard, tower entrance and boat shed."},
                2=>new[]{"Shine the torch on both ends of the wet trail.","Enter cover after watching the shallows. Stay unheard through the knocks."},
                3=>new[]{"Scout cover. The high cabinet saves a trip downstairs.","Inspect the flooded drive only if the stairs are clear. It cannot replace the crank."},
                4=>new[]{"Compare the two logbook pages.","Connect a second source on the evidence board."},
                5=>new[]{$"Hold healthy dynamo light for {healthySeconds}s without a break.","Deliver charge with the dynamo before taking cover."},
                _=>Array.Empty<string>()};
            return string.Join("\n\n",notes.Select((t,i)=>(Has(Prefix+(i==0?"first":"second"))?"Done   ":"Open   ")+t));
        }
        string PersonalBest(int seconds)
        {
            string account=KeeperProfile.Account??"offline";
            string bracket=Has("watch/assisted")?"assisted":"solo";
            string key=$"watch.2.2.{account}.{KeeperProfile.Current.difficulty}.{bracket}.{act}";
            int best=Math.Min(seconds,PlayerPrefs.GetInt(key,int.MaxValue));
            PlayerPrefs.SetInt(key,best);
            return $"Local PB {best/60}:{best%60:00}   ·   {bracket}";
        }
        internal string Summary(int n)
        {
            string report = save.WatchRead($"watch/{n}/report=");
            if (report.Length == 0) return report;
            var completed = MiniGameDefinition.All.Where(d => Has($"watch/{n}/device/{d.Id}")).Select(d => d.Title);
            string devices = string.Join("   ·   ", completed);
            return devices.Length == 0 ? report : report + "\nServiced   ·   " + devices;
        }
        internal string Honors()=>string.Join("\n",Awards.Select((name,i)=>(Has("watch/award/"+i)?"Earned   ":"—   ")+name));
        internal void Beat(string id)
        {
            if(!Active || string.IsNullOrEmpty(id) || id.Length!=6 || id[1]-'0'!=act)return;
            if(CoastClient.Current && CoastClient.Current.Assisted)Mark("watch/assisted");
            if(id=="A1-B06")Award(0);
            if(id=="A2-B07" && Has(Prefix+"cover") && !Has(Prefix+"alarm")){Award(1);Mark(Prefix+"second");}
            if(id=="A3-B09" && Number("deaths")==0 && Has(Prefix+"started"))Award(2);
            if(id=="A3-B01")Mark(Prefix+"started");
            if(id=="A4-B06" && Evidence.Skip(1).All(Has))Award(4);
            if(id=="A5-B06")Award(6);
            if(id is not ("A1-B06" or "A2-B07" or "A3-B09" or "A4-B06" or "A5-B06"))return;
            int deaths=Number("deaths"), retries=Number("retries"), elapsed=Seconds;
            int games=MiniGameDefinition.All.Count(d=>Has(Prefix+"device/"+d.Id));
            int clues=Evidence.Count(k=>k[1]-'0'==act && Has(k));
            int points=1+(deaths==0?1:0)+(games>0 || clues>0 || act==2 && Has(Prefix+"cover")?1:0)+Goals;
            string grade=points>=excellent?"S":points>=good?"A":points>=fair?"B":"C";
            string report=$"{WatchCourse.Mission(id[1])}   ·   {grade}   ·   {elapsed/60}:{elapsed%60:00}\nDeaths {deaths}   Retries {retries}\nDevices {games}   Evidence {clues}   Optional {Goals}/2\n{PersonalBest(elapsed)}";
            save.WatchValue(Prefix+"time=",elapsed.ToString());
            save.WatchValue(Prefix+"report=",report);
            Mark(Prefix+"summary");
            Debug.Log("WATCH REPORT "+report.Replace('\n',' '));
        }
    }
}
