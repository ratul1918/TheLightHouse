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
        bool closeRequested;
        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            interact=inputActions?.FindActionMap("Player")?.FindAction("Interact");
            cancel=inputActions?.FindActionMap("UI")?.FindAction("Cancel");
            if(panel)panel.SetActive(false);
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
                image.color = bodyLabel.color;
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
