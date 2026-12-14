
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>Scene-local projection of the campaign HUD's existing player and objective.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class IslandChart : MonoBehaviour
    {
        static IslandChart active;
        static int cancelFrame = -1;
        static readonly Color Brass = new Color32(182,154,101,255);
        static readonly Color Bone = new Color32(216,212,201,255);
        static readonly string[] FloorKeys = {"chart/exterior","chart/cellar","chart/ground","chart/study","chart/upper","chart/lantern","chart/spiral-low","chart/spiral-high"};
        readonly Texture2D[] sheets = new Texture2D[8];
        readonly bool[] discovered = new bool[8];
        IslandChartData atlas;
        FirstPersonController player;
        PlayerHealthState health;
        SaveSystem save;
        Boatman boat;
        ShorelineEnding farewell;
        GameStateMachine state;
        GameOptionsData defaults = new();
        static readonly int[] FloorOrder={0,1,2,3,4,6,7,5};
        Texture2D exploredCellar;
        CanvasGroup visibility;
        RectTransform frame, arrow, diamond, stair;
        RawImage paper;
        Text title, instruction, arrowLevel;
        Font bodyFont, headingFont;
        RectTransform[] landmarks;
        string[] landmarkKeys;
        Sprite surround;
        InputAction binding;
        int floor, viewed=-1, pendingFloor=-1;
        float floorSince, nextSample;
        float size=-1;
        bool expanded, handling, reading;
        string objective;
        Transform target;
        readonly Dictionary<string,Transform> destinations = new();
        ChartRoom room;
        int width, height;
        GameOptionsData Options => GameSettingsManager.Instance ? GameSettingsManager.Instance.CurrentOptions : defaults;

        internal void Initialize(FirstPersonController owner)
        {
            var json=Resources.Load<TextAsset>("Charts/atlas");
            if (!json || !owner) { enabled=false; return; }
            atlas=JsonUtility.FromJson<IslandChartData>(json.text);
            for(int i=0;i<sheets.Length;i++) sheets[i]=Resources.Load<Texture2D>("Charts/floor"+i);
            player=owner; exploredCellar=Resources.Load<Texture2D>("Charts/cellar-explored");
            bodyFont=Resources.Load<Font>("Interface/Inter");
            headingFont=Resources.Load<ChartTypefaces>("Charts/typefaces").heading;
            health=owner.GetComponent<PlayerHealthState>();
            save=FindAnyObjectByType<SaveSystem>();
            boat=FindAnyObjectByType<Boatman>(); farewell=FindAnyObjectByType<ShorelineEnding>(); state=FindAnyObjectByType<GameStateMachine>();
            binding=owner.ChartInput;
            binding?.Enable();
            Build();
            active=this;
            SetObjective(save ? save.ChartObjective : null);
            GameEvents.ObjectiveChanged+=SetObjective;
            GameEvents.ReadingStateChanged+=Read;
            GameEvents.ViewmodelInteractionChanged+=Handle;
            GameEvents.PlayerRespawned+=ResetTracking;
        }

        void ResetTracking() { Close(); pendingFloor=-1; nextSample=0; handling=reading=false; }
        void Handle(Interactor source,IInteractable item,bool started) { if(source && source.transform.IsChildOf(player.transform)) handling=started; }
        void Read(ReadingStateChangedEvent e) => reading=e.IsReading;
        void OnDisable() { Close(); }
        void OnDestroy()
        {
            if(active==this)active=null;
            GameEvents.ObjectiveChanged-=SetObjective;
            GameEvents.ReadingStateChanged-=Read;
            GameEvents.ViewmodelInteractionChanged-=Handle;
            GameEvents.PlayerRespawned-=ResetTracking;
            if(surround)Destroy(surround);
        }

        internal static bool ConsumeCancel()
        {
            if(cancelFrame==Time.frameCount)return true;
            if(!active || !active.expanded)return false;
            active.Close(); cancelFrame=Time.frameCount; return true;
        }

        void Close()
        {
            if(!expanded)return;
            expanded=false;
            if(player)player.UnlockControls(this);
            viewed=-1;size=-1;
        }

        void LateUpdate()
        {
            if(!frame || !player)return;
            bool available=Time.timeScale>0 && player.CanReadChart(this) && !reading && !handling &&
                !(health && health.IsCaught) && !(boat && boat.IsPresenting) && !(farewell && farewell.IsPresenting) &&
                !(state && state.Current==GameState.Ending) && !(LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible);
            if(!available)Close();
            if(available && binding!=null && binding.WasPressedThisFrame() && cancelFrame!=Time.frameCount)
            {
                if(expanded) Close();
                else {expanded=true;player.LockControls(this,true);viewed=-1;size=-1;}
            }
            var options=Options;
            float opacity=available && (expanded||options.chartEnabled) ? (expanded?1:Mathf.Clamp(options.chartOpacity,.35f,1)):0;
            if (DevicePopup.IsOpen) opacity = 0f;
            visibility.alpha=options.motionSicknessReduction||options.reducedCameraShake?opacity:
                Mathf.MoveTowards(visibility.alpha,opacity,Time.unscaledDeltaTime*6);
            if(!available)return;
            if(Time.unscaledTime>=nextSample)
            {
                nextSample=Time.unscaledTime+.10f;
                int next=atlas.Locate(player.transform.position,floor,out room);
                if(next!=pendingFloor) {pendingFloor=next;floorSince=Time.unscaledTime;}
                if(next==floor || Time.unscaledTime-floorSince>=.25f)
                {
                    floor=next;
                    Discover(floor);
                    if(room!=null && room.layer==floor && save && !save.KnowsChartEntry(landmarkKeys[System.Array.IndexOf(atlas.rooms,room)]))
                        save.DiscoverChartEntry(landmarkKeys[System.Array.IndexOf(atlas.rooms,room)]);
                }
            }
            if(visibility.alpha<.001f)return;
            if(expanded && Keyboard.current is {} keyboard)
            {
                int step=keyboard.rightArrowKey.wasPressedThisFrame?1:keyboard.leftArrowKey.wasPressedThisFrame?-1:0;
                if(step!=0)
                    for(int i=1;i<=sheets.Length;i++)
                    {
                        int cursor=System.Array.IndexOf(FloorOrder,viewed<0?floor:viewed);
                        int layer=FloorOrder[(cursor+step*i+sheets.Length)%sheets.Length];
                        if(Known(layer)){viewed=layer;break;}
                    }
            }
            if(size!=options.chartSize || width!=Screen.width || height!=Screen.height) Layout(options.chartSize);
            int selected=expanded && viewed>=0?viewed:floor;
            RenderChart(selected);
        }

        bool Known(int i)=>i==0 || discovered[i] || (save && save.KnowsChartEntry(FloorKeys[i]));
        void Discover(int i)
        {
            if(discovered[i])return;
            discovered[i]=true;
            if(save)save.DiscoverChartEntry(FloorKeys[i]);
        }

        void SetObjective(string value)
        {
            objective=value;
            string name=value switch
            {
                "Reach the tower"=>"Tower Door", "Inspect the meal"=>"Hot Meal", "Operate the radio"=>"Radio",
                "Repair the auxiliary circuit at the fuse box"=>"Lamp", "Find fuel in the boat shed"=>"Fuel Can",
                "Light the lamp" or "Restore the lighthouse lamp" or "Keep the lamp fed" or "Keep the light alive"=>"Lamp",
                "Keep the lamp alive with the crank" or "Hold the light" or "Hold the light until dawn" or "Hold until first light" or "Crane is drawing them away"=>"Crank Station",
                "Do not open the front door" or "Hide and stay quiet" or "Keep quiet. Find somewhere to hide."=>"cover",
                "Read the Marguerite page"=>"marguerite-wreck",
                "Follow the signal"=>FindAnyObjectByType<RadioSignalTracker>() is { SignalLocated: false } ? "receiver" : "shelf",
                "Follow the signal into the cellar"=>"shelf",
                "Find the source of Marta's voice"=>"recorder",
                "Inspect the family photograph"=>"photograph",
                "Reach the courtyard and hold the light"=>"Courtyard Trigger",
                "Crank, hide, and watch the windows"=>"Crank Station",
                "Open Crane's room"=>"Crane's Room Door",
                "Read the harbor ledger"=>"Harbor board ledger",
                "Find more fuel in the storeroom"=>"cellar-door",
                "Inspect the wet footprints"=>"Wet footprints (Act 2)",
                "Restore the light"=>"Crank Station",
                "Find out what happened"=>"lighthouse-leash",
                "Restore the lighthouse beacon" or "Restore the beacon"=>"Lamp",
                "Read Crane's final entry"=>"Crane's final entry", "Find the key to Crane's room"=>"Crane Room Key",
                "Get to the dock"=>"Dock Trigger", "Board the morning boat"=>"boat",
                _=>null
            };
            target=null;
            if (name!=null && !destinations.TryGetValue(name,out target))
            {
                // Several decorative objects also have the name Lamp.
                target=name switch
                {
                    "marguerite-wreck" or "lighthouse-leash"=>System.Array.Find(FindObjectsByType<LogbookPickup>(), page=>page.PageId==name)?.transform,
                    "cover"=>System.Array.Find(FindObjectsByType<HidingSpot>(),spot=>spot.Id=="generator-locker")?.transform,
                    "shelf"=>FindAnyObjectByType<HiddenCellarRoom>()?.transform,
                    "boat"=>FindAnyObjectByType<BoatEnding>()?.transform,
                    "receiver"=>FindAnyObjectByType<RadioSignalTracker>()?.transform,
                    "recorder"=>FindAnyObjectByType<RecordedTransmitter>()?.transform,
                    "photograph"=>FindAnyObjectByType<FamilyPhoto>()?.transform,
                    "Lamp"=>FindAnyObjectByType<LanternInteract>()?.transform,
                    "Crank Station"=>FindAnyObjectByType<CrankStation>()?.transform,
                    "Harbor board ledger"=>FindAnyObjectByType<Ledger>()?.transform,
                    "Crane's Room Door"=>FindAnyObjectByType<LockedRoomDoor>()?.transform,
                    "cellar-door"=>System.Array.Find(FindObjectsByType<Door>(),door=>door.DoorId==name)?.transform,
                    _=>GameObject.Find(name)?.transform
                };
                if(target)destinations.Add(name,target);
            }
            if(expanded) SetLegend();
        }

        void Layout(float preference)
        {
            width=Screen.width;height=Screen.height;size=preference;
            var host=(RectTransform)transform;
            Vector2 anchor=expanded?new(.5f,.5f):Vector2.one;
            frame.anchorMin=frame.anchorMax=frame.pivot=anchor;
            frame.anchoredPosition=expanded?Vector2.zero:new Vector2(-24,-24);
            frame.sizeDelta=expanded?new Vector2(Mathf.Min(host.rect.width*.76f,900),Mathf.Min(host.rect.height*.82f,850)):
                new Vector2(300,230)*Mathf.Lerp(.8f,1.15f,Mathf.Clamp01(preference/2));
            instruction.gameObject.SetActive(expanded);
            paper.rectTransform.offsetMin=new Vector2(10,expanded?72:12);
            paper.rectTransform.offsetMax=new Vector2(-10,-37);
            if(expanded)SetLegend();
        }
        void SetLegend()
        {
            instruction.text=(string.IsNullOrEmpty(objective)?"":objective+"\n")+"Triangle  Daniel     Diamond  Objective     Dot  Landmark     Steps  Stairway     ← →  Floors     "+binding?.GetBindingDisplayString()+"  Close";
        }

        void RenderChart(int selected)
        {
            var layer=atlas.layers[selected];
            var sheet=selected==1 && save && save.KnowsChartEntry("chart/room/hidden-room")?exploredCellar:sheets[selected];
            if(paper.texture!=sheet)paper.texture=sheet;
            string label=selected==floor && room!=null && room.layer==selected ? room.title:layer.title;
            if(title.text!=label)title.text=label;
            var uv=layer.Project(player.transform.position);
            float aspect=paper.rectTransform.rect.width/Mathf.Max(1,paper.rectTransform.rect.height);
            float sy=expanded?Mathf.Max(1,1/aspect):Mathf.Min(.95f,1/aspect);
            float sx=sy*aspect;
            var rect=new Rect(expanded?(1-sx)/2:Mathf.Clamp(uv.x-sx/2,0,1-sx),
                expanded?(1-sy)/2:Mathf.Clamp(uv.y-sy/2,0,1-sy),sx,sy);
            if(paper.uvRect!=rect)paper.uvRect=rect;
            Place(arrow,uv,rect,selected==floor);
            var rotation=Quaternion.Euler(0,0,-player.transform.eulerAngles.y);
            if(Quaternion.Angle(arrow.localRotation,rotation)>.08f)arrow.localRotation=rotation;
            bool mark=target && target.gameObject.activeInHierarchy && Options.objectiveAssistance;
            int goalFloor=mark?atlas.Locate(target.position,-1,out _):selected;
            Vector3 connection=layer.stair;
            if(selected!=1 && goalFloor==1 && selected<=2)
                foreach(var r in atlas.rooms)if(r.id=="cellar-stair"){connection=r.bounds.center;break;}
            bool different=goalFloor!=selected;
            var destination=layer.Project(mark&&!different?target.position:connection);
            destination.x=Mathf.Clamp(destination.x,rect.xMin+rect.width*.05f,rect.xMax-rect.width*.05f);
            destination.y=Mathf.Clamp(destination.y,rect.yMin+rect.height*.08f,rect.yMax-rect.height*.08f);
            Place(diamond,destination,rect,mark);
            string level=different?(atlas.layers[goalFloor].elevation>layer.elevation?"↑":"↓"):"";
            if(arrowLevel.text!=level)arrowLevel.text=level;
            Place(stair,layer.Project(layer.stair),rect,expanded && selected!=0);
            for(int i=0;i<landmarks.Length;i++)
            {
                var r=atlas.rooms[i];
                bool known=r.id is "dock" or "courtyard" or "boat-shed" or "vestibule" || (save && save.KnowsChartEntry(landmarkKeys[i]));
                Place(landmarks[i],layer.Project(r.bounds.center),rect,expanded && known && (selected==r.layer || selected==0 && r.id is "boat-shed" or "vestibule"));
            }
        }
        static void Place(RectTransform mark,Vector2 uv,Rect view,bool visible)
        {
            Vector2 p=(uv-view.position)/view.size;
            visible &= p.x>=.025f && p.x<=.975f && p.y>=.035f && p.y<=.965f;
            if(mark.gameObject.activeSelf!=visible)mark.gameObject.SetActive(visible);
            if(visible && (mark.anchorMin-p).sqrMagnitude>.00000003f) mark.anchorMin=mark.anchorMax=p;
        }

        void Build()
        {
            frame=Node("Navigation chart",transform);
            frame.gameObject.AddComponent<Canvas>();
            visibility=frame.gameObject.AddComponent<CanvasGroup>();
            visibility.alpha=0;visibility.interactable=visibility.blocksRaycasts=false;
            var texture=Resources.Load<Texture2D>("Charts/brass-frame");
            surround=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(21,21,21,21));
            var rim=frame.gameObject.AddComponent<Image>();rim.sprite=surround;rim.type=Image.Type.Sliced;rim.raycastTarget=false;
            title=Text(frame,"Location",20,Bone,true); Stretch(title.rectTransform,new(14,-35),new(-52,-2),true);
            var north=Text(frame,"N",17,Brass);north.text="N ↑";north.alignment=TextAnchor.MiddleRight;Stretch(north.rectTransform,new(0,-35),new(-15,-2),true);
            paper=Node("Soundings",frame).gameObject.AddComponent<RawImage>();paper.raycastTarget=false;
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;
            landmarks=new RectTransform[atlas.rooms.Length];landmarkKeys=new string[landmarks.Length];
            for(int i=0;i<landmarks.Length;i++)
            {
                var r=atlas.rooms[i];landmarkKeys[i]="chart/room/"+r.id;
                var text=Text(paper.transform,r.id,13,Bone);
                text.text="• "+r.title;landmarks[i]=text.rectTransform;text.rectTransform.sizeDelta=new Vector2(105,18);
            }
            stair=Marker("Stairs",ChartSymbol.Shape.Steps,Brass);diamond=Marker("Objective",ChartSymbol.Shape.Objective,Brass);
            arrowLevel=Text(diamond,"Other floor",17,Bone);arrowLevel.rectTransform.anchoredPosition=new Vector2(15,0);
            arrow=Marker("Daniel",ChartSymbol.Shape.Bearing,Bone);
            instruction=Text(frame,"Chart legend",17,Bone);instruction.alignment=TextAnchor.MiddleCenter;
            Stretch(instruction.rectTransform,new(9,6),new(-9,68),false);
        }
        RectTransform Marker(string name,ChartSymbol.Shape shape,Color ink)
        {
            var marker=Node(name,paper.transform).gameObject.AddComponent<ChartSymbol>();
            marker.shape=shape;
            marker.raycastTarget=false;marker.color=ink;
            marker.rectTransform.sizeDelta=new Vector2(28,28);return marker.rectTransform;
        }
        Text Text(Transform parent,string name,int points,Color color,bool heading=false)
        {
            var t=Node(name,parent).gameObject.AddComponent<Text>();
            t.font=heading?headingFont:bodyFont;t.fontSize=points;t.color=color;
            t.alignment=heading?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.text="";
            return t;
        }
        static RectTransform Node(string name,Transform parent)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;
        }
        static void Stretch(RectTransform r,Vector2 min,Vector2 max,bool top)
        {
            r.anchorMin=new Vector2(0,top?1:0);r.anchorMax=new Vector2(1,top?1:0);r.offsetMin=min;r.offsetMax=max;
        }
    }
}
