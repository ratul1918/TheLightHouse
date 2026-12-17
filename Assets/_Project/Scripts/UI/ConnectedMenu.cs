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
        Text heading,connection,detail;
        InputField input;
        string tab="Story Mode";
        int game,category,difficulty=1;
        bool assisted;
        int lastRevision=-1;
        string lastCode,lastPhase;
        long second;
        bool dirty;
        string[] categories;
        static readonly string[] tabs={"Story Mode","Coastguard","Online Challenge","Leaderboards","Profile","Settings"};

        void Start()
        {
            menu=GetComponent<MainMenu>();client=CoastClient.Current;
            categories=new string[7+MiniGameDefinition.All.Length];
            categories[0]="story";categories[6]="daily";
            for(int i=1;i<=5;i++)categories[i]="act"+i;
            for(int i=7;i<categories.Length;i++)categories[i]=MiniGameDefinition.All[i-7].Id;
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
            long tick=client?client.ServerNow/1000:0;
            if(!dirty && second==tick)return;
            second=tick;dirty=false;
            connection.text=!client||!client.Signed?"OFFLINE  /  Sign in for connected modes":
                client.Error??(client.GetComponent<NetworkClient>().IsConnected?"LIVE  /  "+client.User:"Reconnecting  /  "+client.User);
            if(tab is "Coastguard" or "Online Challenge")
            {
                if(lastCode!=r?.code||lastPhase!=r?.phase||lastRevision!=(r?.revision??-1))Draw();
                else if(r!=null && r.phase=="countdown")Status(r);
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
                    DeviceSkin.Action(Rect(main,label,new(.04f,.715f-i*.105f),new(.30f,.805f-i*.105f)),label,()=>Open(label),18);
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
        void Draw()
        {
            heading.text=tab;
            if(body){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Rect(panel.GetChild(0),"Dispatch content",new(.345f,.055f),new(.95f,.805f));
            detail=Label(Rect(body,"Details",new(0,.46f),new(1,1)),"",19,Bone,TextAnchor.UpperLeft);
            detail.supportRichText=false;
            if(tab=="Story Mode"){
                detail.text="HARROW ROCK   /   Five acts\n\nStart a new story or continue your keeper’s watch from the main menu. Local campaigns remain available offline.";
                ButtonAt("New game",0,0,()=>{Close();menu.StartGame();});
                ButtonAt("Back to title",1,0,Close);return;
            }
            if(tab=="Settings"){Close();menu.ShowSettings();return;}
            if(tab=="Profile"){
                var p=KeeperProfile.Current;
                detail.text=(client && client.Signed?client.User:"Local keeper")+"\n\nJacket · "+KeeperProfile.Colors[p.jacket]+"     Boots · "+KeeperProfile.Colors[p.boots]+"\nDifficulty · "+p.difficulty+"\nCloud · "+NetworkRuntimeState.CloudStatus;
                ButtonAt("Account",0,0,()=>{Close();menu.ShowLogin();});return;
            }
            if(!client||!client.Signed){
                detail.text="Sign in to share a watch or set a time. Your local campaign is available in Story Mode.";
                ButtonAt("Sign in",0,0,()=>{Close();menu.ShowLogin();});return;
            }
            if(tab=="Leaderboards"){
                ButtonAt("Board · "+categories[category],0,0,()=>{category=(category+1)%categories.Length;Draw();});
                ButtonAt(assisted?"Assisted":"Unassisted",1,0,()=>{assisted=!assisted;Draw();});
                if(category<6)ButtonAt("Difficulty · "+difficulty,0,1,()=>{difficulty=(difficulty+1)%3;Draw();});
                ButtonAt("Refresh",1,1,Fetch);Fetch();return;
            }
            var r=client.State;
            lastCode=r?.code;lastPhase=r?.phase;lastRevision=r?.revision??-1;
            if(r!=null)
            {
                Status(r);
                if(r.kind=="companion"){
                    if(!string.IsNullOrEmpty(r.pending)){
                        ButtonAt("Approve",0,0,()=>client.Command("approve",target:r.pending));
                        ButtonAt("Deny",1,0,()=>client.Command("deny",target:r.pending));
                    }
                    ButtonAt("Return to story",0,1,Close);
                    ButtonAt("Operator page",1,1,Dashboard);
                }
                else if(tab!="Online Challenge") ButtonAt("View challenge",0,0,()=>Open("Online Challenge"));
                else if(r.phase=="lobby" && r.owner==client.User) ButtonAt("Start countdown",0,0,()=>client.Command("start"));
                ButtonAt("Leave room",1,2,client.Leave);return;
            }
            if(tab=="Coastguard"){
                detail.text="COASTGUARD COMPANION MODE\n\nShare the code with a second signed-in operator. Approving marks ranked story play as assisted. Operators can advise and acknowledge distress calls.";
                ButtonAt("Create watch",0,0,()=>client.Create("companion"));
                ButtonAt("Open operator page",1,0,Dashboard);
                ButtonAt("Recover last room",0,1,Recover);return;
            }
            detail.text="Same equipment, one attempt. The clock includes loading and pauses. Practice items never enter your campaign.";
            var def=MiniGameDefinition.All[game];
            ButtonAt(def.Title+"  ›",0,0,()=>{game=(game+1)%7;Draw();});
            ButtonAt("Public race",1,0,()=>client.Create("public",def.Id));
            ButtonAt("Private race",0,1,()=>client.Create("private",def.Id));
            ButtonAt("Daily challenge",1,1,()=>client.Create("daily"));
            var field=Rect(body,"Access code",new(0,.012f),new(.315f,.137f));
            Plate(field,Slate,true);
            input=field.gameObject.AddComponent<InputField>();
            input.textComponent=Label(Rect(field,"Code",new(.06f,0),new(.96f,1)),"",17,Bone);
            input.placeholder=Label(Rect(field,"Placeholder",new(.06f,0),new(.96f,1)),"Room code",17,Brass);
            input.characterLimit=10;
            DeviceSkin.Action(Rect(body,"Join",new(.32f,.012f),new(.49f,.137f)),"Join",()=>client.Join(input.text.Trim()),17);
            ButtonAt("Recover last room",1,2,Recover);
            var current=detail;
            client.Request("/v2/rooms",null,json=>{
                if(!current||json==null)return;
                current.text+="\n\nOPEN CHANNELS";
                int shown=0;
                foreach(var open in JsonUtility.FromJson<CoastClient.ListReply>(json).rooms)
                    if(shown++<4)
                    current.text+="\n"+open.code+"   ·   "+open.game+"   ·   "+open.count+"/8";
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
            var s=new StringBuilder(r.game).Append("   /   ").Append(r.code).Append("   ·   ").Append(r.phase);
            if(r.phase=="countdown")s.Append("   ").Append(Math.Max(0,(r.start-client.ServerNow+999)/1000)).Append("s");
            if(r.entries!=null)foreach(var e in r.entries)s.Append("\n").Append(e.name).Append("    ").Append(e.outcome).Append("    ").Append(e.elapsed>0?(e.elapsed/1000f).ToString("F3")+" s":e.score.ToString());
            detail.text=s.ToString();
        }
        void Fetch()
        {
            var current=detail;
            int index=category;
            client.Request("/v2/boards?category="+categories[index]+"&difficulty="+(index<6?difficulty:1)+"&assisted="+(assisted?"true":"false"),null,json=>{
                if(!current||json==null)return;
                var data=JsonUtility.FromJson<CoastClient.Ranking>(json);
                var s=new StringBuilder("SERVER TIMED   /   Client-reported gameplay");
                foreach(var row in data.rows)
                    if(row.place<=6 || row.username==data.me)s.Append("\n").Append(row.place).Append("    ").Append(row.username).Append("    ").Append((row.elapsed/1000f).ToString("F3")).Append(" s").Append(row.username==data.me?"    PB":"");
                current.text=s.ToString();
            });
        }
    }
}
