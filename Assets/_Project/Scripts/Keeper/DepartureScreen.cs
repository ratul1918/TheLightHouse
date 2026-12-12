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
        static readonly string[] Parts={"Jacket","Sweater","Trousers","Boots"};
        static readonly string[] Modes={"Story","Survival","Nightmare"};
        static readonly string[] Descriptions={
            "Explore at your own pace. Sprint longer and recover faster.",
            "The original balance of effort and recovery.",
            "Shorter sprints. Slower recovery. Plan your escape."};
        readonly Image[,] rims=new Image[4,6];
        readonly Text[] names=new Text[4];
        readonly Image[] indicators=new Image[3];
        KeeperProfile draft;
        KeeperPortrait portrait;
        RectTransform content,controls,panel;
        MainMenu menu;
        CanvasGroup veil;
        Text message, sync;
        bool confirmed;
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
            Label(Box(parent,id,x,y,w,h),value,size,tint,TextAnchor.MiddleLeft,heading);
        static void Select(Button button)
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(button.gameObject);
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
            zoom.onClick.AddListener(()=>{
                close=!close;
                portrait.CloseUp(close);
                zoom.GetComponentInChildren<Text>().text=close?"Full length":"Close-up";
            });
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
            panel=Box(content,"Departure details",702,50,520,630);
            Copy(panel,"Station",difficulty?"02   /   WATCH CONDITIONS":"01   /   KEEPER'S OUTFIT",0,0,520,30,16,Brass);
            Copy(panel,"Title",difficulty?"Difficulty":"Daniel Hale",0,38,520,64,47,Bone,true);
            Copy(panel,"Instruction",difficulty?"Choose how quickly Daniel tires when sprinting.":"Select a colour for each piece of clothing.",1,107,518,36,18,Bone);
            Plate(Box(panel,"Rule",0,156,520,1),Brass);
            if(difficulty) BuildDifficulty(); else BuildOutfit();
            message=Copy(panel,"Profile status",KeeperProfile.Guest?"Guest   /   Saved on this device":"Account   /   "+KeeperProfile.Account,0,526,520,48,16,Brass);
            message.supportRichText=false;
            Action(Box(panel,"Back",0,580,140,48),"Back",Back);
            var next=Action(Box(panel,"Primary action",171,580,349,48),difficulty?"Board the ferry":"Choose difficulty",Next,19);
            Select(next);
            StartCoroutine(Fade(panel.gameObject.AddComponent<CanvasGroup>(),0,1));
        }

        void BuildOutfit()
        {
            for(int i=0;i<4;i++)
            {
                int row=i;
                int y=179+i*86;
                Copy(panel,Parts[i],Parts[i],0,y,145,34,21,Bone);
                names[i]=Copy(panel,Parts[i]+" dye","",0,y+32,140,26,15,Brass);
                for(int k=0;k<6;k++)
                {
                    int col=k;
                    var frame=Box(panel,Parts[i]+" "+KeeperProfile.Colors[k],150+k*63,y+2,54,54);
                    var rim=Plate(frame,Slate,true);
                    rims[i,k]=rim;
                    var swatch=Plate(Rect(frame,"Fabric",Vector2.zero,Vector2.one,new(4,4),new(-4,-4)),KeeperProfile.Swatches[k]);
                    var button=frame.gameObject.AddComponent<Button>();
                    button.targetGraphic=swatch;
                    var colors=button.colors;
                    colors.highlightedColor=colors.selectedColor=Color.white*1.35f;
                    colors.colorMultiplier=1;
                    button.colors=colors;
                    button.onClick.AddListener(()=>{ draft.Set(row,col); Refresh(); });
                }
            }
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
                return;
            }
            for(int i=0;i<4;i++)
            {
                names[i].text=KeeperProfile.Colors[draft.Get(i)];
                for(int j=0;j<6;j++) rims[i,j].color=draft.Get(i)==j?Bone:Slate;
            }
            portrait.Dress(draft);
        }

        void Update()
        {
            var key=Keyboard.current;
            if(key==null) return;
            if(key.escapeKey.wasPressedThisFrame) Back();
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
                draft=saved;
            }
            KeeperProfile.Commit(draft);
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
