using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class LoadingScreenUI : MonoBehaviour
    {
        internal bool IsVisible => panel && panel.activeInHierarchy;
        internal bool FullyCovered => IsVisible && canvasGroup && canvasGroup.alpha >= 1f;
        public static LoadingScreenUI Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text tipText;
        [SerializeField] private Image progressBar;
        [SerializeField, Min(.1f)] private float fadeSeconds = .5f;
        [SerializeField, Min(.02f)] private float maximumFadeStep = .10f;

        internal string ChapterDestination { get; private set; }
        [SerializeField, Min(.1f)] float chapterFade = .42f;
        GameObject chapter;
        Text previous, heading, bridge, direction, entry;
        internal bool HasEntry => entry && entry.text.Length > 0;
        Coroutine fade;
        RectTransform progressFill;

        public static LoadingScreenUI EnsureInstance()
        {
            if (Instance) return Instance;
            var root = new GameObject("Campaign loading", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 250;
            var scale = root.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920f,1080f);
            scale.matchWidthOrHeight = .5f;
            return root.AddComponent<LoadingScreenUI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (!panel) BuildOverlay();
            if (panel) panel.SetActive(false);
            if (canvasGroup) canvasGroup.alpha = 0f;
        }

        public void Show(string status, bool showProgress)
        {
            if (!panel) return;
            if (fade != null) StopCoroutine(fade);
            fade = null;
            ChapterDestination = null;
            if (chapter) chapter.SetActive(false);
            panel.SetActive(true);
            if (tipText) tipText.text = status;
            if (progressBar) progressBar.transform.parent.gameObject.SetActive(showProgress);
            UpdateProgress(0f);
            if (canvasGroup) canvasGroup.alpha = 1f;
        }

        internal IEnumerator FadeToChapter(string scene)
        {
            Show("", false);
            ChapterDestination = scene;
            if (!chapter)
            {
                var root = new GameObject("Change of watch", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(panel.transform,false);
                Place(root, Vector2.zero, Vector2.one);
                chapter = root.gameObject;
                Color brass = new Color32(211,176,109,255);
                previous = Line(root, .666f, 23, brass);
                heading = Line(root, .567f, 58, new Color32(246,239,218,255));
                Surface("West",root,new(.32f,.499f),new(.485f,.501f),brass);
                Surface("East",root,new(.515f,.499f),new(.68f,.501f),brass);
                var mark = Surface("Bearing",root,new(.5f,.5f),new(.5f,.5f),brass).rectTransform;
                mark.sizeDelta = new Vector2(12,12);
                mark.localRotation = Quaternion.Euler(0,0,45);
                bridge = Line(root, .432f, 34, new Color32(214,220,220,255));
                direction = Line(root, .353f, 30, brass);
                entry = Line(root, .205f, 31, new Color32(178,190,192,255));
                Place(entry.rectTransform, new(.14f,.12f), new(.86f,.27f));
                previous.font = ChartTypefaces.Display;
                entry.font = ChartTypefaces.Hand;
            }
            chapter.SetActive(true);
            // Written up as the act closes: time, sightings, and what was left behind.
            entry.text = WatchLog.Current ? WatchLog.Current.Page(scene[3] - '1') : "";
            (previous.text, heading.text, bridge.text, direction.text) = scene switch
            {
                "Act2" => ("FIRST LIGHT   /   COMPLETE", "II   ·   NIGHT WATCH",
                    "The lamp is burning. The island falls quiet.", "Follow the spiral down to the locker beside the generator."),
                "Act3" => ("NIGHT WATCH   /   COMPLETE", "III   ·   THE STORM",
                    "The knocking stops. A storm closes over Harrow Rock.", "Stay upstairs. Find the hand crank beside the lamp."),
                "Act4" => ("THE STORM   /   COMPLETE", "IV   ·   THE KEEPER’S TRAIL",
                    "The beam holds. Crane’s logbook may explain why.", "Find the Marguerite page in the keeper’s room."),
                _ => ("THE KEEPER’S TRAIL   /   COMPLETE", "V   ·   UNTIL DAWN",
                    "Water is rising below the tower.", "Take the spiral down and leave through the front door into the courtyard.")
            };
            if (!canvasGroup) yield break;
            for (float elapsed = 0; elapsed < chapterFade; elapsed += Mathf.Min(Time.unscaledDeltaTime, maximumFadeStep))
            {
                canvasGroup.alpha = Mathf.SmoothStep(0,1,elapsed / chapterFade);
                yield return null;
            }
            canvasGroup.alpha = 1;
        }

        Text Line(Transform parent, float y, int size, Color color)
        {
            var label = Instantiate(tipText, parent, false);
            Place(label.rectTransform,new(.04f,y-.046f),new(.96f,y+.046f));
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.fontSize = label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 16;
            label.resizeTextForBestFit = true;
            return label;
        }

        public void UpdateProgress(float progress)
        {
            if (progressBar) progressBar.fillAmount = Mathf.Clamp01(progress);
            if (progressFill)
                progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress),1f);
        }

        public void Hide()
        {
            if (!panel || !panel.activeSelf || fade != null) return;
            fade = StartCoroutine(FadeOutRoutine());
        }

        void BuildOverlay()
        {
            panel = Surface("Loading overlay", transform, Vector2.zero, Vector2.one, new Color32(0x0B,0x11,0x17,0xFF)).gameObject;
            canvasGroup = panel.AddComponent<CanvasGroup>();
            tipText = new GameObject("Loading status", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            tipText.transform.SetParent(panel.transform,false);
            Place(tipText.rectTransform, new(.12f,.49f),new(.88f,.58f));
            tipText.font = ChartTypefaces.Serif;
            tipText.color = new Color32(0xD8,0xD4,0xC9,0xFF);
            tipText.fontSize = 34;
            tipText.alignment = TextAnchor.MiddleCenter;
            tipText.raycastTarget = false;
            var track = Surface("Scene load progress",panel.transform,new(.37f,.45f),new(.63f,.455f),new Color32(0x26,0x34,0x3D,0xFF));
            progressBar = Surface("Progress",track.transform,Vector2.zero,Vector2.one,new Color32(0xB6,0x9A,0x65,0xFF));
            progressFill = progressBar.rectTransform;
        }

        static Image Surface(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var image = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);
            Place(image.rectTransform,min,max);
            image.color = color;
            return image;
        }

        static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private IEnumerator FadeOutRoutine()
        {
            // Scene activation can exhaust the release delay before the first
            // camera pass. Keep that pass behind the fully opaque panel.
            if (FullyCovered) yield return null;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, maximumFadeStep);
                if (canvasGroup) canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeSeconds);
                yield return null;
            }
            if (canvasGroup) canvasGroup.alpha = 0f;
            if (panel) panel.SetActive(false);
            ChapterDestination = null;
            fade = null;
        }
    }
}
