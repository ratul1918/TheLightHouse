using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    internal sealed class KeeperAccount : MonoBehaviour
    {
        [SerializeField,Min(.05f)] float fadeTime=.3f;
        static readonly Color Paper=new Color32(243,232,207,255);
        static readonly Color Muted=new Color32(168,188,186,255);
        const int Width=632;
        RectTransform form;
        Text title,subtitle,status,confirmLabel,userLabel,passwordLabel;
        Button login,register,change,guest,back,logout;
        Toggle reveal;
        CanvasGroup group;
        InputField user,password,confirmation;
        MainMenu owner;
        internal bool Creating {get;private set;}
        internal bool Matches => confirmation.text==password.text;

        static RectTransform Place(Transform t,float x,float y,float width,float height)
        {
            var r=(RectTransform)t;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
            r.sizeDelta=new(width,height);
            r.anchoredPosition=new(x,-y);
            return r;
        }

        RectTransform Box(string id,float x,float y,float w,float h) =>
            Place(Rect(form,id,Vector2.up,Vector2.up),x,y,w,h);

        internal void Build(MainMenu menu,InputField username,InputField secret,Text feedback)
        {
            owner=menu;
            user=username;
            password=secret;
            status=feedback;
            var frame=(RectTransform)transform;
            frame.anchorMin=Vector2.zero;
            frame.anchorMax=Vector2.one;
            frame.offsetMin=frame.offsetMax=Vector2.zero;
            GetComponent<Image>().color=Color.clear;
            form=Rect(frame,"Station register",new(.072f,.5f),new(.072f,.5f),new(0,-475),new(Width,475));
            group=form.gameObject.AddComponent<CanvasGroup>();
            for(int i=frame.childCount-1;i>=0;i--)
            {
                var child=frame.GetChild(i);
                if(child!=form) child.SetParent(form,false);
            }
            gameObject.AddComponent<AccountAtmosphere>().Build(frame);
            title=form.Find("ACCOUNT Text").GetComponent<Text>();
            userLabel=form.Find("Username Text").GetComponent<Text>();
            passwordLabel=form.Find("Password Text").GetComponent<Text>();
            reveal=form.Find("Show password").GetComponent<Toggle>();
            Place(reveal.targetGraphic.transform,4,6,22,22);
            var show=reveal.GetComponentInChildren<Text>(true);
            Place(show.transform,37,0,201,35);
            show.fontSize=21;
            show.color=Muted;
            confirmation=Instantiate(password,form);
            confirmation.name="Confirm password field";
            confirmLabel=Instantiate(passwordLabel,form);
            confirmLabel.name="Confirm password label";
            var station=Label(Box("Station",74,6,555,50),"H A R R O W   R O C K     /     S T A T I O N   0 6",20,Brass);
            title.font=Resources.Load<ChartTypefaces>("Charts/typefaces").heading;
            title.fontSize=79;
            title.alignment=TextAnchor.MiddleLeft;
            title.color=Paper;
            Place(title.transform,-4,65,Width+60,112);
            subtitle=Label(Box("Instruction",0,175,Width+48,49),"",25,Muted);
            for(int i=0;i<4;i++)
            {
                var ray=Box("Bearing",29,i%2==0?1:10,2,i%2==0?60:42);
                ray.pivot=Vector2.one*.5f;
                ray.anchoredPosition=new(30,-31);
                ray.localRotation=Quaternion.Euler(0,0,45*i);
                Plate(ray,Brass);
            }
            var needle=Box("North",23,24,14,14);
            needle.pivot=Vector2.one*.5f;
            needle.anchoredPosition=new(30,-31);
            needle.localRotation=Quaternion.Euler(0,0,45);
            Plate(needle,new Color32(181,61,43,255));
            Plate(Box("Rule",0,239,Width,1),new Color32(203,173,115,140));
            Plate(Box("Index",0,237,82,4),Brass);
            SetupField(user,userLabel,"USERNAME",266);
            SetupField(password,passwordLabel,"PASSWORD",398);
            SetupField(confirmation,confirmLabel,"CONFIRM PASSWORD",530);
            Place(reveal.transform,418,396,214,35);
            status.font=station.font;
            status.fontSize=22;
            status.supportRichText=false;
            status.alignment=TextAnchor.MiddleLeft;
            login=Style("SIGN IN","S I G N   I N",true);
            register=Style("REGISTER","C R E A T E   A C C O U N T",true);
            guest=Style("PLAY OFFLINE","Offline guest");
            back=Style("BACK","Back");
            logout=Style("SIGN OUT","Sign out");
            change=Action(Box("Switch account mode",0,0,Width,56),"",Switch,24);
            change.GetComponentInChildren<Text>(true).color=Brass;
            Fit();
        }

        void SetupField(InputField input,Text caption,string label,int y)
        {
            caption.text=label;
            caption.fontSize=22;
            caption.color=Paper;
            Place(caption.transform,0,y,400,34);
            Place(input.transform,0,y+42,Width,68);
            input.characterLimit=input==user?64:128;
            input.textComponent.fontSize=27;
            input.textComponent.color=Paper;
            input.textComponent.supportRichText=false;
            input.customCaretColor=true;
            input.caretColor=Brass;
            input.caretWidth=2;
            Place(input.textComponent.transform,22,0,Width-44,68);
            input.image.color=Color.white;
            var c=input.colors;
            c.normalColor=new Color32(21,36,42,238);
            c.selectedColor=c.highlightedColor=new Color32(40,58,62,255);
            input.colors=c;
            Plate(Rect(input.transform,"Waterline",Vector2.zero,Vector2.right,default,new(0,2)),new Color32(192,161,107,190));
        }

        Button Style(string id,string label,bool primary=false)
        {
            var button=form.Find(id).GetComponent<Button>();
            button.image.color=Color.white;
            var c=button.colors;
            c.normalColor=primary?Brass:new Color32(16,30,36,188);
            c.selectedColor=c.highlightedColor=primary?Paper:new Color32(54,73,77,255);
            button.colors=c;
            var text=button.GetComponentInChildren<Text>(true);
            text.text=label;
            text.fontSize=primary?25:22;
            text.color=primary?Midnight:Paper;
            text.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;
            text.rectTransform.anchorMin=Vector2.zero;
            text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;
            return button;
        }

        void Switch()
        {
            if(!owner.AccountBusy) Present(!Creating,false);
        }

        internal void ClearSecrets()
        {
            password.text=confirmation.text="";
            reveal.isOn=false;
            Reveal(false);
        }

        internal void Reveal(bool visible)
        {
            foreach(var field in new[]{password,confirmation})
            {
                field.contentType=visible?InputField.ContentType.Standard:InputField.ContentType.Password;
                field.ForceLabelUpdate();
            }
        }

        internal void Present(bool create,bool signedIn)
        {
            Creating=create;
            ClearSecrets();
            title.text=create?"New Keeper":signedIn?"On Watch":"Keeper’s Log";
            subtitle.text=create?"Choose a username and a password.":signedIn?"Your watch is recorded in the station log.":"Sign in to resume your watch.";
            userLabel.text=create?"CHOOSE USERNAME":"USERNAME";
            userLabel.gameObject.SetActive(!signedIn);
            passwordLabel.gameObject.SetActive(!signedIn);
            user.gameObject.SetActive(!signedIn);
            password.gameObject.SetActive(!signedIn);
            reveal.gameObject.SetActive(!signedIn);
            confirmLabel.gameObject.SetActive(create);
            confirmation.gameObject.SetActive(create);
            login.gameObject.SetActive(!create && !signedIn);
            register.gameObject.SetActive(create);
            change.gameObject.SetActive(!signedIn);
            change.GetComponentInChildren<Text>(true).text=create?"Already registered?   Sign in":"New to Harrow Rock?   Create account";
            logout.gameObject.SetActive(signedIn);
            back.gameObject.SetActive(KeeperProfile.Ready);
            int y=signedIn?262:create?648:516;
            Place(status.transform,0,y,Width,66);
            Place((signedIn?logout:create?register:login).transform,0,y+75,Width,76);
            Place(change.transform,0,y+168,Width,60);
            int bottom=y+(signedIn?172:245);
            Place(guest.transform,0,bottom,KeeperProfile.Ready?307:Width,56);
            Place(back.transform,325,bottom,307,56);
            status.color=create?Brass:Muted;
            status.text=create?"At least 8 characters. Maximum 72 UTF-8 bytes.":signedIn?"Signed in as "+KeeperProfile.Account:"";
            group.alpha=GameSettingsManager.Instance?.CurrentOptions.motionSicknessReduction==true?1:0;
            if(EventSystem.current) EventSystem.current.SetSelectedGameObject(signedIn?back.gameObject:user.gameObject);
        }

        void Fit()
        {
            if(!form) return;
            var size=((RectTransform)transform).rect.size;
            form.localScale=Vector3.one*Mathf.Min(1,Mathf.Min(size.y/1000,size.x/1240));
        }
        void OnRectTransformDimensionsChange()=>Fit();

        void Update()
        {
            if(!group)return;
            group.alpha=Mathf.MoveTowards(group.alpha,1,Time.unscaledDeltaTime/fadeTime);
            var keys=Keyboard.current;
            if(keys==null || owner.AccountBusy || !EventSystem.current || !user.gameObject.activeSelf)return;
            var selected=EventSystem.current.currentSelectedGameObject;
            if(selected!=user.gameObject && selected!=password.gameObject && selected!=confirmation.gameObject)return;
            if(keys.tabKey.wasPressedThisFrame)
            {
                int index=selected==user.gameObject?0:selected==password.gameObject?1:2;
                int count=Creating?3:2;
                index=(index+(keys.shiftKey.isPressed?-1:1)+count)%count;
                (index==0?user:index==1?password:confirmation).Select();
            }
            if(keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
            {
                if(Creating) owner.Register(); else owner.Login();
            }
        }
    }
}
