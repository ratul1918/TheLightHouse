using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class LogbookReaderUI : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Text titleLabel;
        [SerializeField] Text bodyLabel;
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] FirstPersonController player;
        [SerializeField] PlayerHealthState health;
        [SerializeField] Interactor interactor;
        [SerializeField] ActFourSettings settings;
        [SerializeField, Min(1)] int minimumBodySize = 28;
        InputAction interact, cancel;
        int openedFrame;
        RectTransform strike;
        RectTransform ledgerRule;
        Text ledgerHint;
        RectTransform paperFrame;
        Vector2 paperMin, paperMax, paperOffsetMin, paperOffsetMax;
        Color originalPaper, originalInk, originalTitle;
        Font originalBodyFont, ledgerFont;
        Image paper;
        bool closeRequested, ledger;
        string originalText, closeHint;
        readonly System.Collections.Generic.List<int> starts = new();
        int page;
        Vector2 lastArea;
        float lastScale;
        internal static float ReadingScale => Mathf.Clamp(GameSettingsManager.Instance?.CurrentOptions?.subtitleSize ?? 1f,1f,2f);
        internal static int CloseFrame { get; private set; } = -1;
        static LogbookReaderUI reader;
        internal static bool Reading => reader && reader.IsOpen;
        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            interact=inputActions?.FindActionMap("Player")?.FindAction("Interact");
            cancel=inputActions?.FindActionMap("UI")?.FindAction("Cancel");
            if (panel)
            {
                paper = panel.GetComponent<Image>();
                if (paper) originalPaper = paper.color;
                paperFrame = panel.GetComponent<RectTransform>();
                if (paperFrame)
                {
                    paperMin = paperFrame.anchorMin;
                    paperMax = paperFrame.anchorMax;
                    paperOffsetMin = paperFrame.offsetMin;
                    paperOffsetMax = paperFrame.offsetMax;
                }
                if (bodyLabel) { originalInk = bodyLabel.color; originalBodyFont = bodyLabel.font; }
                if (titleLabel) originalTitle = titleLabel.color;
                panel.SetActive(false);
            }
        }
        void OnEnable()
        {
            if(interact != null){interact.started += RequestClose;interact.Enable();}
            if(cancel != null){cancel.started += RequestClose;cancel.Enable();}
            GameEvents.PlayerDeath += Interrupted;
        }
        void OnDisable()
        {
            if(interact != null)interact.started -= RequestClose;
            if(cancel != null)cancel.started -= RequestClose;
            GameEvents.PlayerDeath -= Interrupted;
            Interrupted();
        }
        void RequestClose(InputAction.CallbackContext _)
        {
            // Reject the opening edge only. A short, fresh press can arrive long
            // before 200 ms on a restored page, especially at high frame rates.
            if (IsOpen && Time.frameCount != openedFrame) closeRequested = true;
        }
        void Interrupted(){if(IsOpen)Close();}
        void Update()
        {
            // Match PauseMenu's Escape handling even when another UI map owns Cancel.
            bool escape=Keyboard.current?.escapeKey.wasPressedThisFrame==true;
            if (!closeRequested && !escape)
            {
                if (!IsOpen || !paperFrame) return;
                if (paperFrame.parent is RectTransform area &&
                    (lastArea!=area.rect.size || !Mathf.Approximately(lastScale,ReadingScale)))
                    FitPaper(ledger);
                if (Keyboard.current?.tKey.wasPressedThisFrame == true || Gamepad.current?.buttonWest.wasPressedThisFrame == true)
                {
                    plain = !plain;
                    FitPaper(ledger);
                }
                if (starts.Count>1)
                {
                    if (Keyboard.current?.pageDownKey.wasPressedThisFrame == true || Gamepad.current?.rightShoulder.wasPressedThisFrame == true) Turn(page+1);
                    else if (Keyboard.current?.pageUpKey.wasPressedThisFrame == true || Gamepad.current?.leftShoulder.wasPressedThisFrame == true) Turn(page-1);
                }
                return;
            }
            closeRequested=false;
            if (!IsOpen || Time.frameCount == openedFrame) return;
            Close();
        }
        public void Show(string title,string body, bool strikeFirstLine = false)
        {
            if(!panel || !titleLabel || !bodyLabel)return;
            SetLedgerAppearance(strikeFirstLine);
            titleLabel.text=title;
            bodyLabel.fontSize=Mathf.Max(bodyLabel.fontSize, minimumBodySize);
            bodyLabel.text=body;
            panel.transform.SetAsLastSibling();
            bool alreadyReading = IsOpen;
            openedFrame = Time.frameCount;
            closeRequested = false;
            reader=this;
            panel.SetActive(true);
            originalText=body??string.Empty;
            ledger=strikeFirstLine;
            page=0;
            FitPaper(ledger);
            if (alreadyReading) return;
            player?.LockControls(this, lockLook: true);

            GameEvents.RaiseReadingStateChanged(new(true,settings?settings.readingThreatSpeed:0.35f,settings?settings.readingLampDecayFactor:0.3f));
        }
        void Start()
        {
            // Act IV reads the wreck page before the ledger. Build the shared
            // paper and heading once under the scene cover, without opening it.
            if(gameObject.scene.name=="Act4") PrepareLedger();
        }

        internal void PrepareLedger()
        {
            if (!panel || !bodyLabel || !titleLabel || IsOpen) return;
            SetLedgerAppearance(true);
            PreparePaper();
            // A restored photograph can open the final ledger before any other
            // page has populated the dynamic font atlas. Use the real UI scale.
            if(paperFrame && paperFrame.parent is RectTransform area && area.rect.height>0)
            {
                float u=Mathf.Min(area.rect.width/1280f,area.rect.height/720f);
                const string ink="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,!?—’:- ";
                void Prime(Font font,Text label,float size,FontStyle style)
                {
                    if(!font || !label || !font.dynamic || u<=0)return;
                    int pixels=Mathf.RoundToInt(Mathf.RoundToInt(u*size)*label.pixelsPerUnit);
                    if(pixels>0)font.RequestCharactersInTexture(ink,pixels,style);
                }
                Prime(serif,bodyLabel,28*ReadingScale,bodyLabel.fontStyle);
                Prime(ledgerFont,titleLabel,29,FontStyle.Normal);
                Prime(originalBodyFont,ledgerHint,17,ledgerHint.fontStyle);
            }
            ShowStrike("Daniel Hale", true);
            ShowStrike(null, false);
            SetLedgerAppearance(false);
        }

        void SetLedgerAppearance(bool finalLedger)
        {
            if (paper) paper.color = finalLedger ? new Color32(206, 181, 133, 252) : originalPaper;
            if (paperFrame)
            {
                paperFrame.anchorMin = finalLedger ? new(.13f, .21f) : paperMin;
                paperFrame.anchorMax = finalLedger ? new(.72f, .79f) : paperMax;
                paperFrame.offsetMin = finalLedger ? Vector2.zero : paperOffsetMin;
                paperFrame.offsetMax = finalLedger ? Vector2.zero : paperOffsetMax;
            }
            bodyLabel.color = finalLedger ? new Color32(57, 43, 32, 255) : originalInk;
            titleLabel.color = finalLedger ? new Color32(72, 42, 29, 255) : originalTitle;
            if (finalLedger && !ledgerFont) ledgerFont = Resources.Load<ChartTypefaces>("Charts/typefaces")?.heading;
            bodyLabel.font = finalLedger && ledgerFont ? ledgerFont : originalBodyFont;
            if (finalLedger && !ledgerRule)
            {
                var line = new GameObject("Ruling under ledger header", typeof(RectTransform), typeof(Image));
                ledgerRule = (RectTransform)line.transform;
                ledgerRule.SetParent(panel.transform, false);
                ledgerRule.anchorMin = new(.08f, .77f);
                ledgerRule.anchorMax = new(.92f, .77f);
                ledgerRule.offsetMin = Vector2.zero;
                ledgerRule.offsetMax = new(0, 2);
                var image = line.GetComponent<Image>();
                image.color = new Color32(130, 78, 55, 255);
                image.raycastTarget = false;

                ledgerHint = new GameObject("Ledger close hint", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                ledgerHint.transform.SetParent(panel.transform, false);
                ledgerHint.rectTransform.anchorMin = new(.07f, .07f);
                ledgerHint.rectTransform.anchorMax = new(.93f, .15f);
                ledgerHint.rectTransform.offsetMin = ledgerHint.rectTransform.offsetMax = Vector2.zero;
                ledgerHint.font = originalBodyFont;
                ledgerHint.fontSize = 23;
                ledgerHint.color = new Color32(91, 61, 41, 255);
                ledgerHint.alignment = TextAnchor.MiddleRight;
                ledgerHint.raycastTarget = false;
            }
            if (ledgerRule) ledgerRule.gameObject.SetActive(finalLedger);
            if (ledgerHint)
            {
                string binding = Controls.Label(cancel);
                ledgerHint.text = string.IsNullOrEmpty(binding) ? "Close the ledger" : $"[{binding}] Close the ledger";
                ledgerHint.gameObject.SetActive(finalLedger);
            }
        }

        RawImage fibres;
        Texture2D grain;
        Font serif;
        InkDrift drift;
        bool plain;

        /// <summary>Crane's hand is steady in his early pages and fails in the last ones.</summary>
        float Unsteady => plain || GameSettingsManager.Instance?.CurrentOptions?.highContrastHud == true ? 0 :
            titleLabel.text.Contains("final entry", System.StringComparison.OrdinalIgnoreCase) ? 1f :
            ledger ? .12f : gameObject.scene.name switch { "Act4" => .5f, "Act5" => .8f, _ => .16f };
        void OnDestroy()
        {
            if(grain) Destroy(grain);
        }

        // Prepare the stock and typeface under the chapter cover. Layout still
        // depends on the active canvas size and the actual text when opened.
        void PreparePaper()
        {
            if (!paperFrame) return;
            if(!serif) serif=Resources.Load<ChartTypefaces>("Interface/KeeperHand")?.heading;
            if(!fibres)
            {
                // A small, repeatable stock texture. No random state shared with gameplay.
                const int n=96;
                var noise=new System.Random(309);
                grain=new Texture2D(n,n,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
                var pixels=new Color32[n*n];
                for(int y=0;y<n;y++)
                {
                    int thread=noise.Next(10);
                    for(int x=0;x<n;x++) pixels[y*n+x]=new Color32(93,54,18,(byte)(thread+noise.Next(24)));
                }
                grain.SetPixels32(pixels);
                grain.Apply(false,true);
                fibres=DeviceSkin.Rect(paperFrame,"Paper fibres",Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();
                fibres.texture=grain;
                fibres.uvRect=new Rect(0,0,6,4);
                fibres.transform.SetAsFirstSibling();
                fibres.raycastTarget=false;
                var fold=DeviceSkin.Rect(fibres.rectTransform,"Binding",Vector2.zero,Vector2.up,new(17,0),new(20,0));
                DeviceSkin.Plate(fold,new Color32(114,63,20,60));
            }
        }

        void FitPaper(bool ledger)
        {
            if (!paperFrame || paperFrame.parent is not RectTransform area) return;
            if(!ledgerRule) SetLedgerAppearance(true);
            PreparePaper();
            bool contrast=GameSettingsManager.Instance?.CurrentOptions?.highContrastHud==true;
            fibres.enabled=!contrast;
            if(paper) paper.color=contrast?Color.white:new Color32(227,209,171,255);
            titleLabel.color=contrast?Color.black:new Color32(87,45,25,255);
            titleLabel.font=ledgerFont ? ledgerFont : originalBodyFont;
            titleLabel.fontStyle=FontStyle.Normal;
            bodyLabel.color=contrast?Color.black:new Color32(30,22,16,255);
            bodyLabel.font=serif ? serif : originalBodyFont;
            if(!drift) drift=bodyLabel.gameObject.AddComponent<InkDrift>();
            drift.Set(Unsteady);
            bodyLabel.horizontalOverflow=HorizontalWrapMode.Wrap;
            bodyLabel.alignment=TextAnchor.UpperLeft;
            ledgerRule.gameObject.SetActive(true);
            ledgerHint.gameObject.SetActive(true);
            var key=Controls.Label(interact);
            var back=Controls.Label(cancel);
            if(string.IsNullOrEmpty(back))back="Esc";
            closeHint=string.IsNullOrEmpty(key) ? $"[{back}] Close" : $"[{back}]  /  [{key}]   Close";
            closeHint=(Controls.Pad ? "[X]" : "[T]")+(plain ? " Handwriting        " : " Plain text        ")+closeHint;
            ledgerHint.color=titleLabel.color;
            var bounds=area.rect.size;
            lastArea=bounds;
            lastScale=ReadingScale;
            if(bounds.x<1 || bounds.y<1)return;
            float u=Mathf.Min(bounds.x/1280f,bounds.y/720f);
            float width=Mathf.Min(bounds.x*.61f,745*u);
            paperFrame.anchorMin=paperFrame.anchorMax=new(.39f,.58f);
            paperFrame.pivot=new(.5f,.5f);
            paperFrame.anchoredPosition=Vector2.zero;
            paperFrame.sizeDelta=new(width,440*u);
            void Region(RectTransform target,float y,float bottom,float top)
            {
                target.anchorMin=new(0,y);
                target.anchorMax=new(1,y);
                target.offsetMin=new(46*u,bottom*u);
                target.offsetMax=new(-42*u,top*u);
            }
            Region(titleLabel.rectTransform,1,-76,-15);
            Region(ledgerRule,1,-80,-78);
            Region(ledgerHint.rectTransform,0,13,48);
            ledgerHint.fontSize=Mathf.RoundToInt(17*u);
            titleLabel.resizeTextForBestFit=true;
            titleLabel.resizeTextMinSize=Mathf.RoundToInt(18*u);
            titleLabel.resizeTextMaxSize=Mathf.RoundToInt(29*u);
            bodyLabel.resizeTextForBestFit=false;
            bodyLabel.fontSize=Mathf.RoundToInt(28*u*lastScale);
            bodyLabel.lineSpacing=1.12f;
            bodyLabel.verticalOverflow=VerticalWrapMode.Overflow;
            // Measure at the final inner width. The inherited panel may still
            // have its previous canvas dimensions when activated after Continue.
            float pixels=bodyLabel.pixelsPerUnit;
            var layout=bodyLabel.GetGenerationSettings(new Vector2((width-90*u),0));
            layout.verticalOverflow=VerticalWrapMode.Overflow;
            layout.generateOutOfBounds=true;
            var generator=bodyLabel.cachedTextGeneratorForLayout;
            generator.Populate(originalText,layout);
            var lines=generator.lines;
            starts.Clear();
            starts.Add(0);
            int first=0;
            float tallest=0;
            for(int i=0;i<lines.Count;i++)
            {
                float h=(lines[first].topY-lines[i].topY+lines[i].height)/pixels;
                if(h>312*u && i>first && lines[i].startCharIdx<originalText.Length)
                {
                    starts.Add(lines[i].startCharIdx);
                    first=i;
                    h=lines[i].height/pixels;
                }
                tallest=Mathf.Max(tallest,h);
            }
            float height=Mathf.Max(255*u,tallest+183*u);
            paperFrame.sizeDelta=new(width,height);
            Region(bodyLabel.rectTransform,1,55-height/u,-99);
            Turn(page);
        }

        void Turn(int index)
        {
            page=Mathf.Clamp(index,0,starts.Count-1);
            int end=page+1<starts.Count?starts[page+1]:originalText.Length;
            bodyLabel.text=originalText.Substring(starts[page],end-starts[page]);
            ledgerHint.text=starts.Count==1 ? closeHint :
                $"PgUp / PgDn    {page+1} of {starts.Count}        {closeHint}";
            ShowStrike(bodyLabel.text,ledger && page==0);
        }

        void ShowStrike(string body, bool show)
        {
            if (!show)
            {
                if (strike) strike.gameObject.SetActive(false);
                return;
            }
            if (!strike)
            {
                var line = new GameObject("Crossed-out keeper", typeof(RectTransform), typeof(Image));
                strike = (RectTransform)line.transform;
                strike.SetParent(bodyLabel.transform, false);
                strike.anchorMin = strike.anchorMax = strike.pivot = new Vector2(0f, 1f);
                var image = line.GetComponent<Image>();
                image.color = new Color32(130, 56, 42, 255);
                image.raycastTarget = false;
            }
            string first = body.Split('\n', 2)[0];
            var generator = bodyLabel.cachedTextGeneratorForLayout;
            var layout = bodyLabel.GetGenerationSettings(Vector2.zero);
            layout.horizontalOverflow = HorizontalWrapMode.Overflow;
            float pixels = bodyLabel.pixelsPerUnit;
            float height = generator.GetPreferredHeight(first, layout) / pixels;
            strike.anchoredPosition = new Vector2(0f, -height * .55f);
            strike.sizeDelta = new Vector2(generator.GetPreferredWidth(first, layout) / pixels,
                Mathf.Max(1f, height * .08f));
            strike.gameObject.SetActive(true);
        }
        public void Close()
        {
            if (!IsOpen) return;
            if(reader==this) reader=null;
            CloseFrame = Time.frameCount;
            closeRequested = false;
            panel.SetActive(false);
            player?.UnlockControls(this);
            GameEvents.RaiseReadingStateChanged(new(false,1f,1f));
        }
    }
}
