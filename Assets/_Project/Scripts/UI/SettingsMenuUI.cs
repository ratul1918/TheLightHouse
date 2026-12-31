using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class SettingsMenuUI : MonoBehaviour
    {
        public enum Tab { Display, Audio, Gameplay, Accessibility, Controls }

        [Header("Panels & Tabs")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject displayTab;
        [SerializeField] private GameObject audioTab;
        [SerializeField] private GameObject gameplayTab;
        [SerializeField] private GameObject accessibilityTab;
        [SerializeField] private GameObject controlsTab;

        [Header("Tab Buttons")]
        [SerializeField] private Button displayTabButton;
        [SerializeField] private Button audioTabButton;
        [SerializeField] private Button gameplayTabButton;
        [SerializeField] private Button accessibilityTabButton;
        [SerializeField] private Button controlsTabButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button resetDefaultsButton;

        [Header("Display Controls")]
        [SerializeField] private Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Toggle vSyncToggle;
        [SerializeField] private Dropdown targetFpsDropdown;
        [SerializeField] private Slider renderScaleSlider;
        [SerializeField] private Text renderScaleValueText;
        [SerializeField] private Dropdown qualityPresetDropdown;
        [SerializeField] private Slider fovSlider;
        [SerializeField] private Text fovValueText;
        [SerializeField] private Slider brightnessSlider;

        [Header("Audio Controls")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider ambienceVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider dialogueVolumeSlider;
        [SerializeField] private Slider footstepsVolumeSlider;
        [SerializeField] private Slider horrorVolumeSlider;
        [SerializeField] private Slider radioVolumeSlider;
        [SerializeField] private Slider uiVolumeSlider;
        [SerializeField] private Toggle nightListeningToggle;

        [Header("Gameplay Controls")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValueText;
        [SerializeField] private Toggle invertYToggle;
        [SerializeField] private Toggle cameraBobToggle;
        [SerializeField] private Slider headBobIntensitySlider;
        [SerializeField] private Toggle motionSicknessToggle;
        [SerializeField] private Toggle objectiveAssistanceToggle;
        [SerializeField] private Dropdown difficultyDropdown;

        [Header("Accessibility Controls")]
        [SerializeField] private Toggle subtitlesToggle;
        [SerializeField] private Slider subtitleSizeSlider;
        [SerializeField] private Slider subtitleBgOpacitySlider;
        [SerializeField] private Toggle reducedFlashingToggle;
        [SerializeField] private Toggle reducedCameraShakeToggle;
        [SerializeField] private Toggle reducedStormToggle;
        [SerializeField] private Toggle toggleInteractionToggle;

        [Header("Controls Configuration")]
        [SerializeField] private Text keybindingsText;
        [SerializeField] private InputActionAsset inputActions;

        [SerializeField, Min(1f)] private float displayConfirmationSeconds = 15f;
        private Dropdown displayModeDropdown;
        private List<FullScreenMode> displayModes;
        private List<Vector2Int> availableResolutions;
        private DisplayOptions stagedDisplay, priorDisplay;
        private GameObject displayConfirmation;
        private Text confirmationMessage;
        private GameObject priorDisplayFocus;
        private float displayDeadline;
        private bool displayPreview;
        private bool priorBackgroundRendering;
        private GameOptionsData optionsBeforeOpen;
        private Tab currentTab = Tab.Display;
        private InputActionRebindingExtensions.RebindingOperation activeRebindOp;
        private GameObject rebindScrollRoot;
        private readonly List<RebindRowUI> rebindRows = new();

        private sealed class RebindRowUI
        {
            public InputRebindManager.RebindEntry entry;
            public Text keyDisplayText;
            public Button rebindButton;
            public Text rebindButtonText;
            public Button resetButton;
        }

        private void Awake()
        {
            if (reducedFlashingToggle && reducedFlashingToggle.GetComponentInChildren<UnityEngine.UI.Text>(true) is { } reducedLabel)
                reducedLabel.text = "Reduced flashing and no blood";
            SetupChartControls();
            SetupTabButtons();
            SetupDisplayChoices();
            PopulateTargetFps();
            PopulateQualityPresets();
            PopulateDifficulty();
            EnsureAudioSliders();
            EnsureNightListeningToggle();
            SetupListeners();

        }

        private void OnDestroy()
        {
            CancelActiveRebind();
            ResolveDisplayPreview(false);
        }

        private void OnDisable() => ResolveDisplayPreview(false);

        internal GameObject Body => rootPanel;

        public void Open()
        {
            if (!rootPanel) return;
            rootPanel.SetActive(true);
            if (optionsBeforeOpen == null && GetSettings() is { } manager)
            {
                optionsBeforeOpen = JsonUtility.FromJson<GameOptionsData>(JsonUtility.ToJson(manager.CurrentOptions));
                stagedDisplay = DisplayOptions.Current;
                RefreshDisplayChoices();
            }
            RefreshUIFromSettings();
            SelectTab(Tab.Display);
        }

        static Sprite chevron;
        static Sprite Chevron
        {
            get
            {
                if (chevron) return chevron;
                const int w = 44, h = 28;
                var picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Dropdown chevron", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // Two strokes meeting at the bottom.
                        float line = 4 + Mathf.Abs(x + .5f - w * .5f) * .95f;
                        float ink = Mathf.Clamp01(3.2f - Mathf.Abs(y + .5f - line)) * Mathf.Clamp01(w * .5f - 2 - Mathf.Abs(x + .5f - w * .5f));
                        pixels[y * w + x] = new Color32(255, 255, 255, (byte)(ink * 255));
                    }
                picture.SetPixels32(pixels);
                picture.Apply();
                chevron = Sprite.Create(picture, new Rect(0, 0, w, h), new Vector2(.5f, .5f));
                chevron.hideFlags = HideFlags.HideAndDontSave;
                return chevron;
            }
        }

        readonly System.Collections.Generic.HashSet<Text> dressed = new();
        /// <summary>The title screen's lettering. It is narrower and smaller than the scene's, so it is set larger.</summary>
        void Dress()
        {
            var serif = ChartTypefaces.Serif;
            if (dressed.Count == 0)
            {
                // The sheet was half the screen wide. Fill the height that is there.
                var sheet = (RectTransform)displayTab.transform.parent;
                if (sheet) sheet.localScale = Vector3.one * 1.28f;
            }
            foreach (var choice in rootPanel.GetComponentsInChildren<Dropdown>(true))
                if (choice.transform.Find("Arrow") is { } arrow && arrow.TryGetComponent<Image>(out var mark) && mark.sprite != Chevron)
                {
                    mark.sprite = Chevron;
                    mark.color = DeviceSkin.Brass;
                    mark.rectTransform.sizeDelta = new(22, 14);
                }
            foreach (var label in rootPanel.GetComponentsInChildren<Text>(true))
            {
                if (!dressed.Add(label)) continue;
                label.font = serif;
                label.fontSize = Mathf.RoundToInt(label.fontSize * 1.22f);
                if (label.resizeTextForBestFit) label.resizeTextMaxSize = Mathf.RoundToInt(label.resizeTextMaxSize * 1.22f);
                label.verticalOverflow = VerticalWrapMode.Overflow;
                if (!label.GetComponentInParent<Button>(true) || label.resizeTextForBestFit) continue;
                // Longer choices shrink to one line instead of breaking in two.
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = label.fontSize;
            }
        }

        public void Apply()
        {
            if (displayPreview) return;
            if (displayModeDropdown && !stagedDisplay.Equals(DisplayOptions.Current))
            {
                PreviewDisplay();
                return;
            }
            optionsBeforeOpen = null;
            Close();
        }

        public void Close()
        {
            ResolveDisplayPreview(false);
            CancelActiveRebind();
            if (optionsBeforeOpen != null)
            {
                var previous = optionsBeforeOpen;
                optionsBeforeOpen = null;
                var manager = GetSettings();
                if (manager)
                {
                    manager.UpdateAudioOptions(options => options.CopyAudioFrom(previous));
                    manager.SetOptions(previous);
                }
            }
            if (rootPanel) rootPanel.SetActive(false);
        }

        Toggle chartToggle;
        Text courseMode, contrast, display;
        static string DisplayMode(bool full) => "Display   ·   " + (full ? "Full" : "Quiet");
        static string CourseMode(int mode) => "Guidance   ·   " + (mode == 1 ? "Guided" : mode == 2 ? "Immersive" : "Standard");
        Slider chartSize, chartOpacity;
        void SetupChartControls()
        {
            if (!gameplayTab || !cameraBobToggle || !sensitivitySlider) return;
            var area = DeviceSkin.Rect(gameplayTab.transform, "Guidance", new(.5f,.5f), new(.5f,.5f));
            area.sizeDelta = new Vector2(236,46);
            area.anchoredPosition = new Vector2(-244,-222);
            var toggle = DeviceSkin.Rect(gameplayTab.transform,"Contrast",new(.5f,.5f),new(.5f,.5f));
            toggle.sizeDelta = area.sizeDelta;
            toggle.anchoredPosition = new(244,-222);
            var density = DeviceSkin.Rect(gameplayTab.transform,"Display",new(.5f,.5f),new(.5f,.5f));
            density.sizeDelta = area.sizeDelta;
            density.anchoredPosition = new(0,-222);
            display = DeviceSkin.Action(density,DisplayMode(false),() => GetSettings()?.UpdateOptions(o => {
                o.fullHud = !o.fullHud;
                display.text = DisplayMode(o.fullHud);
            })).GetComponentInChildren<Text>();
            contrast = DeviceSkin.Action(toggle,"HUD contrast",() => GetSettings()?.UpdateOptions(o => {
                o.highContrastHud = !o.highContrastHud;
                contrast.text = o.highContrastHud ? "HUD contrast · High" : "HUD contrast · Standard";
            })).GetComponentInChildren<Text>();
            courseMode = DeviceSkin.Action(area, CourseMode(0), () =>
                GetSettings()?.UpdateOptions(o => {
                    o.guidanceLevel = (o.guidanceLevel + 1) % 3;
                    courseMode.text = CourseMode(o.guidanceLevel);
                })).GetComponentInChildren<Text>();
            chartToggle = Instantiate(cameraBobToggle, gameplayTab.transform);
            chartToggle.name = "Mini-map";
            ((RectTransform)chartToggle.transform).anchoredPosition = new Vector2(0,-90);
            chartToggle.GetComponentInChildren<Text>().text = chartToggle.name;
            chartToggle.onValueChanged.AddListener(v => GetSettings()?.UpdateOptions(o => o.chartEnabled=v));
            Slider Make(string label,float x,float min,float max,bool steps)
            {
                var slider=Instantiate(sensitivitySlider,gameplayTab.transform);
                slider.name=label;
                var rect=(RectTransform)slider.transform;
                rect.anchoredPosition=new Vector2(x,-156);
                rect.localScale=Vector3.one*.78f;
                slider.minValue=min; slider.maxValue=max; slider.wholeNumbers=steps;
                var words=slider.GetComponentInChildren<Text>();
                words.text=label;
                words.rectTransform.anchoredPosition+=Vector2.up*14;
                return slider;
            }
            chartSize=Make("Chart size",-185,0,2,true);
            chartOpacity=Make("Chart opacity",185,.35f,1,false);
            chartSize.onValueChanged.AddListener(v=>{ GetSettings()?.UpdateOptions(o=>o.chartSize=(int)v); SizeWord(v); });
            chartOpacity.onValueChanged.AddListener(v=>GetSettings()?.UpdateOptions(o=>o.chartOpacity=v));
        }

        void SizeWord(float size)
        {
            if (chartSize) chartSize.GetComponentInChildren<Text>().text = "Chart size  ·  " + (size < .5f ? "Small" : size < 1.5f ? "Medium" : "Large");
        }

        private void EnsureAudioSliders()
        {
            if (!audioTab || (masterVolumeSlider && dialogueVolumeSlider && radioVolumeSlider &&
                sfxVolumeSlider && ambienceVolumeSlider && musicVolumeSlider && uiVolumeSlider)) return;

            for (int i = 0; i < audioTab.transform.childCount; i++)
                audioTab.transform.GetChild(i).gameObject.SetActive(false);
            var font = Resources.Load<Font>("Interface/Inter");
            var panel = new GameObject("Mixer Levels", typeof(RectTransform), typeof(GridLayoutGroup));
            var rect = panel.GetComponent<RectTransform>();
            rect.SetParent(audioTab.transform, false);
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = rect.anchorMin;
            rect.sizeDelta = new Vector2(680f, 320f);
            var layout = panel.GetComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(310f, 60f);
            layout.spacing = new Vector2(35f, 12f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;

            Slider Add(string label)
            {
                var row = new GameObject(label, typeof(RectTransform));
                row.transform.SetParent(rect, false);
                var title = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                title.transform.SetParent(row.transform, false);
                title.rectTransform.anchorMin = new Vector2(0f, .46f);
                title.rectTransform.anchorMax = Vector2.one;
                title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;
                title.font = font;
                title.fontSize = 18;
                title.alignment = TextAnchor.MiddleLeft;
                title.text = label;

                var track = new GameObject("Level", typeof(RectTransform), typeof(Image), typeof(Slider));
                track.transform.SetParent(row.transform, false);
                var trackRect = track.GetComponent<RectTransform>();
                trackRect.anchorMin = new Vector2(0f, .13f);
                trackRect.anchorMax = new Vector2(1f, .38f);
                trackRect.offsetMin = trackRect.offsetMax = Vector2.zero;
                track.GetComponent<Image>().color = new Color(.23f, .26f, .29f);
                var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                handle.transform.SetParent(track.transform, false);
                handle.rectTransform.sizeDelta = new Vector2(14f, 24f);
                handle.color = new Color(.83f, .72f, .52f);
                var slider = track.GetComponent<Slider>();
                slider.handleRect = handle.rectTransform;
                slider.targetGraphic = handle;
                return slider;
            }

            masterVolumeSlider = Add("Master");
            dialogueVolumeSlider = Add("Voice");
            radioVolumeSlider = Add("Radio");
            sfxVolumeSlider = Add("SFX");
            ambienceVolumeSlider = Add("Ambience");
            musicVolumeSlider = Add("Music");
            uiVolumeSlider = Add("UI");
            footstepsVolumeSlider = Add("Footsteps");
            horrorVolumeSlider = null;
        }

        private void EnsureNightListeningToggle()
        {
            if (!audioTab || nightListeningToggle) return;
            var row = new GameObject("Night Listening", typeof(RectTransform), typeof(Toggle));
            var rect = row.GetComponent<RectTransform>();
            rect.SetParent(audioTab.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 20f);
            rect.sizeDelta = new Vector2(240f, 30f);

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            box.transform.SetParent(rect, false);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0f, .5f);
            box.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            box.rectTransform.sizeDelta = new Vector2(20f, 20f);
            box.color = new Color(.23f, .26f, .29f);
            var mark = new GameObject("Enabled", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            mark.transform.SetParent(box.transform, false);
            mark.rectTransform.sizeDelta = new Vector2(12f, 12f);
            mark.color = new Color(.83f, .72f, .52f);
            mark.raycastTarget = false;

            var title = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            title.transform.SetParent(rect, false);
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(33f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;
            title.font = Resources.Load<Font>("Interface/Inter");
            title.fontSize = 18;
            title.alignment = TextAnchor.MiddleLeft;
            title.color = Color.white;
            title.text = "Night listening";
            nightListeningToggle = row.GetComponent<Toggle>();
            nightListeningToggle.targetGraphic = box;
            nightListeningToggle.graphic = mark;
        }

        private void SetupTabButtons()
        {
            if (displayTabButton) displayTabButton.onClick.AddListener(() => SelectTab(Tab.Display));
            if (audioTabButton) audioTabButton.onClick.AddListener(() => SelectTab(Tab.Audio));
            if (gameplayTabButton) gameplayTabButton.onClick.AddListener(() => SelectTab(Tab.Gameplay));
            if (accessibilityTabButton) accessibilityTabButton.onClick.AddListener(() => SelectTab(Tab.Accessibility));
            if (controlsTabButton) controlsTabButton.onClick.AddListener(() => SelectTab(Tab.Controls));
            if (backButton) backButton.onClick.AddListener(Close);
            if (resetDefaultsButton) resetDefaultsButton.onClick.AddListener(OnResetDefaults);
        }

        public void SelectTab(Tab tab)
        {
            CancelActiveRebind();
            currentTab = tab;
            if (displayTab) displayTab.SetActive(tab == Tab.Display);
            if (audioTab) audioTab.SetActive(tab == Tab.Audio);
            if (gameplayTab) gameplayTab.SetActive(tab == Tab.Gameplay);
            if (accessibilityTab) accessibilityTab.SetActive(tab == Tab.Accessibility);
            if (controlsTab)
            {
                controlsTab.SetActive(tab == Tab.Controls);
                if (tab == Tab.Controls)
                {
                    SetupOrRefreshControlsUI();
                }
            }
            if (rootPanel) Dress();
        }

        private void SetupDisplayChoices()
        {
            if (!displayTab || !targetFpsDropdown) return;
            if (fullscreenToggle) fullscreenToggle.gameObject.SetActive(false);
            if (!resolutionDropdown) resolutionDropdown = AddDisplayChoice("Resolution", 160f);
            displayModeDropdown = AddDisplayChoice("Display mode", -197f);
            displayModeDropdown.onValueChanged.AddListener(index =>
            {
                stagedDisplay.mode = displayModes[index];
                RefreshResolutions();
            });
        }

        private Dropdown AddDisplayChoice(string caption, float y)
        {
            var dropdown = Instantiate(targetFpsDropdown, displayTab.transform);
            dropdown.name = caption + " choices";
            var rect = (RectTransform)dropdown.transform;
            rect.anchoredPosition = new(rect.anchoredPosition.x, y);
            var label = new GameObject(caption, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(displayTab.transform, false);
            label.rectTransform.anchoredPosition = new(-170f, y);
            label.rectTransform.sizeDelta = new(310f, 42f);
            label.font = dropdown.captionText.font;
            label.fontSize = 18;
            label.color = dropdown.captionText.color;
            label.text = caption;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            return dropdown;
        }

        private void RefreshDisplayChoices()
        {
            if (!displayModeDropdown) return;
            displayModes = DisplayOptions.Modes;
            displayModeDropdown.ClearOptions();
            var labels = displayModes.ConvertAll(mode => mode switch
            {
                FullScreenMode.Windowed => "Windowed",
                FullScreenMode.FullScreenWindow => "Borderless fullscreen",
                FullScreenMode.MaximizedWindow => "Maximized window",
                _ => "Exclusive fullscreen"
            });
            displayModeDropdown.AddOptions(labels);
            int index = displayModes.IndexOf(stagedDisplay.mode);
            displayModeDropdown.SetValueWithoutNotify(index < 0 ? 1 : index);
            RefreshResolutions();
        }

        private void RefreshResolutions()
        {
            availableResolutions = DisplayOptions.Sizes(stagedDisplay.mode);
            var desktopSize = DisplayOptions.DesktopSize;
            var labels = availableResolutions.ConvertAll(size => size == desktopSize
                ? $"{size.x} × {size.y} (Desktop)"
                : $"{size.x} × {size.y}");
            int index = availableResolutions.IndexOf(stagedDisplay.Size);
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(labels);
            if (index < 0 && availableResolutions.Count != 0)
            {
                index = availableResolutions.IndexOf(DisplayOptions.RecommendSize(desktopSize));
                if (index < 0) index = availableResolutions.Count - 1;
                OnResolutionChanged(index);
            }
            resolutionDropdown.SetValueWithoutNotify(Mathf.Max(0, index));
        }

        private void PreviewDisplay()
        {
            priorDisplay = DisplayOptions.Current;
            priorBackgroundRendering = Application.runInBackground;
            Application.runInBackground = true;
            displayPreview = true;
            displayDeadline = Time.realtimeSinceStartup + displayConfirmationSeconds;
            stagedDisplay.Apply();
            if (!displayConfirmation) BuildDisplayConfirmation();
            displayConfirmation.SetActive(true);
            displayConfirmation.transform.SetAsLastSibling();
            if (EventSystem.current)
            {
                priorDisplayFocus = EventSystem.current.currentSelectedGameObject;
                EventSystem.current.SetSelectedGameObject(displayConfirmation.transform.Find("Revert").gameObject);
            }
            Update();
        }

        private void Update()
        {
            if (!displayPreview) return;
            float remaining = displayDeadline - Time.realtimeSinceStartup;
            if (remaining <= 0f) ResolveDisplayPreview(false);
            else confirmationMessage.text = $"Keep these display settings?\nReverting in {Mathf.CeilToInt(remaining)} seconds.";
        }

        private void ResolveDisplayPreview(bool keep)
        {
            if (!displayPreview) return;
            displayPreview = false;
            Application.runInBackground = priorBackgroundRendering;
            if (displayConfirmation) displayConfirmation.SetActive(false);
            if (keep)
            {
                stagedDisplay.Save();
                optionsBeforeOpen = null;
                Close();
                return;
            }
            priorDisplay.Apply();
            stagedDisplay = priorDisplay;
            RefreshDisplayChoices();
            if (EventSystem.current && priorDisplayFocus && priorDisplayFocus.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(priorDisplayFocus);
        }

        private void BuildDisplayConfirmation()
        {
            displayConfirmation = new GameObject("Confirm display settings", typeof(RectTransform), typeof(Image));
            displayConfirmation.transform.SetParent(rootPanel.transform, false);
            var rect = (RectTransform)displayConfirmation.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            displayConfirmation.GetComponent<Image>().color = new Color(.035f, .055f, .071f, .99f);
            confirmationMessage = new GameObject("Display countdown", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            confirmationMessage.transform.SetParent(rect, false);
            confirmationMessage.rectTransform.anchoredPosition = new(0f, 70f);
            confirmationMessage.rectTransform.sizeDelta = new(620f, 105f);
            confirmationMessage.font = displayModeDropdown.captionText.font;
            confirmationMessage.fontSize = 27;
            confirmationMessage.color = new Color(.89f, .85f, .74f);
            confirmationMessage.alignment = TextAnchor.MiddleCenter;
            confirmationMessage.raycastTarget = false;

            Button AddButton(string title, float x, bool keep)
            {
                var node = DefaultControls.CreateButton(default);
                node.name = title;
                node.transform.SetParent(rect, false);
                var buttonRect = (RectTransform)node.transform;
                buttonRect.anchoredPosition = new(x, -55f);
                buttonRect.sizeDelta = new(190f, 48f);
                var label = node.GetComponentInChildren<Text>();
                label.text = title;
                label.font = confirmationMessage.font;
                label.fontSize = 19;
                node.GetComponent<Image>().color = new Color32(47, 62, 69, 255);
                label.color = new Color32(233, 226, 207, 255);
                var button = node.GetComponent<Button>();
                button.onClick.AddListener(() => ResolveDisplayPreview(keep));
                return button;
            }

            var revert = AddButton("Revert", -110f, false);
            var keep = AddButton("Keep settings", 110f, true);
            revert.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = keep };
            keep.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = revert };
        }

        private void PopulateTargetFps()
        {
            if (!targetFpsDropdown) return;
            targetFpsDropdown.ClearOptions();
            targetFpsDropdown.AddOptions(new List<string> { "30 FPS", "60 FPS", "120 FPS", "UNCAPPED" });
        }

        private void PopulateQualityPresets()
        {
            if (!qualityPresetDropdown) return;
            qualityPresetDropdown.ClearOptions();
            var recommended = GameSettingsManager.ResolveQuality(GameSettingsManager.AutomaticQuality);
            var labels = new List<string> { $"Auto ({GameSettingsManager.QualityLabels[recommended]})" };
            labels.AddRange(GameSettingsManager.QualityLabels);
            qualityPresetDropdown.AddOptions(labels);
        }

        private void PopulateDifficulty()
        {
            if (!difficultyDropdown) return;
            difficultyDropdown.ClearOptions();
            difficultyDropdown.AddOptions(new List<string> { "STORY (Forgiving)", "SURVIVAL (Standard)", "NIGHTMARE (Punishing)" });
        }

        private void SetupListeners()
        {
            // Display
            if (resolutionDropdown) resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
            if (vSyncToggle) vSyncToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.vSync = val));
            if (targetFpsDropdown) targetFpsDropdown.onValueChanged.AddListener(OnFpsChanged);
            if (renderScaleSlider) renderScaleSlider.onValueChanged.AddListener(OnRenderScaleChanged);
            if (qualityPresetDropdown) qualityPresetDropdown.onValueChanged.AddListener(OnQualityChanged);
            if (fovSlider) fovSlider.onValueChanged.AddListener(OnFovChanged);
            if (brightnessSlider) brightnessSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.brightness = val));

            // Audio
            if (masterVolumeSlider) masterVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.volume = o.masterVolume = val));
            if (musicVolumeSlider) musicVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.musicVolume = val));
            if (ambienceVolumeSlider) ambienceVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.ambienceVolume = val));
            if (sfxVolumeSlider) sfxVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.sfxVolume = val));
            if (dialogueVolumeSlider) dialogueVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.dialogueVolume = o.voiceVolume = val));
            if (footstepsVolumeSlider) footstepsVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.footstepsVolume = val));
            if (horrorVolumeSlider) horrorVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.horrorVolume = val));
            if (radioVolumeSlider) radioVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.radioVolume = val));
            if (uiVolumeSlider) uiVolumeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.uiVolume = val));
            if (nightListeningToggle) nightListeningToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.nightListening = val));

            // Gameplay
            if (sensitivitySlider) sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            if (invertYToggle) invertYToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.invertY = val));
            if (cameraBobToggle) cameraBobToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => { o.cameraBob = val; o.disableBobAndFov = !val; }));
            if (headBobIntensitySlider) headBobIntensitySlider.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.headBobIntensity = val));
            if (motionSicknessToggle) motionSicknessToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.motionSicknessReduction = val));
            if (objectiveAssistanceToggle) objectiveAssistanceToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.objectiveAssistance = val));
            if (difficultyDropdown) difficultyDropdown.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.difficulty = val));

            // Accessibility
            if (subtitlesToggle) subtitlesToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateAudioOptions(o => o.subtitlesEnabled = val));
            if (subtitleSizeSlider) subtitleSizeSlider.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.subtitleSize = val));
            if (subtitleBgOpacitySlider) subtitleBgOpacitySlider.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.subtitleBackgroundOpacity = val));
            if (reducedFlashingToggle) reducedFlashingToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.reducedFlashing = val));
            if (reducedCameraShakeToggle) reducedCameraShakeToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.reducedCameraShake = val));
            if (reducedStormToggle) reducedStormToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.reducedStorm = val));
            if (toggleInteractionToggle) toggleInteractionToggle.onValueChanged.AddListener(val => GetSettings()?.UpdateOptions(o => o.toggleInteraction = val));
        }

        public void RefreshUIFromSettings()
        {
            var mgr = GetSettings();
            var o = mgr != null ? mgr.CurrentOptions : new GameOptionsData();

            if (vSyncToggle) vSyncToggle.SetIsOnWithoutNotify(o.vSync);
            if (targetFpsDropdown) targetFpsDropdown.SetValueWithoutNotify(o.frameRateLimit switch
                { 30 => 0, 60 => 1, 120 => 2, _ => 3 });
            RefreshRenderScale(o);
            if (qualityPresetDropdown) qualityPresetDropdown.SetValueWithoutNotify(Mathf.Clamp(o.qualityPreset + 1, 0, 4));
            if (fovSlider) { fovSlider.value = o.fov; if (fovValueText) fovValueText.text = $"{Mathf.RoundToInt(o.fov)}°"; }
            if (brightnessSlider) brightnessSlider.value = o.brightness;

            if (masterVolumeSlider) masterVolumeSlider.SetValueWithoutNotify(Mathf.Min(o.masterVolume, o.volume));
            if (musicVolumeSlider) musicVolumeSlider.SetValueWithoutNotify(o.musicVolume);
            if (ambienceVolumeSlider) ambienceVolumeSlider.SetValueWithoutNotify(o.ambienceVolume);
            if (sfxVolumeSlider) sfxVolumeSlider.SetValueWithoutNotify(o.sfxVolume);
            if (dialogueVolumeSlider) dialogueVolumeSlider.SetValueWithoutNotify(Mathf.Min(o.voiceVolume, o.dialogueVolume));
            if (footstepsVolumeSlider) footstepsVolumeSlider.SetValueWithoutNotify(o.footstepsVolume);
            if (horrorVolumeSlider) horrorVolumeSlider.SetValueWithoutNotify(o.horrorVolume);
            if (radioVolumeSlider) radioVolumeSlider.SetValueWithoutNotify(o.radioVolume);
            if (uiVolumeSlider) uiVolumeSlider.SetValueWithoutNotify(o.uiVolume);
            if (nightListeningToggle) nightListeningToggle.SetIsOnWithoutNotify(o.nightListening);

            if (sensitivitySlider) { sensitivitySlider.SetValueWithoutNotify(o.sensitivity); if (sensitivityValueText) sensitivityValueText.text = $"{o.sensitivity:0.0}x"; }
            if (invertYToggle) invertYToggle.SetIsOnWithoutNotify(o.invertY);
            if (cameraBobToggle) cameraBobToggle.SetIsOnWithoutNotify(o.cameraBob);
            if (headBobIntensitySlider) headBobIntensitySlider.value = o.headBobIntensity;
            if (motionSicknessToggle) motionSicknessToggle.isOn = o.motionSicknessReduction;
            if (objectiveAssistanceToggle) objectiveAssistanceToggle.isOn = o.objectiveAssistance;
            if(display) display.text=DisplayMode(o.fullHud);
            if(contrast) contrast.text=o.highContrastHud ? "HUD contrast · High" : "HUD contrast · Standard";
            if(courseMode) courseMode.text=CourseMode(o.guidanceLevel);
            if(chartToggle) chartToggle.SetIsOnWithoutNotify(o.chartEnabled);
            if(chartSize) { chartSize.SetValueWithoutNotify(o.chartSize); SizeWord(o.chartSize); }
            if(chartOpacity) chartOpacity.SetValueWithoutNotify(o.chartOpacity);
            if (difficultyDropdown) difficultyDropdown.value = Mathf.Clamp(o.difficulty, 0, 2);

            if (subtitlesToggle) subtitlesToggle.SetIsOnWithoutNotify(o.subtitlesEnabled);
            if (subtitleSizeSlider) subtitleSizeSlider.SetValueWithoutNotify(o.subtitleSize);
            if (subtitleBgOpacitySlider) subtitleBgOpacitySlider.SetValueWithoutNotify(o.subtitleBackgroundOpacity);
            if (reducedFlashingToggle) reducedFlashingToggle.SetIsOnWithoutNotify(o.reducedFlashing);
            if (reducedCameraShakeToggle) reducedCameraShakeToggle.SetIsOnWithoutNotify(o.reducedCameraShake);
            if (reducedStormToggle) reducedStormToggle.isOn = o.reducedStorm;
            if (toggleInteractionToggle) toggleInteractionToggle.isOn = o.toggleInteraction;
        }

        private void OnResolutionChanged(int index)
        {
            if (availableResolutions == null || index < 0 || index >= availableResolutions.Count) return;
            var size = availableResolutions[index];
            stagedDisplay.width = size.x;
            stagedDisplay.height = size.y;
        }

        private void OnFpsChanged(int index)
        {
            int fps = index switch { 0 => 30, 1 => 60, 2 => 120, _ => -1 };
            GetSettings()?.UpdateOptions(o => o.frameRateLimit = fps);
        }

        private void OnRenderScaleChanged(float val)
        {
            var settings = GetSettings();
            if (!settings) return;
            var quality = GameSettingsManager.ResolveQuality(settings.CurrentOptions.qualityPreset);
            settings.UpdateOptions(o => o.renderScale = Mathf.Min(val, GameSettingsManager.RenderScaleCeiling(quality)));
            RefreshRenderScale(settings.CurrentOptions);
        }

        private void OnQualityChanged(int index)
        {
            var settings = GetSettings();
            if (!settings) return;
            settings.UpdateOptions(o => o.qualityPreset = index - 1);
            RefreshRenderScale(settings.CurrentOptions);
        }

        private void RefreshRenderScale(GameOptionsData options)
        {
            int quality = GameSettingsManager.ResolveQuality(options.qualityPreset);
            float scale = Mathf.Clamp(options.renderScale, .7f, GameSettingsManager.RenderScaleCeiling(quality));
            if (renderScaleSlider) renderScaleSlider.SetValueWithoutNotify(scale);
            if (renderScaleValueText) renderScaleValueText.text = $"{Mathf.RoundToInt(scale * 100)}%";
        }

        private void OnFovChanged(float val)
        {
            if (fovValueText) fovValueText.text = $"{Mathf.RoundToInt(val)}°";
            GetSettings()?.UpdateOptions(o => o.fov = val);
        }

        private void OnSensitivityChanged(float val)
        {
            if (sensitivityValueText) sensitivityValueText.text = $"{val:0.0}x";
            GetSettings()?.UpdateOptions(o => o.sensitivity = val);
        }

        private void OnResetDefaults()
        {
            CancelActiveRebind();
            GetSettings()?.ResetToDefaults();
            RefreshUIFromSettings();
            RefreshControlsUI();
        }

        public void CancelActiveRebind()
        {
            var operation = activeRebindOp;
            if (operation == null) return;
            activeRebindOp = null;
            operation.Cancel();
        }

        private void EnsureInputActions()
        {
            if (!inputActions)
            {
                inputActions = Resources.Load<InputActionAsset>("InputSystem_Actions");
#if UNITY_EDITOR
                if (!inputActions)
                {
                    inputActions = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Resources/InputSystem_Actions.inputactions");
                }
#endif
            }
        }

        public void SetupOrRefreshControlsUI()
        {
            if (!controlsTab) return;
            EnsureInputActions();
            if (!inputActions) return;

            InputRebindManager.LoadOverrides(inputActions);

            if (rebindScrollRoot == null)
            {
                BuildControlsUI();
            }
            else
            {
                RefreshControlsUI();
            }
        }

        private void BuildControlsUI()
        {
            if (!controlsTab) return;

            // Hide previous static text if present
            if (keybindingsText) keybindingsText.gameObject.SetActive(false);
            for (int i = 0; i < controlsTab.transform.childCount; i++)
            {
                var child = controlsTab.transform.GetChild(i);
                if (child.name.Contains("Text") || child.GetComponent<Text>() != null)
                {
                    child.gameObject.SetActive(false);
                }
            }

            var font = Resources.Load<Font>("Interface/Inter");

            // Main Rebind Panel
            rebindScrollRoot = new GameObject("RebindPanel", typeof(RectTransform));
            rebindScrollRoot.transform.SetParent(controlsTab.transform, false);
            var rootRt = rebindScrollRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = new Vector2(10, 10);
            rootRt.offsetMax = new Vector2(-10, -10);

            // Instructions text at top
            var headerGo = new GameObject("InstructionsText", typeof(RectTransform), typeof(Text));
            headerGo.transform.SetParent(rebindScrollRoot.transform, false);
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 0.90f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.offsetMin = Vector2.zero;
            headerRt.offsetMax = Vector2.zero;
            var headerText = headerGo.GetComponent<Text>();
            headerText.font = font;
            headerText.fontSize = 14;
            headerText.alignment = TextAnchor.MiddleCenter;
            headerText.color = DeviceSkin.Brass;
            headerText.text = "KEY REMAPPING — Click REBIND then press any key. Press ESC to cancel.";

            // Scroll View Root
            var scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollGo.transform.SetParent(rebindScrollRoot.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0.12f);
            scrollRt.anchorMax = new Vector2(1f, 0.89f);
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;

            var scrollBg = scrollGo.GetComponent<Image>();
            scrollBg.color = new Color(0f, 0f, 0f, 0.25f);

            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 25f;

            // Viewport
            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            scrollRect.viewport = viewportRt;

            // Content
            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, 300f);

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(16, 16, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRt;

            // Reset All Button at bottom
            var resetAllBtnGo = new GameObject("ResetAllButton", typeof(RectTransform), typeof(Image), typeof(Button));
            resetAllBtnGo.transform.SetParent(rebindScrollRoot.transform, false);
            var resetAllRt = resetAllBtnGo.GetComponent<RectTransform>();
            resetAllRt.anchorMin = new Vector2(0.25f, 0.01f);
            resetAllRt.anchorMax = new Vector2(0.75f, 0.09f);
            resetAllRt.offsetMin = Vector2.zero;
            resetAllRt.offsetMax = Vector2.zero;

            var resetAllImg = resetAllBtnGo.GetComponent<Image>();
            resetAllImg.color = DeviceSkin.Slate;
            var resetAllBtn = resetAllBtnGo.GetComponent<Button>();
            resetAllBtn.onClick.AddListener(() =>
            {
                CancelActiveRebind();
                InputRebindManager.ResetAllBindings(inputActions);
                RefreshControlsUI();
            });

            var resetAllTextGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            resetAllTextGo.transform.SetParent(resetAllBtnGo.transform, false);
            var resetAllTextRt = resetAllTextGo.GetComponent<RectTransform>();
            resetAllTextRt.anchorMin = Vector2.zero;
            resetAllTextRt.anchorMax = Vector2.one;
            resetAllTextRt.offsetMin = Vector2.zero;
            resetAllTextRt.offsetMax = Vector2.zero;
            var resetAllText = resetAllTextGo.GetComponent<Text>();
            resetAllText.font = font;
            resetAllText.fontSize = 14;
            resetAllText.alignment = TextAnchor.MiddleCenter;
            resetAllText.color = DeviceSkin.Bone;
            resetAllText.text = "RESET ALL CONTROLS TO DEFAULT";

            // Populate Action Rows
            rebindRows.Clear();
            var entries = InputRebindManager.GetRebindEntries(inputActions);
            foreach (var entry in entries)
            {
                var rowView = CreateRebindRow(contentRt.transform, entry, font);
                rebindRows.Add(rowView);
            }
        }

        private RebindRowUI CreateRebindRow(Transform parent, InputRebindManager.RebindEntry entry, Font font)
        {
            var rowGo = new GameObject($"Row_{entry.actionName}_{entry.bindingIndex}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(parent, false);

            var le = rowGo.GetComponent<LayoutElement>();
            le.minHeight = 36f;
            le.preferredHeight = 36f;

            var img = rowGo.GetComponent<Image>();
            img.color = new Color(0.12f, 0.14f, 0.16f, 0.7f);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.padding = new RectOffset(12, 12, 4, 4);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            // Action Display Name
            var nameGo = new GameObject("ActionName", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            nameGo.transform.SetParent(rowGo.transform, false);
            nameGo.GetComponent<LayoutElement>().preferredWidth = 260f;
            var nameText = nameGo.GetComponent<Text>();
            nameText.font = font;
            nameText.fontSize = 15;
            nameText.alignment = TextAnchor.MiddleLeft;
            nameText.color = DeviceSkin.Bone;
            nameText.text = entry.displayName;

            // Current Key Display
            var keyGo = new GameObject("KeyDisplay", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            keyGo.transform.SetParent(rowGo.transform, false);
            keyGo.GetComponent<LayoutElement>().preferredWidth = 140f;
            var keyText = keyGo.GetComponent<Text>();
            keyText.font = font;
            keyText.fontSize = 15;
            keyText.alignment = TextAnchor.MiddleCenter;
            keyText.color = DeviceSkin.Brass;
            keyText.text = $"[ {entry.currentDisplay} ]";

            // Rebind Button
            var rebindBtnGo = new GameObject("RebindBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            rebindBtnGo.transform.SetParent(rowGo.transform, false);
            rebindBtnGo.GetComponent<LayoutElement>().preferredWidth = 120f;
            var rebindImg = rebindBtnGo.GetComponent<Image>();
            rebindImg.color = DeviceSkin.Slate;
            var rebindBtn = rebindBtnGo.GetComponent<Button>();

            var rebindTextGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            rebindTextGo.transform.SetParent(rebindBtnGo.transform, false);
            var rTextRt = rebindTextGo.GetComponent<RectTransform>();
            rTextRt.anchorMin = Vector2.zero;
            rTextRt.anchorMax = Vector2.one;
            rTextRt.offsetMin = Vector2.zero;
            rTextRt.offsetMax = Vector2.zero;
            var rebindBtnText = rebindTextGo.GetComponent<Text>();
            rebindBtnText.font = font;
            rebindBtnText.fontSize = 13;
            rebindBtnText.alignment = TextAnchor.MiddleCenter;
            rebindBtnText.color = Color.white;
            rebindBtnText.text = "REBIND";

            // Reset Button
            var resetBtnGo = new GameObject("ResetBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            resetBtnGo.transform.SetParent(rowGo.transform, false);
            resetBtnGo.GetComponent<LayoutElement>().preferredWidth = 80f;
            var resetImg = resetBtnGo.GetComponent<Image>();
            resetImg.color = new Color(.10f, .15f, .17f, 1f);
            var resetBtn = resetBtnGo.GetComponent<Button>();

            var resetTextGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            resetTextGo.transform.SetParent(resetBtnGo.transform, false);
            var resTextRt = resetTextGo.GetComponent<RectTransform>();
            resTextRt.anchorMin = Vector2.zero;
            resTextRt.anchorMax = Vector2.one;
            resTextRt.offsetMin = Vector2.zero;
            resTextRt.offsetMax = Vector2.zero;
            var resetBtnText = resetTextGo.GetComponent<Text>();
            resetBtnText.font = font;
            resetBtnText.fontSize = 13;
            resetBtnText.alignment = TextAnchor.MiddleCenter;
            resetBtnText.color = new Color(0.9f, 0.9f, 0.9f, 1f);
            resetBtnText.text = "RESET";

            var rowUI = new RebindRowUI
            {
                entry = entry,
                keyDisplayText = keyText,
                rebindButton = rebindBtn,
                rebindButtonText = rebindBtnText,
                resetButton = resetBtn
            };

            rebindBtn.onClick.AddListener(() =>
            {
                CancelActiveRebind();
                rebindBtnText.text = "PRESS KEY...";
                rebindBtnText.color = Color.yellow;
                activeRebindOp = InputRebindManager.StartRebind(inputActions, entry.actionName, entry.bindingIndex,
                    onComplete: (display) =>
                    {
                        activeRebindOp = null;
                        rebindBtnText.text = "REBIND";
                        rebindBtnText.color = Color.white;
                        RefreshControlsUI();
                        if (display.StartsWith("Already used by ", StringComparison.Ordinal))
                            keyText.text = display;
                    },
                    onCancel: () =>
                    {
                        activeRebindOp = null;
                        rebindBtnText.text = "REBIND";
                        rebindBtnText.color = Color.white;
                        RefreshControlsUI();
                    });
            });

            resetBtn.onClick.AddListener(() =>
            {
                CancelActiveRebind();
                InputRebindManager.ResetBinding(inputActions, entry.actionName, entry.bindingIndex);
                RefreshControlsUI();
            });

            return rowUI;
        }

        public void RefreshControlsUI()
        {
            EnsureInputActions();
            if (!inputActions) return;

            var entries = InputRebindManager.GetRebindEntries(inputActions);
            for (int i = 0; i < rebindRows.Count && i < entries.Count; i++)
            {
                var row = rebindRows[i];
                var ent = entries[i];
                row.entry = ent;
                if (row.keyDisplayText)
                {
                    row.keyDisplayText.text = $"[ {ent.currentDisplay} ]";
                }
                if (row.rebindButtonText && activeRebindOp == null)
                {
                    row.rebindButtonText.text = "REBIND";
                    row.rebindButtonText.color = Color.white;
                }
            }
        }

        private GameSettingsManager GetSettings()
        {
            var mgr = GameSettingsManager.Instance;
            if (!mgr)
            {
                var go = new GameObject("GameSettingsManager");
                mgr = go.AddComponent<GameSettingsManager>();
            }
            return mgr;
        }
    }
}
