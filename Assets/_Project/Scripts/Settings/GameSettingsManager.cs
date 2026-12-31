using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class GameSettingsManager : MonoBehaviour
    {
        internal const int AutomaticQuality = -1;
        const int MediumMemoryMb = 8 * 1024;
        const int HighMemoryMb = 16 * 1024;
        const int MediumGraphicsMemoryMb = 2 * 1024;
        const int HighGraphicsMemoryMb = 6 * 1024;
        static readonly string[] QualityNames = { "Low", "Mac", "PC", "Ultra" };
        internal static readonly string[] QualityLabels = { "Low", "Medium", "High", "Ultra" };

        public static GameSettingsManager Instance { get; private set; }

        [SerializeField] private GameOptionsData currentOptions = new();
        [SerializeField] private AudioMixer gameAudioMixer;

        public GameOptionsData CurrentOptions => currentOptions;

        public event Action<GameOptionsData> OptionsChanged;

        internal static float DuckingDb { get; set; }
        internal static GameOptionsData ActiveAudioOptions { get; private set; } = new();

        internal static void ApplyAudio(GameOptionsData options, AudioMixer mixer = null)
        {
            ActiveAudioOptions = options;
            mixer = mixer ? mixer : Resources.Load<AudioMixer>("GameAudioMixer");
            float master = Mathf.Min(options.volume, options.masterVolume);
            AudioListener.volume = mixer ? 1f : Mathf.Clamp01(master);
            if (!mixer) return;
            float Db(float volume) => volume > 0f ? Mathf.Log10(Mathf.Clamp(volume, .0001f, 1f)) * 20f : -80f;
            float Ducked(float volume) => Mathf.Max(-80f, Db(volume) + DuckingDb - (options.nightListening ? 3f : 0f));
            mixer.SetFloat("MasterVolume", Db(master));
            mixer.SetFloat("VoiceVolume", Db(Mathf.Min(options.voiceVolume, options.dialogueVolume)));
            mixer.SetFloat("RadioVolume", Db(options.radioVolume));
            mixer.SetFloat("SfxVolume", Db(options.sfxVolume));
            mixer.SetFloat("AmbienceVolume", Ducked(options.ambienceVolume));
            mixer.SetFloat("MusicVolume", Ducked(options.musicVolume));
            mixer.SetFloat("UIVolume", Db(options.uiVolume));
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
            LoadFromPrefs();
            DisplayOptions.RestoreSaved();
            ApplyAll(currentOptions);
        }

        private void Start() => ApplyAudio(currentOptions, gameAudioMixer);

        internal void RestoreAudioOptions(GameOptionsData source)
        {
            currentOptions.CopyAudioFrom(source);
            ApplyAudio(currentOptions, gameAudioMixer);
            OptionsChanged?.Invoke(currentOptions);
        }

        public void UpdateAudioOptions(Action<GameOptionsData> mutator)
        {
            mutator(currentOptions);
            ApplyAudio(currentOptions, gameAudioMixer);
            SaveToPrefs();
            var save = FindAnyObjectByType<SaveSystem>();
            if (save)
                save.SetAudioOptions(currentOptions);
            OptionsChanged?.Invoke(currentOptions);
        }

        public void UpdateOptions(Action<GameOptionsData> mutator)
        {
            if (mutator == null) return;
            mutator(currentOptions);
            ApplyAll(currentOptions);
            SaveToPrefs();
            OptionsChanged?.Invoke(currentOptions);
        }

        public void SetOptions(GameOptionsData newOptions)
        {
            if (newOptions == null) return;
            currentOptions = newOptions;
            ApplyAll(currentOptions);
            SaveToPrefs();
            OptionsChanged?.Invoke(currentOptions);
        }

        public void ApplyAll(GameOptionsData options)
        {
            if (options == null) return;

            ApplyAudio(options, gameAudioMixer);

            // Display & Graphics
            int quality = Array.IndexOf(QualitySettings.names, QualityNames[ResolveQuality(options.qualityPreset)]);
            if (quality >= 0 && QualitySettings.GetQualityLevel() != quality)
                QualitySettings.SetQualityLevel(quality, true);

            QualitySettings.vSyncCount = options.vSync ? 1 : 0;
            Application.targetFrameRate = options.frameRateLimit > 0 ? options.frameRateLimit : -1;

            ApplyRenderScale(options.renderScale);

            var activeScene = SceneManager.GetActiveScene();
            bool titleScreen = false;
            foreach (var camera in FindObjectsByType<Camera>())
            {
                if (camera.TryGetComponent<MenuCameraController>(out _))
                {
                    titleScreen |= camera.gameObject.scene == activeScene;
                    continue;
                }

                camera.fieldOfView = options.fov;
            }

            if (!titleScreen && !FindAnyObjectByType<AtmosphereController>())
                RenderSettings.ambientLight = Color.white * Mathf.Clamp(options.brightness, 0.2f, 2.0f);

            // Player / Camera options
            var controller = FindAnyObjectByType<FirstPersonController>();
            if (controller)
            {
                controller.ApplyOptions(
                    options.sensitivity,
                    options.disableBobAndFov || !options.cameraBob || options.motionSicknessReduction,
                    options.invertY);
            }

            // Accessibility
            var accessibility = FindAnyObjectByType<AccessibilityOptions>();
            if (accessibility)
            {
                accessibility.SetReduced(options.reducedStorm);
            }

            var subtitles = FindAnyObjectByType<SubtitleUI>();
            if (subtitles)
            {
                var hudSettings = ScriptableObject.CreateInstance<HudSettings>();
                hudSettings.SetSubtitleBackground(options.subtitleBackgroundOpacity);
                hudSettings.SetSubtitleScale(options.subtitleSize);
                subtitles.ApplySettings(hudSettings);
            }

            // Input binding overrides
            var inputAsset = Resources.Load<UnityEngine.InputSystem.InputActionAsset>("InputSystem_Actions");
            if (inputAsset)
            {
                InputRebindManager.LoadOverrides(inputAsset);
            }
        }

        internal static int ResolveQuality(int preference)
        {
            if (preference >= 0 && preference < QualityNames.Length) return preference;

            bool appleSilicon = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal &&
                SystemInfo.graphicsDeviceVendor.Contains("Apple", StringComparison.OrdinalIgnoreCase);
            return RecommendQuality(appleSilicon, SystemInfo.systemMemorySize, SystemInfo.graphicsMemorySize);
        }

        internal static int RecommendQuality(bool appleSilicon, int memoryMb, int graphicsMemoryMb)
        {
            if (memoryMb >= HighMemoryMb && (appleSilicon || graphicsMemoryMb >= HighGraphicsMemoryMb))
                return 2;
            if (memoryMb >= MediumMemoryMb - 256 && (appleSilicon || graphicsMemoryMb >= MediumGraphicsMemoryMb))
                return 1;
            return 0;
        }

        internal static float RenderScaleCeiling(int quality) => quality switch
        {
            0 => .75f,
            1 => .90f,
            _ => 1f
        };

        /// <summary>The sharpness the player asked for. <see cref="SteadyFrame"/> may go below it for a while, never above.</summary>
        internal static float WantedScale { get; private set; } = 1;

        internal static void ApplyRenderScale(float requestedScale)
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp) return;
            int quality = Array.IndexOf(QualityNames, QualitySettings.names[QualitySettings.GetQualityLevel()]);
            WantedScale = Mathf.Clamp(requestedScale, .7f, RenderScaleCeiling(quality));
            urp.renderScale = WantedScale;
        }

        public void ResetToDefaults()
        {
            currentOptions = new GameOptionsData { qualityPreset = AutomaticQuality };
            var inputAsset = Resources.Load<UnityEngine.InputSystem.InputActionAsset>("InputSystem_Actions");
            if (inputAsset)
            {
                InputRebindManager.ResetAllBindings(inputAsset);
            }
            ApplyAll(currentOptions);
            SaveToPrefs();
            FindAnyObjectByType<SaveSystem>()?.SetAudioOptions(currentOptions);
            OptionsChanged?.Invoke(currentOptions);
        }

        private void SaveToPrefs()
        {
            string json = JsonUtility.ToJson(currentOptions);
            PlayerPrefs.SetString("TheLightHouse_Settings", json);
            PlayerPrefs.Save();
        }

        private void LoadFromPrefs()
        {
            if (PlayerPrefs.HasKey("TheLightHouse_Settings"))
                currentOptions = GameOptionsData.Parse(PlayerPrefs.GetString("TheLightHouse_Settings"));
            else
                currentOptions.qualityPreset = AutomaticQuality;
        }
    }
}
