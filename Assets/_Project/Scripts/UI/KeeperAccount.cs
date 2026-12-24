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
        Text status,confirmLabel,userLabel,passwordLabel;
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
            form=Rect(frame,"Station register",new(.26f,.5f),new(.26f,.5f),new(-316,-475),new(316,475));
            group=form.gameObject.AddComponent<CanvasGroup>();
            for(int i=frame.childCount-1;i>=0;i--)
            {
                var child=frame.GetChild(i);
                if(child!=form) child.SetParent(form,false);
            }
            gameObject.AddComponent<AccountAtmosphere>().Build(frame);
            var title=form.Find("ACCOUNT Text").GetComponent<Text>();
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
            var serif=Resources.Load<ChartTypefaces>("Interface/EntrySerif").heading;
            Label(Box("Article",0,0,Width,66),"T H E",45,Paper,TextAnchor.MiddleCenter,true);
            title.font=Resources.Load<ChartTypefaces>("Charts/typefaces").heading;
            title.text="L I G H T H O U S E";
            title.fontSize=72;
            title.resizeTextForBestFit=true;
            title.resizeTextMaxSize=72;
            title.resizeTextMinSize=40;
            title.alignment=TextAnchor.MiddleCenter;
            title.color=Paper;
            Place(title.transform,-12,51,Width+24,99);
            for(int i=0;i<2;i++)
                Plate(Box("Horizon",91+i*244,166,206,2),Paper);
            var beacon=Box("Beacon",0,0,12,12);
            beacon.pivot=Vector2.one*.5f;
            beacon.anchoredPosition=new(316,-166);
            beacon.localRotation=Quaternion.Euler(0,0,45);
            Plate(beacon,Brass);
            var motto=Label(Box("Motto",-18,177,Width+36,60),"Keep the light burning. Never answer the singing.",31,Paper,TextAnchor.MiddleCenter);
            motto.font=serif;
            SetupField(user,userLabel,"USERNAME",266);
            SetupField(password,passwordLabel,"PASSWORD",398);
            SetupField(confirmation,confirmLabel,"CONFIRM PASSWORD",530);
            Place(reveal.transform,418,396,214,35);
            status.font=userLabel.font;
            status.fontSize=22;
            status.supportRichText=false;
            status.alignment=TextAnchor.MiddleCenter;
            login=Style("SIGN IN","Sign in",true);
            register=Style("REGISTER","Create account",true);
            guest=Style("PLAY OFFLINE","Play offline");
            back=Style("BACK","Back");
            logout=Style("SIGN OUT","Sign out");
            change=Action(Box("Switch account mode",0,0,Width,56),"",Switch,24);
            change.transform.Find("Top bevel").gameObject.SetActive(false);
            change.transform.Find("Bottom bevel").gameObject.SetActive(false);
            foreach(var button in new[]{login,register,change,guest,back,logout})
            {
                bool primary=button==login || button==register;
                var text=button.GetComponentInChildren<Text>(true);
                text.font=serif;
                text.color=Paper;
                text.fontSize=primary?37:32;
                var colors=button.colors;
                colors.normalColor=primary?new Color32(128,102,74,140):Color.clear;
                colors.highlightedColor=colors.selectedColor=new Color32(155,121,85,180);
                colors.pressedColor=new Color32(75,56,41,210);
                button.colors=colors;
                if(primary)
                {
                    Plate(Rect(button.transform,"Upper rule",Vector2.up,Vector2.one,new(0,-1)),Brass);
                    Plate(Rect(button.transform,"Lower rule",Vector2.zero,Vector2.right,default,new(0,1)),Brass);
                }
            }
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
            c.normalColor=new Color32(8,16,27,171);
            c.selectedColor=c.highlightedColor=new Color32(31,46,63,213);
            input.colors=c;
            Plate(Rect(input.transform,"Waterline",Vector2.zero,Vector2.right,default,new(0,2)),new Color32(192,161,107,190));
        }

        Button Style(string id,string label,bool primary=false)
        {
            var button=form.Find(id).GetComponent<Button>();
            button.image.color=Color.white;
            var text=button.GetComponentInChildren<Text>(true);
            text.text=label;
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
            change.GetComponentInChildren<Text>(true).text=create?"Already registered?   Sign in":"Create account";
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
            form.localScale=Vector3.one*Mathf.Min(size.y/1000,size.x/1330);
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
