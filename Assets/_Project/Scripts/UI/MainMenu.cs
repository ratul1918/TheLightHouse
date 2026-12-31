using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TheLightHouse
{
    public sealed class MainMenu : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private ActFlowController flow;
        [SerializeField] private GameObject root;
        [SerializeField] private GameOptionsData options = new();
        [SerializeField] private Button continueButton;

        [Header("Submenu Panels")]
        [SerializeField] private ChapterSelectUI chapterSelect;
        [SerializeField] private SaveLoadUI saveLoad;
        [SerializeField] private SettingsMenuUI settingsMenu;
        [SerializeField] private GameObject extrasPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private GameObject confirmNewGameModal;

        [Header("Authentication & Network")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private NetworkConfig networkConfig;
        [SerializeField] private InputField usernameInput;
        [SerializeField] private InputField passwordInput;
        [SerializeField] private Text connectionStatus;
        [SerializeField] private Text telemetryNote;
        [SerializeField] private Text continueStatus;
        private bool authenticating;
        GameObject menuColumn;
        bool setupOpen;
        int accountRequest;
        Text accountName;
        string profileNotice;

        private AuthClient session;
        private string checkedCloudToken;
        private CloudSavePayload cloudCheckpoint;
        GameObject conflictPanel;

        private void Awake()
        {
            if (telemetryNote)
            {
                telemetryNote.text = "Telemetry collects gameplay events only; no personal data beyond your username.";
            }

            // Ensure GameSettingsManager exists
            if (!GameSettingsManager.Instance)
            {
                var mgrGo = new GameObject("GameSettingsManager");
                mgrGo.AddComponent<GameSettingsManager>();
            }

            CheckContinueState();
        }

        private void OnEnable()
        {
            session = FindAnyObjectByType<AuthClient>();
            if (session) session.TokenAccepted += CloudSessionChanged;
            CloudSessionChanged(session ? session.Token : null);
        }

        private void OnDisable()
        {
            if (session) session.TokenAccepted -= CloudSessionChanged;
        }

        private void CloudSessionChanged(string token)
        {
            if (token != checkedCloudToken)
            {
                checkedCloudToken = token;
                cloudCheckpoint = null;
                var cloud = FindAnyObjectByType<CloudSaveClient>();
                if (cloud && !string.IsNullOrEmpty(token))
                    cloud.GetSave(FindAnyObjectByType<SaveSystem>()?.CurrentSlot ?? 1, (remote, error) =>
                    {
                        if (!this || !isActiveAndEnabled || checkedCloudToken != token) return;
                        cloudCheckpoint = error == null && remote?.act is "Act1" or "Act2" or "Act3" or "Act4" or "Act5" ? remote : null;
                        CheckContinueState();
                    });
            }
            CheckContinueState();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            DeviceShowcase.InstallEntry(this, continueStatus);
            gameObject.AddComponent<ConnectedMenu>();
            if (Camera.main) Camera.main.gameObject.AddComponent<MenuProgress>();
            var column = transform.Find("Left Horizontal Gradient Panel");
            if (column)
                foreach (Transform child in column)
                    if (child.TryGetComponent<Button>(out _)) child.gameObject.AddComponent<MenuFocus>();
            menuColumn = column ? column.gameObject : null;
            ConfigureGate();
            var oldFooter = column ? column.Find("Team_depressed Text") : null;
            if (oldFooter) oldFooter.gameObject.SetActive(false);
            var heading = column ? column.Find("Title Block/THE LIGHTHOUSE Text") : null;
            var sheets = gameObject.AddComponent<MenuSheets>();
            sheets.Fit(GetComponentInParent<CanvasScaler>());
            if (menuColumn) sheets.Behind = menuColumn.TryGetComponent<CanvasGroup>(out var veil) ? veil : menuColumn.AddComponent<CanvasGroup>();
            sheets.Add(() => chapterSelect ? chapterSelect.Body : null, () => chapterSelect.Close());
            sheets.Add(() => saveLoad ? saveLoad.Body : null, () => saveLoad.Close());
            sheets.Add(() => settingsMenu ? settingsMenu.Body : null, () => settingsMenu.Close());
            sheets.Add(() => extrasPanel, CloseExtras);
            sheets.Add(() => creditsPanel, CloseCredits);
            sheets.Add(() => confirmNewGameModal, CancelNewGame);
            StudioIntroduction.ShowOnce(heading ? heading.GetComponent<Text>()?.font : null);
            if (!KeeperProfile.Ready)
            {
                ShowLogin();
                if (session && !string.IsNullOrEmpty(session.Token)) StartCoroutine(LoadProfile(session,++accountRequest));
                return;
            }
            RefreshAccount();
            if (!EventSystem.current) return;
            var first = continueButton && continueButton.IsInteractable() ? continueButton :
                Array.Find(GetComponentsInChildren<Button>(), button => button.IsInteractable());
            if (first) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        static string CheckpointTitle(string act, string task)
        {
            if (!SaveSystem.IsAct(act)) return "Checkpoint";
            string title = $"Act {ActNames.Numeral(ActNames.Of(act))}";
            if (string.IsNullOrWhiteSpace(task)) return title;
            string line = task.Replace('\n', ' ').Replace('\r', ' ').Replace('<', '‹').Replace('>', '›').Trim();
            return title + " · " + (line.Length > 42 ? line.Substring(0, 41) + "…" : line);
        }

        private void CheckContinueState()
        {
            var saveSystem = FindAnyObjectByType<SaveSystem>();
            bool localValid = saveSystem && saveSystem.TryPreviewSlot(saveSystem.CurrentSlot, out _);
            bool hasSave = localValid || cloudCheckpoint != null;
            if (continueStatus) continueStatus.text = localValid && cloudCheckpoint != null ? "Local and cloud checkpoints available" :
                localValid ? "Local checkpoint available" : cloudCheckpoint != null ? $"Cloud · {CheckpointTitle(cloudCheckpoint.act, SaveSystem.CloudTask(cloudCheckpoint))}" :
                saveSystem && saveSystem.HasSave ? "Local checkpoint could not be read" : string.Empty;
            if (continueButton)
            {
                continueButton.interactable = hasSave;
            }
        }

        public void StartGame()
        {
            var saveSystem = FindAnyObjectByType<SaveSystem>();
            if (saveSystem != null && saveSystem.HasSave)
            {
                if (confirmNewGameModal)
                {
                    confirmNewGameModal.SetActive(true);
                    return;
                }
            }
            ExecuteStartNew();
        }

        public void ConfirmNewGame()
        {
            if (confirmNewGameModal) confirmNewGameModal.SetActive(false);
            ExecuteStartNew();
        }

        public void CancelNewGame()
        {
            if (confirmNewGameModal) confirmNewGameModal.SetActive(false);
        }

        private void ExecuteStartNew()
        {
            if (setupOpen) return;
            if (!KeeperProfile.Ready) { ShowLogin(); return; }
            setupOpen=true;
            if(menuColumn) menuColumn.SetActive(false);
            DepartureScreen.Show(this);
        }

        internal void ReturnFromSetup()
        {
            setupOpen=false;
            if (menuColumn) menuColumn.SetActive(true);
            if (session && !KeeperProfile.Guest && string.IsNullOrEmpty(session.Token)) SignOut();
            else FocusMenu();
        }

        internal void BeginCampaign()
        {
            root?.SetActive(false);
            if (ActFlowController.Instance) flow = ActFlowController.Instance;
            if (flow) flow.StartNew();
        }

        public void ContinueGame()
        {
            if (ActFlowController.Instance) flow = ActFlowController.Instance;
            if (flow) flow.Continue(() =>
            {
                CheckContinueState();
                if (continueStatus) continueStatus.text = "Could not load the checkpoint. Check Load Game and try again.";
            }, ShowCloudConflict);
        }

        internal void ShowCloudConflict(GameSaveData local, CloudSavePayload remote, Action<bool> resolve)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) { resolve(false); return; }
            conflictPanel = new GameObject("Choose checkpoint", typeof(RectTransform), typeof(Image));
            conflictPanel.transform.SetParent(canvas.transform, false);
            var backdrop = (RectTransform)conflictPanel.transform;
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = Vector2.zero;
            backdrop.offsetMax = Vector2.zero;
            conflictPanel.GetComponent<Image>().color = new Color32(4, 9, 14, 154);
            var frame = new GameObject("Checkpoint panel", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(backdrop, false);
            var rect = (RectTransform)frame.transform;
            rect.sizeDelta = new Vector2(790, 350);
            frame.GetComponent<Image>().color = new Color32(12, 21, 30, 255);
            var description = new GameObject("Checkpoint details", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            description.transform.SetParent(rect, false);
            description.rectTransform.sizeDelta = new Vector2(720, 220);
            description.rectTransform.anchoredPosition = new Vector2(0, 42);
            description.font = ChartTypefaces.Serif;
            description.alignment = TextAnchor.MiddleCenter;
            description.fontSize = 31;
            description.supportRichText = false;
            description.resizeTextForBestFit = true;
            description.resizeTextMinSize = 18;
            description.resizeTextMaxSize = 25;
            description.raycastTarget = false;
            static string Date(string stamp) => DateTimeOffset.TryParse(stamp, out var value) ? value.ToLocalTime().ToString("g") : "Unknown time";
            description.text = $"CHOOSE A CHECKPOINT\n\nLocal · {CheckpointTitle(local.act, local.mission?.task)} · {Date(local.updatedAt)}\n" +
                $"Cloud · {CheckpointTitle(remote.act, SaveSystem.CloudTask(remote))} · {Date(remote.updatedAt)}";
            Button Choice(string title, float x, bool useCloud)
            {
                var node = DefaultControls.CreateButton(default);
                node.name = title;
                node.transform.SetParent(rect, false);
                var place = (RectTransform)node.transform;
                place.sizeDelta = new Vector2(255, 55);
                place.anchoredPosition = new Vector2(x, -115);
                var label = node.GetComponentInChildren<Text>();
                label.text = title;
                label.font = description.font;
                label.fontSize = 28;
                label.color = new Color32(23, 29, 35, 255);
                var button = node.GetComponent<Button>();
                button.onClick.AddListener(() =>
                {
                    if (!conflictPanel) return;
                    Destroy(conflictPanel);
                    conflictPanel = null;
                    resolve(useCloud);
                });
                return button;
            }
            var keep = Choice("Keep local", -145, false);
            var use = Choice("Use cloud", 145, true);
            keep.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = use };
            use.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = keep };
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(keep.gameObject);
        }

        public void ShowChapterSelect()
        {
            if (chapterSelect)
            {
                chapterSelect.Open();
            }
        }

        public void ShowLoadGame()
        {
            if (saveLoad)
            {
                saveLoad.Open(false);
            }
        }

        public void ShowSettings()
        {
            if (settingsMenu)
            {
                settingsMenu.Open();
            }
        }

        public void ShowExtras()
        {
            if (extrasPanel) extrasPanel.SetActive(true);
        }

        public void CloseExtras()
        {
            if (extrasPanel) extrasPanel.SetActive(false);
        }

        public void ShowCredits()
        {
            if (creditsPanel) creditsPanel.SetActive(true);
        }

        public void CloseCredits()
        {
            if (creditsPanel) creditsPanel.SetActive(false);
        }

        KeeperAccount gate;
        internal bool AccountBusy => authenticating;

        void ConfigureGate()
        {
            if(!loginPanel) return;
            gate=loginPanel.AddComponent<KeeperAccount>();
            gate.Build(this,usernameInput,passwordInput,connectionStatus);
            if(menuColumn)
            {
                accountName=DeviceSkin.Label(DeviceSkin.Rect(menuColumn.transform,"Keeper identity",new(0,.5f),new(0,.5f),
                    new(85,-384),new(680,-337)),"",18,DeviceSkin.Brass);
                accountName.supportRichText=false;
            }
        }

        void RefreshAccount()
        {
            if(accountName) accountName.text=KeeperProfile.Guest?"Offline guest":
                $"{KeeperProfile.Account}   /   {profileNotice ?? "Signed in"}";
        }

        void FocusMenu()
        {
            if(!EventSystem.current || !menuColumn) return;
            var button=continueButton && continueButton.IsInteractable()?continueButton:menuColumn.transform.Find("NEW GAME")?.GetComponent<Button>();
            if(button) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        public void PlayOffline()
        {
            accountRequest++;
            session?.SignOut();
            authenticating=false;
            KeeperProfile.Enter(null,null);
            CloseLogin();
        }

        public void SignOut()
        {
            accountRequest++;
            session?.SignOut();
            KeeperProfile.Reset();
            authenticating=false;
            if(gate) gate.ClearSecrets();
            CheckContinueState();
            ShowLogin();
            if(connectionStatus) connectionStatus.text="Signed out. Sign in or continue as a guest.";
        }

        public void CloseLogin()
        {
            if(authenticating || !KeeperProfile.Ready) return;
            if(gate) gate.ClearSecrets();
            if(loginPanel) loginPanel.SetActive(false);
            if(menuColumn) menuColumn.SetActive(true);
            RefreshAccount();
            CheckContinueState();
            FocusMenu();
        }

        System.Collections.IEnumerator LoadProfile(AuthClient auth, int request)
        {
            authenticating=true;
            connectionStatus.text="Loading your profile…";
            KeeperProfile profile=null;
            yield return KeeperProfileClient.Exchange(auth,null,result=>profile=result);
            if(!this || accountRequest!=request) yield break;
            authenticating=false;
            if(!auth || string.IsNullOrEmpty(auth.Token))
            {
                KeeperProfile.Reset();
                ShowLogin();
                connectionStatus.text="Session expired. Please sign in again.";
                yield break;
            }
            KeeperProfile.Enter(auth.Username,profile);
            profileNotice=profile==null?"Cached preferences":"Profile loaded";
            CloseLogin();
        }

        public void SetPasswordVisible(bool visible)
        {
            if(gate) gate.Reveal(visible);
        }

        public void ShowLogin()
        {
            if(!loginPanel || !gate) return;
            if(menuColumn) menuColumn.SetActive(false);
            loginPanel.SetActive(true);
            gate.Present(false,KeeperProfile.Ready && session && !string.IsNullOrEmpty(session.Token));
        }

        public void Login()
        {
            Authenticate(false);
        }

        public void Register()
        {
            Authenticate(true);
        }

        const string NoServer = "No connection to the server. You can still play offline. Your game is saved on this computer.";

        private void Authenticate(bool register)
        {
            if (authenticating || !gate || gate.Creating!=register) return;
            connectionStatus.color=DeviceSkin.Error;
            var auth = FindAnyObjectByType<AuthClient>();
            if (!auth || !networkConfig || !networkConfig.Enabled)
            {
                if (connectionStatus) connectionStatus.text = NoServer;
                return;
            }
            string username = usernameInput ? usernameInput.text.Trim() : string.Empty;
            string password = passwordInput ? passwordInput.text : string.Empty;
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                if (connectionStatus) connectionStatus.text = "Enter a username and password.";
                return;
            }
            if (username.Length > 64 || string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128 || System.Text.Encoding.UTF8.GetByteCount(password)>72)
            {
                if (connectionStatus) connectionStatus.text = "Use at least 8 non-blank password characters and at most 72 UTF-8 bytes.";
                return;
            }
            if(register && !gate.Matches)
            {
                connectionStatus.text="The passwords do not match. Enter them again.";
                return;
            }
            connectionStatus.color=DeviceSkin.Brass;
            authenticating = true;
            if (connectionStatus) connectionStatus.text = register ? "Creating account…" : "Signing in…";
            int request=++accountRequest;
            Action<AuthClient.SignInResult> completed = result =>
            {
                if (!this || request!=accountRequest) return;
                authenticating = false;
                CheckContinueState();
                gate.ClearSecrets();
                if (result == AuthClient.SignInResult.Success)
                {
                    StartCoroutine(LoadProfile(auth,request));
                    return;
                }
                if (!connectionStatus) return;
                connectionStatus.color=DeviceSkin.Error;
                connectionStatus.text = result switch
                {
                    AuthClient.SignInResult.Success => $"Signed in as {auth.Username} · cloud sync available",
                    AuthClient.SignInResult.Duplicate => "That username is already registered.",
                    AuthClient.SignInResult.Unavailable => NoServer,
                    _ when register => "Registration was rejected. Check your details and retry.",
                    _ => "Sign-in was rejected. Check your username and password."
                };
            };
            auth.SignIn(networkConfig, username, password, register, completed);
        }

        public void SetReducedStorm(bool value)
        {
            options.reducedStorm = value;
            GameSettingsManager.Instance?.UpdateOptions(o => o.reducedStorm = value);
            flow?.ApplyOptions(options);
        }

        public void SetDisableBob(bool value)
        {
            options.disableBobAndFov = value;
            GameSettingsManager.Instance?.UpdateOptions(o => o.disableBobAndFov = value);
            flow?.ApplyOptions(options);
        }

        public void SetSensitivity(float value)
        {
            options.sensitivity = value;
            GameSettingsManager.Instance?.UpdateOptions(o => o.sensitivity = value);
            flow?.ApplyOptions(options);
        }

        public void SetVolume(float value)
        {
            options.volume = value;
            AudioListener.volume = value;
            GameSettingsManager.Instance?.UpdateOptions(o => o.volume = value);
            flow?.ApplyOptions(options);
        }

        public void SetRenderScale(float value)
        {
            options.renderScale = Mathf.Clamp(value, 0.7f, 1f);
            GameSettingsManager.ApplyRenderScale(options.renderScale);
            GameSettingsManager.Instance?.UpdateOptions(o => o.renderScale = options.renderScale);
            flow?.ApplyOptions(options);
        }

        public void SetTelemetryEnabled(bool value)
        {
            options.telemetryEnabled = value;
            GameSettingsManager.Instance?.UpdateOptions(o => o.telemetryEnabled = value);
            flow?.ApplyOptions(options);
        }

        public void Quit()
        {
            Application.Quit();
        }
    }
}
