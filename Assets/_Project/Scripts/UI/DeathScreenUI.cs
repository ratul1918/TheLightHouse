using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class DeathScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text quoteText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SaveLoadUI saveLoad;

        [SerializeField, Min(.2f)] float lampSeconds = .8f, waterSeconds = 2.6f;
        RawImage water;
        Image dark;
        CanvasGroup words;
        Text heading;
        static Texture2D depth;

        static string Epitaph(PlayerHealthState.Fate fate, string act) => fate switch
        {
            PlayerHealthState.Fate.Crane => act is "Act4" or "Act5"
                ? "He held on to his son as long as he could."
                : "The keeper heard you. He always hears the stairs.",
            PlayerHealthState.Fate.Drowned => "They only wanted someone to share the cold.",
            PlayerHealthState.Fate.Sea => "The light failed, and the sea came through the door.",
            PlayerHealthState.Fate.Blood => "You left a red trail in the dark. The tide washed it away.",
            _ => "The watch ended before the dawn."
        };

        public static DeathScreenUI EnsureInstance()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var existing in FindObjectsByType<DeathScreenUI>(FindObjectsInactive.Include))
                if (existing.gameObject.scene == scene) return existing;
            Canvas canvas = null;
            foreach (var candidate in FindObjectsByType<Canvas>())
            {
                if (candidate.gameObject.scene != scene || !candidate.isRootCanvas ||
                    candidate.renderMode == RenderMode.WorldSpace) continue;
                canvas ??= candidate;
                if (candidate.GetComponent<PauseMenu>())
                {
                    canvas = candidate;
                    break;
                }
            }
            if (!canvas) return null;
            var go = new GameObject("Death Screen UI", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            return go.AddComponent<DeathScreenUI>();
        }

        private void Awake()
        {
            GameEvents.PlayerRespawned += Dismiss;
            if (!panel) BuildDefaultUI();
            if (panel) panel.SetActive(false);
            if (canvasGroup) canvasGroup.alpha = 0f;

            if (retryButton) retryButton.onClick.AddListener(OnRetry);
            if (loadButton) loadButton.onClick.AddListener(OnLoad);
            if (mainMenuButton) mainMenuButton.onClick.AddListener(OnMainMenu);
        }

        private void OnDestroy() => GameEvents.PlayerRespawned -= Dismiss;

        private void Dismiss()
        {
            if (!panel || !panel.activeSelf) return;
            StopAllCoroutines();
            panel.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void BuildDefaultUI()
        {
            var rect = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            panel = gameObject;
            canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

            dark = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            dark.color = Color.clear;
            water = DeviceSkin.Rect(transform, "Water", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            water.texture = Depth();
            water.raycastTarget = false;
            var page = DeviceSkin.Rect(transform, "Words", Vector2.zero, Vector2.one);
            words = page.gameObject.AddComponent<CanvasGroup>();

            heading = Label(page, "Heading", Resources.Load<ChartTypefaces>("Charts/typefaces")?.heading, 60, new(.1f, .62f), new(.9f, .74f));
            heading.text = "The light goes out";
            quoteText = Label(page, "QuoteText", Resources.Load<ChartTypefaces>("Interface/KeeperHand")?.heading, 34, new(.16f, .5f), new(.84f, .61f));
            quoteText.color = new Color32(190, 201, 202, 255);

            retryButton = CreateButton("RetryButton", "Return to the last light", new Vector2(0.37f, 0.33f), new Vector2(0.63f, 0.395f));
            mainMenuButton = CreateButton("MainMenuButton", "Leave the island", new Vector2(0.37f, 0.245f), new Vector2(0.63f, 0.31f));
        }

        // The same six lines the server knows. Only the number is ever sent.
        static readonly string[] LastWords = { "Do not trust the quiet.", "Keep the lamp lit.", "He hears the stairs.",
            "They move when you look away.", "I should have hidden.", "Tell them I held the light." };
        RectTransform farewell;
        Text farewellCaption;

        void OfferWords()
        {
            if (farewell) Destroy(farewell.gameObject);
            farewell = null;
            var reporter = FindAnyObjectByType<TelemetryReporter>();
            if (!words || !reporter || !reporter.CanLeaveWords || gameObject.scene.name is "Act1" or "Act2") return;
            farewell = DeviceSkin.Rect(words.transform, "Last words", new(.2f, .05f), new(.8f, .22f));
            farewellCaption = Label(farewell, "Caption", ChartTypefaces.Serif, 22, new(0, .76f), Vector2.one);
            farewellCaption.text = "Leave a last word for the other keepers on watch";
            farewellCaption.color = new Color32(190, 201, 202, 255);
            for (int i = 0; i < LastWords.Length; i++)
            {
                int phrase = i;
                float x = i % 3 / 3f, y = .38f - i / 3 * .37f;
                var button = CreateButton("Words " + i, LastWords[i], Vector2.zero, Vector2.one);
                var area = (RectTransform)button.transform;
                area.SetParent(farewell, false);
                area.anchorMin = new(x + .006f, y);
                area.anchorMax = new(x + .327f, y + .32f);
                button.GetComponentInChildren<Text>().fontSize = 19;
                button.onClick.AddListener(() =>
                {
                    bool sent = reporter && reporter.LeaveWords(phrase);
                    foreach (var other in farewell.GetComponentsInChildren<Button>()) other.gameObject.SetActive(false);
                    farewellCaption.text = sent ? "“" + LastWords[phrase] + "”   Someone out there will hear it." : "The line is dead.";
                    if (retryButton) UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(retryButton.gameObject);
                });
            }
        }

        private Button CreateButton(string name, string label, Vector2 min, Vector2 max)
        {
            var btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(words.transform, false);
            var rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var img = btnObj.GetComponent<Image>();
            img.color = Color.white;
            var button = btnObj.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color32(18, 28, 35, 150);
            colors.highlightedColor = colors.selectedColor = new Color32(134, 105, 62, 200);
            colors.pressedColor = new Color32(96, 74, 42, 230);
            button.colors = colors;

            var txtObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = txtRect.offsetMax = Vector2.zero;
            var txt = txtObj.GetComponent<Text>();
            txt.font = Resources.Load<ChartTypefaces>("Interface/EntrySerif")?.heading ?? Resources.Load<Font>("Interface/Inter");
            txt.fontSize = 28;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = KeeperBanner.Ivory;
            txt.text = label;

            return btnObj.GetComponent<Button>();
        }

        public void ShowDeath()
        {
            if (!panel) return;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            if (quoteText)
            {
                var health = FindAnyObjectByType<PlayerHealthState>();
                quoteText.text = IslandChart.ServiceInterrupted || MiniGameScreen.IsOpen
                    ? "Your hands were still on the work."
                    : Epitaph(health ? health.Ending : default, gameObject.scene.name);
            }

            OfferWords();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            StopAllCoroutines();
            StartCoroutine(FadeInRoutine());
        }

        /// <summary>The lamp gutters, the sea closes over the view, then the words arrive.</summary>
        private IEnumerator FadeInRoutine()
        {
            if (canvasGroup) canvasGroup.alpha = 1f;
            var options = GameSettingsManager.Instance?.CurrentOptions;
            bool calm = options != null && (options.reducedStorm || options.motionSicknessReduction);
            if (dark && water && words)
            {
                words.alpha = 0;
                words.interactable = words.blocksRaycasts = false;
                water.color = Color.clear;
                for (float t = 0; t < lampSeconds; t += Time.unscaledDeltaTime)
                {
                    float fall = t / lampSeconds;
                    float gutter = calm ? 0 : .22f * Mathf.PerlinNoise(t * 9, 3) * (1 - fall);
                    dark.color = new Color(.008f, .014f, .02f, Mathf.Clamp01(Mathf.SmoothStep(0, .72f, fall) + gutter));
                    yield return null;
                }
                water.color = Color.white;
                bool ready = false;
                for (float t = 0; t < waterSeconds; t += Time.unscaledDeltaTime)
                {
                    float rise = Mathf.SmoothStep(0, 1, t / waterSeconds);
                    float swell = calm ? 0 : Mathf.Sin(t * 2.1f) * .012f * (1 - rise);
                    water.rectTransform.anchorMax = new Vector2(1, Mathf.Max(.01f, rise * 1.5f + swell));
                    dark.color = new Color(.008f, .014f, .02f, Mathf.Lerp(.72f, .9f, rise));
                    words.alpha = Mathf.Clamp01((t - waterSeconds * .45f) / (waterSeconds * .4f));
                    if (!ready && words.alpha > .4f) Ready(ready = true);
                    yield return null;
                }
                water.rectTransform.anchorMax = new Vector2(1, 1.5f);
                words.alpha = 1;
            }
            Ready(true);
        }

        void Ready(bool value)
        {
            if (!words) return;
            words.interactable = words.blocksRaycasts = value;
            if (value && retryButton && UnityEngine.EventSystems.EventSystem.current is { } events && !events.currentSelectedGameObject)
                events.SetSelectedGameObject(retryButton.gameObject);
        }

        static Text Label(Transform parent, string name, Font font, int size, Vector2 min, Vector2 max)
        {
            var label = DeviceSkin.Rect(parent, name, min, max).gameObject.AddComponent<Text>();
            label.font = font ? font : Resources.Load<Font>("Interface/Inter");
            label.alignment = TextAnchor.MiddleCenter;
            label.color = KeeperBanner.Ivory;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 20;
            label.resizeTextMaxSize = label.fontSize = size;
            label.raycastTarget = false;
            return label;
        }

        static Texture2D Depth()
        {
            if (depth) return depth;
            const int width = 256, height = 128;
            depth = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Rising water", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width, v = y / (height - 1f);
                float crest = .9f + .035f * Mathf.Sin(u * 11 + 1) + .025f * Mathf.Sin(u * 29);
                float body = Mathf.Clamp01((crest - v) * 14);
                float edge = Mathf.Exp(-Mathf.Abs(crest - v) * 60) * .3f;
                pixels[y * width + x] = new Color(.014f + edge * .55f, .05f + v * .035f + edge * .7f, .062f + v * .045f + edge * .72f, body * Mathf.Lerp(.96f, .8f, v));
            }
            depth.SetPixels(pixels);
            depth.Apply(false, true);
            return depth;
        }

        private void OnRetry()
        {
            Time.timeScale = 1f;
            Dismiss();
            if (FindAnyObjectByType<ActFlowController>()?.TryRetryCheckpoint() == true) return;
            var health = FindAnyObjectByType<PlayerHealthState>();
            if (health)
            {
                health.Respawn();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void OnLoad()
        {
            if (saveLoad)
            {
                saveLoad.Open(false);
            }
        }

        private void OnMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
