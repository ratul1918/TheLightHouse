using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    internal sealed class ConnectedMenu : MonoBehaviour
    {
        MainMenu menu;
        CoastClient client;
        RectTransform panel,body;
        Button launcher;
        Text heading,connection,detail,countdown;
        InputField input;
        string tab="Story Mode";
        int game,category,difficulty=1;
        bool assisted,weekly;
        // 0 is the current edition, 1 the one before it, 2 the legacy boards.
        int era;
        string Edition(bool device)=>era switch{0=>device?"4.0":"2.3",1=>device?"3.0":"2.2",_=>"legacy"};
        int connectionNumber=-1,fetchId;
        [Serializable] class Record { public string category;public int total;public long best; }
        [Serializable] class Profile { public int wins,deaths,retries; public bool crew; public int[] badges; public Record[] records; }
        [Serializable] class History { public CoastClient.Entry[] entries; }
        Text[] podium;
        static readonly string[] BoardTabs={"Full Story","Chapters","Mini-games","Survival"};
        static readonly string[] Difficulty={"Easy","Standard","Hard"};
        int lastRevision=-1;
        string lastCode,lastPhase;
        long second;
        int listRequest;
        bool dirty;
        string[] categories;
        static readonly string[] tabs={"Story Mode","Coastguard","Online Challenge","Leaderboards","Profile","Settings","Exit"};

        void Start()
        {
            menu=GetComponent<MainMenu>();client=CoastClient.Current;
            categories=new string[9+MiniGameDefinition.All.Length];
            categories[^2]="beacon-survival";categories[0]="story";categories[6]="daily";categories[^1]="survival";
            for(int i=1;i<=5;i++)categories[i]="act"+i;
            for(int i=7;i<categories.Length-2;i++)categories[i]=MiniGameDefinition.All[i-7].Id;
            launcher=DeviceSkin.Action(Rect(transform,"Connected Survival",new(1,.5f),new(1,.5f),new(-326,-150),new(-48,-96)),
                "Modes  /  Leaderboards",()=>Open("Story Mode"),19);
            if(client){client.Changed+=Changed;client.BoardChanged+=Board;}
        }
        void OnDestroy()
        {
            if(client){client.Changed-=Changed;client.BoardChanged-=Board;}
        }
        void Changed()=>dirty=true;
        void Board(){if(panel && tab=="Leaderboards")Fetch();}
        void Update()
        {
            if(!launcher)return;
            var column=transform.Find("Left Horizontal Gradient Panel");
            bool show=KeeperProfile.Ready && column && column.gameObject.activeInHierarchy && !panel;
            if(launcher.gameObject.activeSelf!=show)launcher.gameObject.SetActive(show);
            if(!panel)return;
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true && !DeviceShowcase.Active){Close();return;}
            var r=client?.State;
            long tick=client?client.ServerNow/(r?.phase=="countdown"?100:1000):0;
            if(!dirty && second==tick)return;
            second=tick;dirty=false;
            connection.text=!client||!client.Signed?"OFFLINE  /  Sign in for connected modes":
                client.Error??(client.GetComponent<NetworkClient>().IsConnected?"LIVE  /  "+client.User:"Reconnecting  /  "+client.User);
            if(tab=="Leaderboards" && client && client.Live && connectionNumber!=NetworkRuntimeState.ConnectionNumber)Fetch();
            if(tab is "Coastguard" or "Online Challenge")
            {
                if(lastCode!=r?.code||lastPhase!=r?.phase||r?.kind=="companion" && lastRevision!=r.revision)Draw();
                else if(r!=null)Status(r);
            }
        }
        internal void Open(string page)
        {
            tab=page;
            if(!panel)
            {
                panel=Rect(transform,"Connected dispatch",Vector2.zero,Vector2.one);
                Plate(panel,new Color(.01f,.035f,.052f,.94f),true);
                var main=Panel(Rect(panel,"Keeper station",new(.08f,.10f),new(.92f,.9f)));
                heading=Label(Rect(main,"Modes",new(.04f,.83f),new(.55f,.98f)),"",35,Bone,title:true);
                connection=Label(Rect(main,"Link",new(.48f,.83f),new(.95f,.98f)),"",17,Brass,TextAnchor.MiddleRight);
                connection.supportRichText=false;
                for(int i=0;i<tabs.Length;i++){
                    string label=tabs[i];
                    DeviceSkin.Action(Rect(main,label,new(.04f,.726f-i*.093f),new(.30f,.807f-i*.093f)),label,()=>{if(label=="Exit")menu.Quit();else Open(label);},18);
                }
                DeviceSkin.Action(Rect(main,"Return",new(.04f,.055f),new(.30f,.145f)),"Back",Close);
            }
            Draw();dirty=true;
        }
        internal bool ChallengeOpen => panel && tab=="Online Challenge";
        void Close(){if(panel)Destroy(panel.gameObject);panel=null;}
        void ButtonAt(string title,int col,int row,UnityEngine.Events.UnityAction action)
        {
            float x=col*.502f,y=.31f-row*.15f;
            DeviceSkin.Action(Rect(body,title,new(x,y),new(x+.488f,y+.128f)),title,action,17);
        }
        static string RecordTime(long milliseconds)
        {
            var duration=TimeSpan.FromMilliseconds(milliseconds);
            return $"{(int)duration.TotalMinutes}:{duration.Seconds:00}.{duration.Milliseconds:000}";
        }

        void WatchRecords()
        {
            var log=WatchLog.Current;
            for(int i=1;i<=5;i++){
                int n=i;
                ButtonAt("Act "+i,(i-1)%2,(i-1)/2,()=>{
                    string report=log.Summary(n);
                    detail.text=report.Length>0?report:"No report in this checkpoint.";
                    if(!client || !client.Signed)return;
                    var target=detail;
                    int request=++fetchId;
                    int level=KeeperProfile.Current.difficulty;
                    foreach(bool guided in new[]{false,true})
                        client.Request($"/v2/boards?category=act{n}&difficulty={level}&assisted={guided}&edition=2.3",null,json=>{
                            if(!target || json==null || request!=fetchId)return;
                            var board=JsonUtility.FromJson<CoastClient.Ranking>(json);
                            foreach(var row in board.rows)
                                if(row.username==board.me)target.text+="\n"+Difficulty[level]+(guided?" assisted":" solo")+$"   #{row.place}   PB {RecordTime(row.elapsed)}";
                        });
                });
            }
            ButtonAt("Distinctions",1,2,WatchRecordsPage);
            WatchRecordsPage();
        }
        void WatchRecordsPage()
        {
            var target=detail;
            int request=++fetchId;
            target.text=WatchLog.Current.Honors()+"\nOnline records require sign-in";
            if(!client || !client.Signed)return;
            client.Request("/v2/profile",null,json=>{
                if(!target || json==null || request!=fetchId)return;
                var stats=JsonUtility.FromJson<Profile>(json);
                var list=new StringBuilder();
                for(int i=0;i<WatchLog.Awards.Length;i++){
                    bool earned=Array.IndexOf(stats.badges??Array.Empty<int>(),i)>=0 || WatchLog.Current.Has("watch/award/"+i);
                    list.AppendLine((earned?"Earned   ":"—   ")+WatchLog.Awards[i]);
                }
                bool ranked=Array.Exists(stats.records,r=>r.category=="story");
                target.text=list.AppendLine((ranked?"Earned   ":"—   ")+"Harrow Rock Record")
                    .Append((stats.crew?"Earned   ":"—   ")+"Coastguard Crew").ToString();
            });
        }
        [Serializable] class NightGame { public string game; public bool solved; public int failed; }
        [Serializable] class Night
        {
            public string act;
            public int seconds,deaths,noises,hides,hidden,longestHide,dark,horns,pressure;
            public float loudest;
            public NightGame[] games;
        }
        static string Clock(int seconds)=>seconds>=3600?$"{seconds/3600}h {seconds/60%60}m":$"{seconds/60}m {seconds%60:00}s";
        void NightReport()
        {
            ButtonAt("Refresh",0,2,Draw);
            ButtonAt("Back to profile",1,2,()=>Open("Profile"));
            detail.rectTransform.anchorMin=new(0,.16f);
            detail.resizeTextMaxSize=25;detail.lineSpacing=1.3f;
            if(!client || !client.Signed){detail.text="The coast station keeps a report for keepers who are signed in.";return;}
            var target=detail;
            target.text="Asking the coast station…";
            client.Request("/v2/night",null,json=>{
                if(!target)return;
                if(json==null){target.text="No night on record yet. Start a watch while signed in.";return;}
                var n=JsonUtility.FromJson<Night>(json);
                var s=new StringBuilder("LAST NIGHT   /   "+n.act.Replace("Act","Act ")+"\n\n");
                s.AppendLine($"On watch   {Clock(n.seconds)}      Times lost   {n.deaths}");
                s.AppendLine($"Sounds you made   {n.noises}      Loudest carried   {n.loudest:0} m");
                s.AppendLine($"Hid {n.hides} times for {Clock(n.hidden)}      Longest   {Clock(n.longestHide)}");
                s.AppendLine($"Lamp failing or dark   {Clock(n.dark)}      Foghorn calls   {n.horns}");
                s.AppendLine();
                if(n.games!=null)foreach(var g in n.games)
                    s.AppendLine((Array.Find(MiniGameDefinition.All,d=>d.Id==g.game)?.Title??g.game)+"   "+(g.solved?"Repaired":"Unfinished")+(g.failed>0?$"   {g.failed} failed":""));
                target.text=s.ToString();
            });
        }
        void Draw()
        {
            heading.text=tab;
            if(body){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Rect(panel.GetChild(0),"Dispatch content",new(.345f,.055f),new(.95f,.805f));
            detail=Label(Rect(body,"Details",new(0,.46f),new(1,1)),"",19,Bone,TextAnchor.UpperLeft);
            detail.supportRichText=false;
            detail.resizeTextForBestFit=true;detail.resizeTextMinSize=12;detail.resizeTextMaxSize=19;
            if(tab=="Story Mode" && client && client.State!=null && client.State.kind!="companion"){
                detail.text="Leave your challenge before starting a campaign.";
                ButtonAt("Return to room",0,0,()=>Open("Online Challenge"));
                ButtonAt("Leave challenge",1,0,()=>{client.Leave();Draw();});return;
            }
            if(tab=="Story Mode"){
                detail.text="HARROW ROCK   /   Five acts\n\nStart a new story or continue your keeper’s watch from the main menu. Local campaigns remain available offline.";
                ButtonAt("New game",0,0,()=>{Close();menu.StartGame();});
                ButtonAt("Back to title",1,0,Close);return;
            }
            if(tab=="Settings"){Close();menu.ShowSettings();return;}
            if(tab=="Watch records"){WatchRecords();return;}
            if(tab=="Night report"){NightReport();return;}
            if(tab=="Profile"){
                if(WatchLog.Current)ButtonAt("Watch records",0,1,()=>Open("Watch records"));
                var p=KeeperProfile.Current;
                detail.text=(client && client.Signed?client.User:"Local keeper")+"\n\nJacket · "+KeeperProfile.Colors[p.jacket]+"     Boots · "+KeeperProfile.Colors[p.boots]+"\nDifficulty · "+p.difficulty+"\nCloud · "+NetworkRuntimeState.CloudStatus;
                var save=FindAnyObjectByType<SaveSystem>();
                if(save && save.TryPreviewSlot(save.CurrentSlot,out var data))detail.text+="\nCheckpoint · "+data.act;
                ButtonAt("Night report",1,1,()=>Open("Night report"));
                ButtonAt("Personal rankings",1,0,()=>Open("Leaderboards"));
                if(client && client.Signed){
                    var profile=detail;
                    client.Request("/v2/profile",null,json=>{
                        if(!profile||json==null)return;
                        var stats=JsonUtility.FromJson<Profile>(json);
                        profile.text+=$"\nWins {stats.wins}   Deaths {stats.deaths}   Retries {stats.retries}";
                        var records=stats.records;
                        int chapters=0,games=0;
                        var times=new StringBuilder();
                        foreach(var r in records){
                            if(r.category.StartsWith("act")){chapters+=r.total;times.Append($" A{r.category[3]} {r.best/1000f:F1}s");}
                            else if(r.category is "story" or "survival")profile.text+=$"\n{r.category} × {r.total}   PB {r.best/1000f:F2}s";
                            else games+=r.total;
                        }
                        profile.resizeTextForBestFit=true;profile.resizeTextMinSize=13;profile.resizeTextMaxSize=18;
                        profile.text+=$"\nChapters × {chapters}   Devices × {games}\n{times}";
                    });
                }
                ButtonAt("Account",0,0,()=>{Close();menu.ShowLogin();});return;
            }
            if(!client||!client.Signed){
                detail.text="Sign in to share a watch or set a time. Your local campaign is available in Story Mode.";
                ButtonAt("Sign in",0,0,()=>{Close();menu.ShowLogin();});return;
            }
            if(tab=="Leaderboards"){
                for(int i=0;i<4;i++){
                    int chosen=i;
                    DeviceSkin.Action(Rect(body,BoardTabs[i],new(i*.25f,.89f),new(i*.25f+.24f,1)),BoardTabs[i],()=>{
                        category=chosen switch{0=>0,1=>1,2=>7,_=>categories.Length-1};Draw();
                    },15);
                }
                podium=new Text[3];
                for(int i=0;i<3;i++){
                    var cell=Rect(body,"Place "+(i+1),new(i*.334f,.67f),new(i*.334f+.32f,.86f));
                    Plate(cell,Slate);
                    podium[i]=Label(Rect(cell,"Record",Vector2.zero,Vector2.one),$"#{i+1}   —",16,i==0?Brass:Bone,TextAnchor.MiddleCenter);
                    podium[i].supportRichText=false;
                }
                detail.rectTransform.anchorMax=new(1,.655f);
                detail.fontSize=15;
                bool device=category>=6 && category<categories.Length-1;
                ButtonAt(categories[category]+(device||category is >=1 and <=5?"   ›":""),0,0,()=>{
                    if(device)category=category==categories.Length-2?6:category+1;
                    else if(category is >=1 and <=5)category=category%5+1;
                    Draw();
                });
                ButtonAt(assisted?"Assisted":"Unassisted",1,0,()=>{assisted=!assisted;Draw();});
                ButtonAt(Difficulty[difficulty],0,1,()=>{difficulty=(difficulty+1)%3;Draw();});

                ButtonAt(weekly?"UTC week":"All time",1,1,()=>{weekly=!weekly;Draw();});
                ButtonAt(era==2?"Legacy":"Version "+Edition(device),0,2,()=>{era=(era+1)%3;Draw();});
                ButtonAt("Refresh",1,2,Fetch);Fetch();return;
            }
            var r=client.State;
            lastCode=r?.code;lastPhase=r?.phase;lastRevision=r?.revision??-1;
            if(r!=null)
            {
                if(r.phase=="countdown"){
                    countdown=Label(Rect(body,"Start signal",new(0,.16f),new(1,.74f)),"",104,Brass,TextAnchor.MiddleCenter,title:true);
                }
                Status(r);
                if(r.kind=="companion"){
                    if(!string.IsNullOrEmpty(r.pending)){
                        ButtonAt("Approve",0,0,()=>client.Command("approve",target:r.pending));
                        ButtonAt("Deny",1,0,()=>client.Command("deny",target:r.pending));
                    }
                    if(client.Assisted)ButtonAt("Disconnect operator",0,0,()=>client.Command("disconnect"));
                    ButtonAt("Return to story",0,1,Close);
                    ButtonAt("Operator page",1,1,Dashboard);
                }
                else if(tab!="Online Challenge") ButtonAt("View challenge",0,0,()=>Open("Online Challenge"));
                else if(r.phase is "lobby" or "ready"){
                    var me=Array.Find(r.entries,e=>e.name==client.User);
                    if(me!=null)ButtonAt(me.ready?"Unready":"Ready",0,0,()=>client.Command(me.ready?"unready":"ready"));
                    if(r.phase=="ready" && r.owner==client.User)ButtonAt("Start countdown",1,0,()=>client.Command("start"));
                    ButtonAt("Copy invite code",0,1,()=>GUIUtility.systemCopyBuffer=r.code);
                    if(r.owner==client.User)ButtonAt("Cancel room",1,1,()=>client.Command("close"));
                }
                else if(r.phase is "finished" or "cancelled"){
                    ButtonAt("Play again",0,0,()=>{client.Leave();client.Create(r.kind,r.game,r.difficulty);});
                    ButtonAt("View leaderboard",1,0,()=>{
                        difficulty=r.difficulty;category=r.kind=="daily"?6:Math.Max(0,Array.IndexOf(categories,r.game));
                        assisted=Array.Exists(r.entries,e=>e.name==client.User && e.assisted);
                        era=0;weekly=false;Open("Leaderboards");
                    });
                    ButtonAt("Return to room list",0,1,client.Leave);
                    ButtonAt("Main menu",1,1,()=>{client.Leave();Close();});return;
                }
                ButtonAt("Leave room",1,2,client.Leave);return;
            }
            if(tab=="Coastguard"){
                detail.text="COASTGUARD COMPANION MODE\n\nShare the code with a second signed-in operator. Approving marks ranked story play as assisted. Operators can advise and acknowledge distress calls.";
                ButtonAt("Create watch",0,0,()=>client.Create("companion"));
                ButtonAt("Open operator page",1,0,Dashboard);
                ButtonAt("Recover last room",0,1,Recover);return;
            }
            var id=categories[game+7];
            string title=game==7?"Beacon Survival":MiniGameDefinition.All[game].Title;
            detail.rectTransform.anchorMin=new(0,.76f);
            detail.text="Same equipment for everyone. Pauses count toward your time.";
            var current=detail;
            int request=++listRequest;
            client.Request("/v2/rooms/daily",null,json=>{
                if(!current||json==null||request!=listRequest)return;
                var d=JsonUtility.FromJson<CoastClient.Room>(json);
                var left=TimeSpan.FromMilliseconds(Math.Max(0,d.resets-client.ServerNow));
                current.text+=$"\nDaily · {d.game} · {Difficulty[d.difficulty]} · {left.Hours}h {left.Minutes}m left · 00:00 UTC";
            });
            void Choice(string label,int col,int row,UnityEngine.Events.UnityAction click){
                float x=col*.502f,y=.61f-row*.15f;
                DeviceSkin.Action(Rect(body,label,new(x,y),new(x+.488f,y+.128f)),label,click,17);
            }
            Choice(title+"   ›",0,0,()=>{game=(game+1)%8;Draw();});
            Choice(Difficulty[difficulty]+"   ›",1,0,()=>{difficulty=(difficulty+1)%3;Draw();});
            Choice("Quick challenge",0,1,()=>client.Create("public",id,difficulty));
            Choice("Create private room",1,1,()=>client.Create("private",id,difficulty));
            Choice("Daily challenge",0,2,()=>client.Create("daily"));
            Choice("Active competitions",1,2,()=>ListRooms(false));
            Choice("Challenge history",0,3,()=>ListRooms(true));
            Choice("Leaderboards",1,3,()=>{category=game+7;era=0;Open("Leaderboards");});
            var field=Rect(body,"Access code",new(0,.012f),new(.315f,.137f));
            Plate(field,Slate,true);
            input=field.gameObject.AddComponent<InputField>();
            input.textComponent=Label(Rect(field,"Code",new(.06f,0),new(.96f,1)),"",17,Bone);
            input.placeholder=Label(Rect(field,"Placeholder",new(.06f,0),new(.96f,1)),"Room code",17,Brass);
            input.characterLimit=10;
            DeviceSkin.Action(Rect(body,"Join",new(.32f,.012f),new(.49f,.137f)),"Join",()=>client.Join(input.text.Trim()),17);
            ButtonAt("Recover last room",1,2,Recover);
        }
        void ListRooms(bool history)
        {
            listRequest++;
            foreach(Transform child in body)if(child!=detail.transform)child.gameObject.SetActive(false);
            var current=detail;
            current.rectTransform.anchorMin=new(0,.16f);
            current.text=history?"RECENT RESULTS":"PUBLIC ROOMS   /   Enter a code on the previous screen";
            ButtonAt("Back",0,2,Draw);
            ButtonAt("Refresh",1,2,()=>{Draw();ListRooms(history);});
            client.Request(history?"/v2/rooms/history":"/v2/rooms",null,json=>{
                if(!current||json==null)return;
                int n=0;
                if(history){
                    foreach(var e in JsonUtility.FromJson<History>(json).entries)
                        if(n++<12)current.text+=$"\n{e.game}   {Difficulty[e.difficulty]}   {e.outcome}   #{e.place}   {e.score} pts";
                }else foreach(var room in JsonUtility.FromJson<CoastClient.ListReply>(json).rooms)
                    if(n++<12)current.text+=$"\n{room.code}   {room.game}   {Difficulty[room.difficulty]}   {room.count} joined";
                if(n==0)current.text+="\nNo entries yet.";
            });
        }
        void Dashboard()=>Application.OpenURL(Resources.Load<NetworkConfig>("NetworkConfig").BaseUrl+"/coastguard.html");
        void Recover()=>client.Request("/v2/rooms/mine",null,json=>{
            if(!this||!detail||json==null)return;
            var rooms=JsonUtility.FromJson<CoastClient.ListReply>(json).rooms;
            var recent=Array.Find(rooms,r=>tab=="Coastguard"?r.kind=="companion"&&r.owner==client.User:r.kind!="companion");
            if(recent!=null)client.Join(recent.code,true);else detail.text="No recent room available.";
        });
        void Status(CoastClient.Room r)
        {
            if(!detail)return;
            if(r.kind=="companion"){
                detail.text="CHANNEL   "+r.code+"   /   "+(r.@operator??r.pending??"Awaiting operator")+
                    "\n\nOpen the operator page using a second account.\nF6 Approve   F7 Acknowledge / deny   F8 Distress\nF9 Choose radio call   F3 Transmit";
                return;
            }
            string title=r.game=="beacon-survival"?"Beacon Survival":
                Array.Find(MiniGameDefinition.All,g=>g.Id==r.game)?.Title??r.game;
            var s=new StringBuilder(title).Append("   /   ").Append(Difficulty[r.difficulty]).Append("   ·   ").Append(r.seconds).Append("s");
            detail.resizeTextMaxSize=23;
            detail.lineSpacing=1.17f;
            if(r.phase=="countdown"){
                long left=(r.start-client.ServerNow+999)/1000;
                if(countdown)countdown.text=left>0?Math.Min(3,left).ToString():"GO";
                detail.alignment=TextAnchor.UpperCenter;
                detail.text=s.Append("\nStand by for the starting signal").ToString();
                return;
            }
            bool lobby=r.phase is "lobby" or "ready";
            if(lobby){
                s.Append("   /   ").Append(r.code);
                s.Append(r.kind=="private"?"\nAt least two keepers must join. Everyone must be ready.":"\nWait for rivals or ready up to start solo.");
            }else s.Append(r.phase=="finished"?"   /   Final standings":r.phase=="cancelled"?"   /   Room cancelled":"   /   In progress");
            int pos=0;
            if(r.entries!=null)foreach(var e in r.entries){
                pos++;
                s.Append("\n").Append(e.outcome=="completed"?"#"+pos+"   ":"").Append(e.name);
                if(lobby)s.Append(e.name==r.owner?"   Host":"").Append(e.online?"   online":"   offline").Append(e.ready?"   Ready":"   Waiting");
                else if(e.outcome=="completed")s.Append($"   {e.elapsed/1000f:F2}s   {e.score} pts   {e.mistakes} errors");
                else s.Append("   ").Append(e.outcome);
                if(e.name==client.User && e.rank>0){
                    s.Append(e.previousRank>0?$"   Global #{e.previousRank} → #{e.rank}":$"   Global #{e.rank}");
                    if(e.personalBest)s.Append("   PB");
                }
            }
            detail.text=s.ToString();
        }
        void Fetch()
        {
            var current=detail;
            int index=category;
            int request=++fetchId;
            int level=difficulty;
            string version=Edition(index>=6 && index<categories.Length-1);
            string board=categories[index];
            connectionNumber=NetworkRuntimeState.ConnectionNumber;
            client.Subscribe(board,level);
            client.Request($"/v2/boards?category={board}&difficulty={level}&assisted={assisted}&weekly={weekly}&edition={version}",null,json=>{
                if(!current||json==null||request!=fetchId)return;
                var data=JsonUtility.FromJson<CoastClient.Ranking>(json);
                var s=new StringBuilder("SERVER TIMED   /   Client-reported play");
                string personal="No personal finish";
                foreach(var row in data.rows){
                    string metric=index==0||board=="survival"?row.deaths+" deaths":index<6?row.retries+" retries":row.mistakes+" errors";
                    if(row.score>0 && index>=6 && board!="survival")metric=$"{row.score} pts";
                    if(row.place<=3)podium[row.place-1].text=$"#{row.place}   {row.username}\n{RecordTime(row.elapsed)}   {metric}";
                    if(row.username==data.me)personal=$"#{row.place}  {row.username}   PB {RecordTime(row.elapsed)} · {metric}";
                }
                current.text=s.Append("\n").Append(personal).ToString();
            });
        }
    }
}
