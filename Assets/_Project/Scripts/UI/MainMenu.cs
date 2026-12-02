using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        private AuthClient session;
        private string checkedCloudToken;
        private bool cloudCheckpoint;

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
                cloudCheckpoint = false;
                var cloud = FindAnyObjectByType<CloudSaveClient>();
                if (cloud && !string.IsNullOrEmpty(token))
                    cloud.GetSave((remote, error) =>
                    {
                        if (!this || !isActiveAndEnabled || checkedCloudToken != token) return;
                        cloudCheckpoint = error == null && remote?.act is "Act1" or "Act2" or "Act3" or "Act4" or "Act5";
                        CheckContinueState();
                    });
            }
            CheckContinueState();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            StudioIntroduction.ShowOnce();
            if (!EventSystem.current) return;
            var first = continueButton && continueButton.IsInteractable() ? continueButton :
                Array.Find(GetComponentsInChildren<Button>(), button => button.IsInteractable());
            if (first) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void CheckContinueState()
        {
            var saveSystem = FindAnyObjectByType<SaveSystem>();
            bool localValid = saveSystem && saveSystem.TryPreviewSlot(saveSystem.CurrentSlot, out _);
            bool hasSave = localValid || cloudCheckpoint;
            if (continueStatus) continueStatus.text = localValid && cloudCheckpoint ? "Local and cloud checkpoints available" :
                localValid ? "Local checkpoint available" : cloudCheckpoint ? "Cloud checkpoint available" :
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
            root?.SetActive(false);
            if (!flow) flow = FindAnyObjectByType<ActFlowController>();
            if (flow) flow.StartNew();
        }

        public void ContinueGame()
        {
            if (!flow) flow = FindAnyObjectByType<ActFlowController>();
            if (flow) flow.Continue(() =>
            {
                CheckContinueState();
                if (continueStatus) continueStatus.text = "No playable checkpoint is available.";
            });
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

        public void PlayOffline()
        {
            SignOut();
            CloseLogin();
        }

        public void SignOut()
        {
            FindAnyObjectByType<AuthClient>()?.SignOut();
            authenticating = false;
            CheckContinueState();
            if (connectionStatus) connectionStatus.text = "Signed out. Local play is available.";
            if (passwordInput) passwordInput.text = string.Empty;
        }

        public void CloseLogin()
        {
            if (passwordInput) passwordInput.text = string.Empty;
            if (loginPanel) loginPanel.SetActive(false);
        }

        public void SetPasswordVisible(bool visible)
        {
            if (!passwordInput) return;
            passwordInput.contentType = visible ? InputField.ContentType.Standard : InputField.ContentType.Password;
            passwordInput.ForceLabelUpdate();
        }

        public void ShowLogin()
        {
            if (loginPanel) loginPanel.SetActive(true);
            var auth = FindAnyObjectByType<AuthClient>();
            if (connectionStatus && !authenticating)
                connectionStatus.text = auth && !string.IsNullOrEmpty(auth.Token)
                    ? $"Signed in as {auth.Username} · cloud sync available" : "Local play available";
            if (EventSystem.current && usernameInput) EventSystem.current.SetSelectedGameObject(usernameInput.gameObject);
        }

        public void Login()
        {
            Authenticate(false);
        }

        public void Register()
        {
            Authenticate(true);
        }

        private void Authenticate(bool register)
        {
            if (authenticating) return;
            var auth = FindAnyObjectByType<AuthClient>();
            if (!auth || !networkConfig || !networkConfig.Enabled)
            {
                if (connectionStatus) connectionStatus.text = "Account service is unavailable. Local play is available.";
                return;
            }
            string username = usernameInput ? usernameInput.text.Trim() : string.Empty;
            string password = passwordInput ? passwordInput.text : string.Empty;
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                if (connectionStatus) connectionStatus.text = "Enter a username and password.";
                return;
            }
            if (username.Length > 64 || password.Length is < 8 or > 128)
            {
                if (connectionStatus) connectionStatus.text = "Use a username of up to 64 characters and a password of 8–128 characters.";
                return;
            }
            authenticating = true;
            if (connectionStatus) connectionStatus.text = register ? "Creating account…" : "Signing in…";
            Action<AuthClient.SignInResult> completed = result =>
            {
                if (!this) return;
                authenticating = false;
                CheckContinueState();
                if (passwordInput) passwordInput.text = string.Empty;
                if (!connectionStatus) return;
                connectionStatus.text = result switch
                {
                    AuthClient.SignInResult.Success => $"Signed in as {auth.Username} · cloud sync available",
                    AuthClient.SignInResult.Unavailable => "Could not reach the account service. Retry or play locally.",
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
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                pipeline.renderScale = options.renderScale;
            }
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
