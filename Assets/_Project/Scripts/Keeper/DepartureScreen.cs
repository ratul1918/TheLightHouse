using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    internal sealed class DepartureScreen : MonoBehaviour
    {
        [SerializeField, Min(.1f)] float fadeSeconds=.32f;
        [SerializeField, Min(2)] float introSeconds=6.5f;
        static readonly string[] Parts={"Jacket","Sweater","Trousers","Boots","Accessories"};
        static readonly string[] Modes={"Story","Survival","Nightmare"};
        static readonly string[] Descriptions={
            "Explore at your own pace. Sprint longer, recover faster.",
            "The original balance of effort and recovery.",
            "Shorter sprints. Slower recovery. Plan your escape."};
        readonly Text[] names=new Text[5];
        readonly Image[] indicators=new Image[3];
        KeeperProfile draft;
        KeeperPortrait portrait;
        RectTransform content,controls,panel;
        MainMenu menu;
        CanvasGroup veil;
        Text message, sync, zoomLabel;
        bool confirmed;
        Text reckoning;
        bool hard;
        void OnEnable() => NetworkRuntimeState.DirectorMessage+=OnReceipt;
        void OnDisable() => NetworkRuntimeState.DirectorMessage-=OnReceipt;
        void OnReceipt(string type,string payload,long sequence)
        {
            if (!busy || KeeperProfile.Guest || type!="PROFILE_SAVED" || payload==null || !payload.Contains("saved")) return;
            confirmed=true;
            if(sync) sync.text="Profile synced";
        }

        bool difficulty, busy, intro, skip, close;
        Texture2D sky;

        internal static void Show(MainMenu menu)
        {
            var canvas=DeviceSkin.Canvas(null,"Departure",120);
            var screen=canvas.gameObject.AddComponent<DepartureScreen>();
            screen.menu=menu;
            screen.draft=KeeperProfile.Current.Copy();
            screen.Build(canvas);
        }

        static RectTransform Box(Transform parent,string id,float x,float y,float w,float h) =>
            Rect(parent,id,Vector2.up,Vector2.up,new(x,-y-h),new(x+w,-y));
        static Text Copy(Transform parent,string id,string value,float x,float y,float w,float h,int size,Color tint,bool heading=false) =>
            Lettered(Label(Box(parent,id,x,y,w,h),value,heading?size:size+5,tint,TextAnchor.MiddleLeft,heading),heading);
        static Button Action(RectTransform area,string text,UnityEngine.Events.UnityAction invoke,int size=19)
        {
            var button=DeviceSkin.Action(area,text,invoke,size+4);
            Lettered(button.GetComponentInChildren<Text>());
            return button;
        }
        static Text Lettered(Text label,bool heading=false)
        {
            if(!heading) label.font=ChartTypefaces.Serif;
            return label;
        }
        static IEnumerator FocusDifficulty(Button button)
        {
            // Consume the wardrobe's Enter before the UI module can submit the ferry button.
            yield return null;
            if (button && button.isActiveAndEnabled && EventSystem.current) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        void Build(RectTransform canvas)
        {
            veil=canvas.gameObject.AddComponent<CanvasGroup>();
            Plate(Rect(canvas,"Night",Vector2.zero,Vector2.one),new Color32(5,13,19,255),true);
            content=Rect(canvas,"Harrow Rock",new(.5f,.5f),new(.5f,.5f),new(-640,-360),new(640,360));
            var haze=Box(content,"Sea mist",0,0,694,720).gameObject.AddComponent<RawImage>();
            sky=new Texture2D(96,96,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<96;y++)
            for(int x=0;x<96;x++)
            {
                var p=new Vector2((x-44)/46f,(y-54)/58f);
                float glow=Mathf.Clamp01(1-p.magnitude);
                var mist=Mathf.PerlinNoise(x*.056f,y*.12f);
                sky.SetPixel(x,y,Color.Lerp(new Color32(5,13,19,255),new Color32(87,122,133,255),glow*(.64f+.43f*mist)));
            }
            sky.Apply(false,true);
            haze.texture=sky;
            haze.raycastTarget=false;
            var view=Box(content,"Daniel preview",60,2,566,679);
            view.gameObject.AddComponent<RawImage>();
            portrait=view.gameObject.AddComponent<KeeperPortrait>();
            portrait.Open(draft);
            controls=Box(content,"Rotation",126,638,428,56);
            Action(Box(controls,"Turn left",0,4,79,40),"Left",()=>portrait.Turn(-45),16);
            Action(Box(controls,"Turn right",349,4,79,40),"Right",()=>portrait.Turn(45),16);
            var zoom=Action(Box(controls,"Zoom",144,4,140,40),"Close-up",null,16);
            zoomLabel=zoom.GetComponentInChildren<Text>();
            zoom.onClick.AddListener(()=>SetZoom(!close));
            Label(Box(content,"Drag tip",82,688,520,23),"Drag to rotate",14,Brass,TextAnchor.MiddleCenter);
            Plate(Box(content,"Spine",647,52,1,616),new Color32(166,146,107,120));
            Stage(false);
            StartCoroutine(Fade(veil,0,1));
        }

        IEnumerator Fade(CanvasGroup group,float from,float to)
        {
            float t=0;
            while(group && t<1)
            {
                group.alpha=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t));
                yield return null;
                t+=Time.unscaledDeltaTime/fadeSeconds;
            }
            if(group) group.alpha=to;
        }

        void Stage(bool chooseDifficulty)
        {
            if(panel) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
            difficulty=chooseDifficulty;
            PositionPreview();
            if(!difficulty)
            {
                panel=Box(content,"Departure details",0,0,1280,720);
                BuildOutfit();
                StartCoroutine(Fade(panel.gameObject.AddComponent<CanvasGroup>(),0,1));
                return;
            }
            panel=Box(content,"Departure details",702,50,520,630);
            Copy(panel,"Station","02   /   WATCH CONDITIONS",0,0,520,30,16,Brass);
            Copy(panel,"Title","Difficulty",0,38,520,64,47,Bone,true);
            Copy(panel,"Instruction","Choose how quickly Daniel tires when sprinting.",1,107,518,36,18,Bone);
            Plate(Box(panel,"Rule",0,156,520,1),Brass);
            BuildDifficulty();
            message=Copy(panel,"Profile status",KeeperProfile.Guest?"Guest   /   Saved on this device":"Account   /   "+KeeperProfile.Account,0,DeadReckoning.Unlocked?158:526,520,DeadReckoning.Unlocked?26:48,16,Brass);
            message.supportRichText=false;
            Action(Box(panel,"Back",0,580,140,48),"Back",Back);
            var next=Action(Box(panel,"Primary action",171,580,349,48),"Board the ferry",Next,19);
            StartCoroutine(FocusDifficulty(next));
            StartCoroutine(Fade(panel.gameObject.AddComponent<CanvasGroup>(),0,1));
        }

        static readonly string[] Categories={"Outerwear","Shirt","Trousers","Footwear","Accessories"};
        static readonly string[] Original={"Keeper Jacket","Wool Henley","Cargo","Deck Boots"};
        static readonly string[] Accessories={"None","Pocket Watch","Compass"};
        readonly Image[] rows=new Image[5];
        readonly GameObject[] borders=new GameObject[5];
        readonly RawImage[] cards=new RawImage[3];
        readonly Text[] cardNames=new Text[3];
        Font serif;
        Texture2D garments;
        int category;

        void SetZoom(bool value)
        {
            close=value;
            portrait.CloseUp(value);
            zoomLabel.text=value?"Zoom out":"Close-up";
        }

        void PositionPreview()
        {
            var view=(RectTransform)portrait.transform;
            view.sizeDelta=difficulty?new(566,679):new(600,720);
            view.anchoredPosition=difficulty?new(343,-341.5f):new(780,-360);
            var mist=(RectTransform)content.Find("Sea mist");
            mist.sizeDelta=difficulty?new(694,720):new(1600,960);
            mist.anchoredPosition=difficulty?new(347,-360):new(800,-258);
            mist.GetComponent<RawImage>().color=difficulty?Color.white:new Color(.78f,.74f,.81f,1);
            controls.gameObject.SetActive(difficulty);
            portrait.SetWardrobe(!difficulty,draft);
            if(close) SetZoom(false);
            content.Find("Drag tip").gameObject.SetActive(difficulty);
            content.Find("Spine").gameObject.SetActive(difficulty);
            portrait.FrameOutfit(!difficulty && category<2);
        }

        Text Caption(Transform parent,string id,string value,int x,int y,int w,int h,int size,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var label=Copy(parent,id,value,x,y,w,h,size,Bone);
            label.font=serif;
            label.fontSize=size;
            label.alignment=align;
            return label;
        }

        static Button Click(RectTransform area,UnityEngine.Events.UnityAction action,Color normal)
        {
            var b=area.gameObject.AddComponent<Button>();
            b.targetGraphic=Plate(area,Color.white,true);
            var c=b.colors;
            c.normalColor=normal;
            c.highlightedColor=c.selectedColor=new Color32(143,116,81,116);
            c.pressedColor=new Color32(162,131,86,180);
            b.colors=c;
            b.navigation=new Navigation { mode=Navigation.Mode.None };
            b.onClick.AddListener(()=>{
                if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
                action();
            });
            return b;
        }

        static Rect Tile(int row)=>new Rect(.5f*(row%2),row<2?.534f:0,.5f,row<2?.466f:.534f);

        RawImage Garment(Transform parent,int x,int y,int size,int row)
        {
            var image=Box(parent,"Garment",x,y,size,size).gameObject.AddComponent<RawImage>();
            image.texture=garments;
            image.raycastTarget=false;
            image.uvRect=Tile(row);
            return image;
        }

        void Change(int row,int step)
        {
            category=(row+Parts.Length)%Parts.Length;
            if(close) SetZoom(false);
            int count=category==4?Accessories.Length:KeeperProfile.Colors.Length;
            draft.Set(category,(draft.Get(category)+step+count)%count);
            Refresh();
        }

        void Shortcut(string id,string key,string hint,int x,int width,UnityEngine.Events.UnityAction action)
        {
            var button=Box(panel,id,x,637,width,44);
            Click(button,action,Color.clear);
            int w=key.Length>1?42:30;
            var rim=Plate(Box(button,"Key",1,7,w,30),Bone);
            Plate(Box(rim.transform,"Inset",2,2,w-4,26),new Color32(12,16,21,255));
            Label(Box(rim.transform,"Code",0,0,w,30),key,16,Bone,TextAnchor.MiddleCenter);
            if(hint.Length>0) Caption(button,"Hint",hint,w+11,0,width-w-11,44,21);
        }

        void BuildOutfit()
        {
            serif=Resources.Load<ChartTypefaces>("Interface/EntrySerif").heading;
            garments=Resources.Load<Texture2D>("Interface/Garments");
            Caption(panel,"Title","Character Customization",75,54,510,60,40);
            Plate(Box(panel,"Rule",77,114,401,1),new Color32(207,183,144,148));
            Caption(panel,"Name","Daniel Hale",77,117,390,42,29);
            for(int i=0;i<Parts.Length;i++)
            {
                int row=i;
                var line=Box(panel,Parts[i],43,190+i*65,475,54);
                rows[i]=Plate(line,new Color32(111,86,60,94));
                var frame=Box(line,"Active edge",0,0,475,54);
                borders[i]=frame.gameObject;
                Color edgeTint=new Color32(215,191,150,159);
                Plate(Box(frame,"Top",0,0,475,2),edgeTint);
                Plate(Box(frame,"Base",0,52,475,2),edgeTint);
                Plate(Box(frame,"Left",0,0,2,54),edgeTint);
                Plate(Box(frame,"Right",473,0,2,54),edgeTint);
                Plate(Box(line,"Separator",15,54,455,1),new Color32(202,187,156,54));
                Click(Box(line,"Select "+Parts[i],0,0,238,54),()=>Change(row,0),Color.clear);
                if(i<4) Garment(line,21,10,34,i).color=new Color(2,2,2,1);
                else
                {
                    var dial=Box(line,"Timepiece",25,14,26,26);
                    for(int j=0;j<12;j++)
                    {
                        var tick=Box(dial,"Rim",9,0,8,2);
                        tick.pivot=new(.5f,-5.5f);
                        tick.anchoredPosition=new(13,-13);
                        Plate(tick,Bone);
                        tick.localRotation=Quaternion.Euler(0,0,j*30);
                    }
                    Plate(Box(dial,"Crown",10,-4,6,4),Bone);
                    Plate(Box(dial,"Hour",12,5,2,9),Bone);
                    Plate(Box(dial,"Minute",12,12,7,2),Bone);
                }
                Caption(line,"Category",Categories[i],67,0,165,54,23);
                foreach(int step in new[]{-1,1})
                {
                    var arrow=Box(line,Parts[i]+(step<0?" previous":" next"),step<0?236:431,0,44,54);
                    Click(arrow,()=>Change(row,step),Color.clear);
                    Caption(arrow,"Arrow",step<0?"‹":"›",0,-4,44,54,39,TextAnchor.MiddleCenter);
                }
                names[i]=Caption(line,Parts[i]+" dye","",278,0,155,54,22,TextAnchor.MiddleCenter);
                Click(Box(line,"Cycle "+Parts[i],280,0,149,54),()=>Change(row,1),Color.clear);
            }
            for(int i=0;i<3;i++)
            {
                int step=i;
                var tile=Box(panel,"Colour "+i,1080,128+i*131,126,121);
                Plate(tile,i==0?Bone:new Color32(180,171,149,65));
                int edge=i==0?3:2;
                var face=Box(tile,"Preview",edge,edge,126-edge*2,121-edge*2);
                Click(face,()=>Change(category,step),new Color32(17,25,32,255));
                cards[i]=Garment(tile,7,4,112,0);
                cardNames[i]=Caption(tile,"Accessory","",2,0,122,121,20,TextAnchor.MiddleCenter);
            }
            foreach(int step in new[]{-1,1})
            {
                var arrow=Box(panel,step<0?"Previous colour":"Next colour",1080,step<0?85:512,126,42);
                Click(arrow,()=>Change(category,step),Color.clear);
                var chevron=Caption(arrow,"Arrow","›",42,-6,42,54,43,TextAnchor.MiddleCenter);
                chevron.transform.localRotation=Quaternion.Euler(0,0,-90*step);
            }
            Shortcut("Previous category","A","",57,35,()=>Change(category-1,0));
            Shortcut("Next category","D","Change Category",95,212,()=>Change(category+1,0));
            Shortcut("Previous option","↑","",319,35,()=>Change(category,-1));
            Shortcut("Next option","↓","Change Option",357,202,()=>Change(category,1));
            Shortcut("Reset outfit","R","Reset",580,125,ResetOutfit);
            Shortcut("Back","Esc","Back",719,138,Back);
            Shortcut("Primary action","↵","Choose difficulty",1002,232,Next);
            if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Refresh();
        }

        void ResetOutfit()
        {
            for(int i=0;i<Parts.Length;i++) draft.Set(i,0);
            Refresh();
        }

        void BuildDifficulty()
        {
            for(int i=0;i<3;i++)
            {
                int index=i;
                var option=Box(panel,"Choose "+Modes[i],0,185+i*111,520,97);
                var button=option.gameObject.AddComponent<Button>();
                button.targetGraphic=Plate(option,Slate,true);
                indicators[i]=Plate(Box(option,"Marker",0,0,5,97),Brass);
                Copy(option,"Mode",Modes[i],23,6,470,38,25,Brass,true);
                Copy(option,"Effect",Descriptions[i],24,43,464,47,16,Bone);
                button.onClick.AddListener(()=>{draft.difficulty=index; Refresh();});
            }
            reckoning=null;
            if(DeadReckoning.Unlocked)
            {
                var toggle=Action(Box(panel,"Dead Reckoning",0,520,520,50),"",()=>{hard=!hard;Refresh();},16);
                reckoning=toggle.GetComponentInChildren<Text>();
                Lettered(reckoning).fontSize=22;
                reckoning.alignment=TextAnchor.MiddleLeft;
                reckoning.rectTransform.offsetMin=new(24,2);
            }
            Refresh();
        }

        void Refresh()
        {
            if(difficulty)
            {
                for(int i=0;i<3;i++)
                {
                    bool on=draft.difficulty==i;
                    indicators[i].color=on?Brass:Slate;
                    indicators[i].transform.parent.Find("Mode").GetComponent<Text>().text=on?Modes[i]+"    /    Selected":Modes[i];
                }
                if(reckoning) reckoning.text=hard?"Dead Reckoning    /    On   ·   No chart, a thirsty lamp":"Dead Reckoning    /    Off";
                return;
            }
            for(int i=0;i<Parts.Length;i++)
            {
                borders[i].SetActive(i==category);
                rows[i].color=i==category?new Color32(127,100,70,55):Color.clear;
                int choice=draft.Get(i);
                names[i].text=i==4?Accessories[choice]:choice==0?Original[i]:KeeperProfile.Colors[choice];
            }
            for(int i=0;i<cards.Length;i++)
            {
                cards[i].enabled=category!=4;
                cardNames[i].enabled=category==4;
                int col=draft.Get(category)+i;
                if(category==4) cardNames[i].text=Accessories[col%Accessories.Length];
                else
                {
                    cards[i].uvRect=Tile(category);
                    cards[i].color=Color.Lerp(KeeperProfile.Swatches[col%KeeperProfile.Colors.Length],Color.white,.23f);
                }
            }
            portrait.FrameOutfit(category<2 || category==4);
            portrait.Dress(draft);
        }

        void Update()
        {
            var key=Keyboard.current;
            if(key==null) return;
            if(key.escapeKey.wasPressedThisFrame) { Back();return; }
            if(!busy && !difficulty)
            {
                if(key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame) { Next(); return; }
                float wheel=Mouse.current?.scroll.ReadValue().y??0;
                if(wheel!=0) SetZoom(wheel>0);
                if(key.aKey.wasPressedThisFrame) Change(category-1,0);
                if(key.dKey.wasPressedThisFrame) Change(category+1,0);
                if(key.upArrowKey.wasPressedThisFrame) Change(category,-1);
                if(key.downArrowKey.wasPressedThisFrame) Change(category,1);
                if(key.rKey.wasPressedThisFrame) ResetOutfit();
            }
            if(!busy)
            {
                if(key.leftArrowKey.wasPressedThisFrame) portrait.Turn(-30);
                if(key.rightArrowKey.wasPressedThisFrame) portrait.Turn(30);
            }
        }

        void Back()
        {
            if(intro) {skip=true;return;}
            if(busy)return;
            if(difficulty) Stage(false);
            else { menu.ReturnFromSetup(); Destroy(gameObject); }
        }

        void Next()
        {
            if(busy)return;
            if(!difficulty) Stage(true);
            else StartCoroutine(Depart());
        }

        IEnumerator Depart()
        {
            busy=true;
            confirmed=false;
            var group=panel.GetComponent<CanvasGroup>();
            group.interactable=false;
            if(!KeeperProfile.Guest)
            {
                message.text="Saving your profile…";
                KeeperProfile saved=null;
                yield return KeeperProfileClient.Exchange(FindAnyObjectByType<AuthClient>(),draft,value=>saved=value);
                if(saved==null)
                {
                    message.text="Profile save failed. Retry or go back to Account.";
                    message.color=Error;
                    group.interactable=true;
                    busy=false;
                    yield break;
                }
                saved.accessory=draft.accessory;
                draft=saved;
            }
            KeeperProfile.Commit(draft);
            DeadReckoning.Choose(hard);
            GameSettingsManager.Instance?.UpdateOptions(o=>o.difficulty=draft.difficulty);
            yield return Fade(group,1,0);
            panel.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            content.Find("Drag tip").gameObject.SetActive(false);
            portrait.GetComponent<RawImage>().raycastTarget=false;
            portrait.FaceCamera();
            portrait.CloseUp(true);
            intro=true;
            var story=Box(content,"Ferry prologue",703,172,510,420);
            Copy(story,"Date","HARROW ROCK    /    PROLOGUE",0,0,500,34,17,Brass);
            Copy(story,"Chapter","The crossing",0,51,500,70,43,Bone,true);
            Copy(story,"Story","Six men went overboard that night.\nI heard them calling.\n\nI kept sailing.",0,132,490,172,24,Bone);
            Copy(story,"Location","First light   ·   Bound for the keeper’s post",0,325,495,40,17,Brass);
            Action(Box(story,"Skip intro",0,386,180,42),"Skip intro",()=>skip=true,16);
            sync=Copy(story,"Save status",KeeperProfile.Guest?"Saved locally":confirmed?"Profile synced":"Profile saved",207,386,290,42,16,Brass);
            yield return Fade(story.gameObject.AddComponent<CanvasGroup>(),0,1);
            for(float t=0;t<introSeconds && !skip;t+=Time.unscaledDeltaTime)
                yield return null;
            yield return Fade(veil,1,0);
            menu.BeginCampaign();
            Destroy(gameObject);
        }

        void OnDestroy() { if(sky) Destroy(sky); }
    }
}
