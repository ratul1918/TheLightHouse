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
        float ignoreCloseUntil;
        RectTransform strike;
        RectTransform ledgerRule;
        Text ledgerHint;
        RectTransform paperFrame;
        Vector2 paperMin, paperMax, paperOffsetMin, paperOffsetMax;
        Color originalPaper, originalInk, originalTitle;
        Font originalBodyFont;
        Image paper;
        bool closeRequested;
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
            if(IsOpen && Time.unscaledTime >= ignoreCloseUntil) closeRequested = true;
        }
        void Interrupted(){if(IsOpen)Close();}
        void Update(){if(closeRequested){closeRequested=false;if(IsOpen)Close();}}
        public void Show(string title,string body, bool strikeFirstLine = false)
        {
            if(!panel || !titleLabel || !bodyLabel)return;
            SetLedgerAppearance(strikeFirstLine);
            titleLabel.text=title;
            bodyLabel.fontSize=Mathf.Max(bodyLabel.fontSize, minimumBodySize);
            bodyLabel.text=body;
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
            ignoreCloseUntil=Time.unscaledTime+.2f;
            ShowStrike(body, strikeFirstLine);
            player?.LockControls(this, lockLook: true);

            GameEvents.RaiseReadingStateChanged(new(true,settings?settings.readingThreatSpeed:0.35f,settings?settings.readingLampDecayFactor:0.3f));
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
            bodyLabel.font = finalLedger && Resources.Load<Font>("Interface/Cinzel") is { } ledgerFont
                ? ledgerFont : originalBodyFont;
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
                string binding = cancel?.GetBindingDisplayString(group: "Keyboard&Mouse");
                ledgerHint.text = string.IsNullOrEmpty(binding) ? "Close the ledger" : $"[{binding}] Close the ledger";
                ledgerHint.gameObject.SetActive(finalLedger);
            }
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
            if(panel)panel.SetActive(false);
            player?.UnlockControls(this);
            GameEvents.RaiseReadingStateChanged(new(false,1f,1f));
        }
    }
}
