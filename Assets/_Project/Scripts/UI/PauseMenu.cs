using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLightHouse
{
    [DefaultExecutionOrder(-20)]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] GameObject optionsPanel;
        [SerializeField] SettingsMenuUI settingsMenu;
        [SerializeField] SaveLoadUI saveLoad;
        [SerializeField] JournalUI journal;
        [SerializeField] FirstPersonController player;
        [SerializeField] TMP_Text saveStatus;
        bool paused;
        internal static bool Open { get; private set; }
        GameObject confirmation;
        TMP_Text confirmationText;
        System.Action pendingAction;

        void Awake()
        {
            EnsureEventSystem();
            if (panel)
            {
                var canvas = panel.GetComponentInParent<Canvas>();
                if (canvas && !canvas.TryGetComponent<GraphicRaycaster>(out _))
                    canvas.gameObject.AddComponent<GraphicRaycaster>();
                foreach (var control in panel.GetComponentsInChildren<Selectable>(true))
                {
                    var hitArea = control.GetComponent<Graphic>();
                    if (hitArea) hitArea.raycastTarget = true;
                }
                BuildPauseControls();
                panel.SetActive(false);
            }
            if (optionsPanel)
            {
                // The credits already name him. Here the line ran under the Back button.
                foreach (var label in optionsPanel.GetComponentsInChildren<TMP_Text>(true))
                    if (label.text.Contains("Kenney")) label.gameObject.SetActive(false);
                optionsPanel.SetActive(false);
            }
        }

        InputAction cancel;
        int pendingCancel;

        bool padCancel;
        void OnEnable()
        {
            cancel=Resources.Load<InputActionAsset>("InputSystem_Actions")?.FindAction("UI/Cancel");
            if(cancel==null)return;
            cancel.started+=RequestCancel;
            cancel.Enable();
        }

        // Queue separate press edges even when two arrive in one input update.
        // Never treat the keyboard fallback as a second action for the same edge.
        void RequestCancel(InputAction.CallbackContext context)
        {
            if(context.control.device is Keyboard || context.control.device is Gamepad)
            {
                pendingCancel=Mathf.Min(2,pendingCancel+1);
                padCancel=context.control.device is Gamepad;
            }
        }

        void Start()
        {
            if (!journal) journal = GetComponent<JournalUI>() ?? gameObject.AddComponent<JournalUI>();
            var sheets = gameObject.AddComponent<MenuSheets>();
            if (panel) sheets.Fit(panel.GetComponentInParent<CanvasScaler>(true));
            sheets.Add(() => optionsPanel, CloseOptions);
            sheets.Add(() => settingsMenu ? settingsMenu.Body : null, () => settingsMenu.Close());
            sheets.Add(() => saveLoad ? saveLoad.Body : null, () => saveLoad.Close());
            sheets.Add(() => paused && journal ? journal.Body : null, () => journal.Close());
            sheets.Add(() => confirmation, CloseConfirmation);
        }

        void Update()
        {
            // The button that closes things on a controller is also the one that crouches, so it never opens the menu.
            bool fromPad=pendingCancel>0 && padCancel, start=Gamepad.current?.startButton.wasPressedThisFrame==true;
            if(start)fromPad=false;
            bool back=start || pendingCancel>0 || Keyboard.current?.escapeKey.wasPressedThisFrame==true;
            if(pendingCancel>0)pendingCancel--;
            if (back || Keyboard.current?.pKey.wasPressedThisFrame==true &&
                (paused || CinematicView.Current && CinematicView.Current.Busy))
            {
                if (LogbookReaderUI.CloseFrame==Time.frameCount || DevicePopup.CancelActive() || IslandChart.ConsumeCancel()) return;
                if (!paused && (FindAnyObjectByType<LogbookReaderUI>() is { IsOpen: true } ||
                    back && FindAnyObjectByType<FamilyPhoto>() is { OwnsCancelInput: true })) return;
                if (confirmation && confirmation.activeSelf) CloseConfirmation();
                else if (journal && journal.IsOpen) journal.Close();
                else if (settingsMenu && settingsMenu.gameObject.activeSelf) settingsMenu.Close();
                else if (optionsPanel && optionsPanel.activeSelf) CloseOptions();
                else if (paused) Resume();
                else if (!fromPad) Pause();
            }
        }

        void OnDisable()
        {
            if(cancel!=null)cancel.started-=RequestCancel;
            pendingCancel=0;
            if (paused) Resume();
        }

        public void Pause()
        {
            if (paused || FindAnyObjectByType<GameStateMachine>() is { Current: GameState.Ending }) return;
            EnsureEventSystem();
            paused = Open = true;
            Time.timeScale = 0f;
            Dress();
            if (shade) shade.SetActive(true);
            if (panel) panel.SetActive(true);
            player ??= FindAnyObjectByType<FirstPersonController>();
            player?.LockControls(this, lockLook: true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            FocusFirstControl(panel);
        }

        GameObject shade;
        /// <summary>Give the menu the title screen's lettering once the HUD theme is ready.</summary>
        void Dress()
        {
            var theme = HudRoot.Theme;
            if (shade || !panel || !theme) return;
            var veil = DeviceSkin.Rect(panel.transform.parent, "Pause shade", Vector2.zero, Vector2.one);
            veil.SetSiblingIndex(panel.transform.GetSiblingIndex());
            DeviceSkin.Plate(veil, new Color32(3, 8, 12, 178));
            shade = veil.gameObject;
            foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                bool action = label.GetComponentInParent<Selectable>(true);
                bool heading = !action && label.transform.parent == panel.transform && label != saveStatus;
                label.font = heading ? theme.DisplayFont : theme.JournalFont;
                label.color = KeeperBanner.Ivory;
                label.enableAutoSizing = true;
                label.fontSizeMin = 18;
                label.fontSizeMax = heading ? 44 : 31;
            }
        }

        static void FocusFirstControl(GameObject root)
        {
            var events = EventSystem.current;
            if (!events || !root) return;
            foreach (var control in root.GetComponentsInChildren<Selectable>())
            {
                if (!control.IsInteractable()) continue;
                events.SetSelectedGameObject(control.gameObject);
                return;
            }
        }

        public void Resume()
        {
            paused = Open = false;
            CloseConfirmation();
            if (journal && journal.IsOpen) journal.Close();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Time.timeScale = 1f;
            if (shade) shade.SetActive(false);
            if (panel) panel.SetActive(false);
            if (optionsPanel) optionsPanel.SetActive(false);
            if (settingsMenu) settingsMenu.Close();
            if (saveLoad) saveLoad.Close();
            player?.UnlockControls(this);
            if (!journal || !journal.IsOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void Unstuck()
        {
            if (player && player.TryUnstuck()) Resume();
        }

        public void OpenJournal()
        {
            if (!journal) journal = GetComponent<JournalUI>() ?? gameObject.AddComponent<JournalUI>();
            journal.Open(JournalUI.Tab.Items);
        }
        public void OpenOptions()
        {
            if (!optionsPanel) return;
            optionsPanel.SetActive(true);
            FocusFirstControl(optionsPanel);
        }

        public void CloseOptions()
        {
            if (optionsPanel) optionsPanel.SetActive(false);
            FocusFirstControl(panel);
        }
        public void OpenSettings()
        {
            if (!settingsMenu && panel && Resources.Load<GameObject>("CampaignSettings") is { } prefab && prefab)
            {
                var instance = Instantiate(prefab, panel.transform.parent);
                settingsMenu = instance.GetComponent<SettingsMenuUI>();
                if (instance.GetComponentInChildren<Image>(true) is { } sheet && sheet)
                    sheet.color = new Color32(0x0B,0x11,0x17,0xFF);
            }
            if (!settingsMenu) { OpenOptions(); return; }
            settingsMenu.Open();
            settingsMenu.transform.SetAsLastSibling();
            FocusFirstControl(settingsMenu.gameObject);
        }
        public void OpenSaveMenu() { if (saveLoad) saveLoad.Open(true); else Save(); }
        public void OpenLoadMenu() { if (saveLoad) saveLoad.Open(false); }

        public void Save()
        {
            var save = FindAnyObjectByType<SaveSystem>();
            string reason = save ? save.ManualSaveBlockReason() : "Save unavailable.";
            bool saved = reason == null && save.SaveToSlot(save.CurrentSlot);
            if (saveStatus)
            {
                saveStatus.text = reason ?? (saved ? "Checkpoint saved." : "Could not write the checkpoint.");
                saveStatus.gameObject.SetActive(true);
            }
        }

        public void QuitToMainMenu() => Confirm("Leave the island? Progress since your last checkpoint will be lost.", LeaveCampaign);

        public void RequestRetry()
        {
            if (FindAnyObjectByType<ActFlowController>())
                Confirm("Return to the last light you kept?", () =>
                {
                    if (FindAnyObjectByType<ActFlowController>()?.TryRetryCheckpoint() == true) Resume();
                });
        }

        void LeaveCampaign()
        {
            Resume();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("MainMenu");
        }

        void BuildPauseControls()
        {
            if (panel.GetComponent<Image>() is { } surface)
                surface.color = new Color32(0x0B,0x11,0x17,0x00);
            var resume = panel.transform.Find("Resume")?.GetComponent<Button>();
            if (!resume || !resume.GetComponentInChildren<TMP_Text>()) return;
            var originalOptions = panel.transform.Find("Options")?.GetComponent<Button>();
            if (originalOptions)
            {
                originalOptions.onClick = new Button.ButtonClickedEvent();
                originalOptions.onClick.AddListener(OpenSettings);
                if (originalOptions.GetComponentInChildren<TMP_Text>() is { } optionsLabel)
                    optionsLabel.text = "Settings";
            }
            var saved = panel.transform.Find("Save")?.GetComponent<Button>();
            if (saved)
            {
                saved.onClick = new Button.ButtonClickedEvent();
                saved.onClick.AddListener(RequestRetry);
                if (saved.GetComponentInChildren<TMP_Text>() is { } saveLabel)
                    saveLabel.text = "Return to the last light";
            }
            if (panel.transform.Find("Journal")?.GetComponentInChildren<TMP_Text>() is { } journalLabel)
                journalLabel.text = "Journal and satchel";
            var unstuck = panel.transform.Find("Unstuck")?.GetComponent<Button>();
            if (optionsPanel && unstuck && unstuck.GetComponentInChildren<TMP_Text>())
            {
                var hud = Instantiate(unstuck, panel.transform);
                hud.name = "HUD Options";
                hud.GetComponentInChildren<TMP_Text>().text = "Display";
                hud.onClick = new Button.ButtonClickedEvent();
                hud.onClick.AddListener(OpenOptions);
                var left = (RectTransform)hud.transform;
                var right = (RectTransform)unstuck.transform;
                float middle = (right.anchorMin.x + right.anchorMax.x) * .5f;
                left.anchorMax = new Vector2(middle - .015f,left.anchorMax.y);
                right.anchorMin = new Vector2(middle + .015f,right.anchorMin.y);
                optionsPanel.transform.SetAsLastSibling();
                if (optionsPanel.GetComponent<Image>() is { } backdrop) backdrop.raycastTarget = true;
            }
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
            {
                if (!button.targetGraphic) continue;
                button.targetGraphic.color = Color.white;
                var colors = button.colors;
                colors.normalColor = new Color32(0x12,0x1C,0x23,0x96);
                colors.highlightedColor = colors.selectedColor = new Color32(0x86,0x69,0x3E,0xC8);
                colors.pressedColor = new Color32(0x44,0x3A,0x28,0xFF);
                button.colors = colors;
            }

            confirmation = new GameObject("Pause confirmation", typeof(RectTransform), typeof(Image));
            var rect = confirmation.GetComponent<RectTransform>();
            rect.SetParent(panel.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            confirmation.GetComponent<Image>().color = new Color32(0x0B,0x11,0x17,0xFF);
            confirmationText = Instantiate(resume.GetComponentInChildren<TMP_Text>(), rect);
            confirmationText.transform.SetAsFirstSibling();
            confirmationText.rectTransform.anchorMin = new Vector2(.10f,.56f);
            confirmationText.rectTransform.anchorMax = new Vector2(.90f,.84f);
            confirmationText.rectTransform.offsetMin = confirmationText.rectTransform.offsetMax = Vector2.zero;
            AddConfirmationButton(resume, "Cancel", .35f, CloseConfirmation);
            AddConfirmationButton(resume, "Confirm", .20f, () =>
            {
                var action = pendingAction;
                CloseConfirmation();
                action?.Invoke();
            });
            confirmation.SetActive(false);
        }

        void AddConfirmationButton(Button style, string label, float y, UnityEngine.Events.UnityAction action)
        {
            var button = Instantiate(style, confirmation.transform);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(.15f,y);
            rect.anchorMax = new Vector2(.85f,y + .10f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            button.name = label;
            button.GetComponentInChildren<TMP_Text>().text = label;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
        }

        void Confirm(string message, System.Action action)
        {
            if (!confirmation) return;
            confirmationText.text = message;
            pendingAction = action;
            confirmation.SetActive(true);
            FocusFirstControl(confirmation);
        }

        void CloseConfirmation()
        {
            pendingAction = null;
            if (!confirmation || !confirmation.activeSelf) return;
            confirmation.SetActive(false);
            FocusFirstControl(panel);
        }

        public void EnsureEventSystem()
        {
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var mod = es.GetComponent<InputSystemUIInputModule>();
                mod?.AssignDefaultActions();
            }
        }
    }
}
