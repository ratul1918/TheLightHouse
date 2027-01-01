using UnityEngine;

namespace TheLightHouse
{
    [DisallowMultipleComponent, RequireComponent(typeof(CraneAnimation))]
    public sealed class CraneForms : MonoBehaviour
    {
        [SerializeField] private GameObject bossVisual;
        [SerializeField] private SkinnedMeshRenderer[] bossSkins;
        [SerializeField] private ParticleSystem mist;
        [SerializeField] private CraneFormSettings settings;

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private CraneAnimation animationBinding;
        private AccessibilityOptions accessibility;
        private MaterialPropertyBlock properties;
        private Color baseEmission;
        private bool? requestedBoss;
        private float switchAt;
        private float flareAt;
        private bool flaring;
        private float burned;

        public bool IsBoss { get; private set; }

        private void Awake()
        {
            animationBinding = GetComponent<CraneAnimation>();
            if (bossVisual) bossVisual.SetActive(false);
            if (bossSkins == null || bossSkins.Length == 0 || !bossSkins[0]) return;
            var material = bossSkins[0].sharedMaterial;
            if (!material || !material.HasProperty(EmissionColor)) return;
            properties = new MaterialPropertyBlock();
            baseEmission = material.GetColor(EmissionColor);
        }

        private void Start()
        {
            accessibility = FindAnyObjectByType<AccessibilityOptions>();
            RestoreForm();
        }

        private bool ReducedFlashing => (accessibility && accessibility.Reduced) ||
            GameSettingsManager.Instance?.CurrentOptions.reducedFlashing == true;

        private void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.PlayerRespawned += RestoreForm;
        }

        private void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.PlayerRespawned -= RestoreForm;
            requestedBoss = null;
            flaring = false;
            animationBinding.SetFormAnticipation(false);
            SetEmission(1f);
            if (mist) mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Beat(StoryBeatTriggeredEvent beat)
        {
            if (settings && settings.CampaignRevealEnabled && beat.Id == settings.RevealBeat &&
                gameObject.scene.name == settings.RevealScene)
                BeginEncounterReveal();
        }

        private void BeginEncounterReveal()
        {
            if (IsBoss || requestedBoss == true || !RequestBoss(true)) return;
            if (CinematicView.Current) CinematicView.Current.React(settings.RevealBeat,transform,2.6f);
            if (settings.RevealHumGain > 0f)
                GameEvents.RaiseAudioCue(new("crane.hum", transform.position + Vector3.up, settings.RevealHumGain));
        }

        private void RestoreForm()
        {
            var save = FindAnyObjectByType<SaveSystem>();
            bool boss = settings && settings.CampaignRevealEnabled && settings.CanRestoreIn(gameObject.scene.name) &&
                save && save.HasCommittedStoryFlag(settings.RevealBeat);
            if (!RequestBoss(boss, false) && boss) RequestBoss(false, false);
        }

        public bool RequestBoss(bool boss, bool playEffect = true)
        {
            if (!animationBinding || !isActiveAndEnabled || (boss && !CraneAnimation.IsValidVisual(bossVisual)))
                return false;
            if (requestedBoss == boss && playEffect) return true;
            requestedBoss = null;
            animationBinding.SetFormAnticipation(false);
            if (!playEffect || !settings)
            {
                if (mist) mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Apply(boss);
                return true;
            }
            if (IsBoss == boss)
            {
                if (mist) mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return true;
            }

            int particles = ReducedFlashing ? settings.ReducedMistCount : settings.MistCount;
            if (mist && particles > 0)
            {
                mist.Play();
                mist.Emit(particles);
            }
            animationBinding.SetFormAnticipation(true);
            requestedBoss = boss;
            switchAt = Time.time + settings.ConcealmentSeconds;
            return true;
        }

        private void Update()
        {
            if (requestedBoss.HasValue && Time.time >= switchAt)
            {
                Apply(requestedBoss.Value);
                if (IsBoss && settings.FlareSeconds > 0f && settings.FlareMultiplier > 1f && !ReducedFlashing)
                {
                    flareAt = Time.time;
                    flaring = true;
                }
            }

            if (!flaring)
            {
                // The light in his sockets burns up while he is hurting someone, slowly enough not to flash.
                float burn = IsBoss ? animationBinding.Fury : 0;
                if (!Mathf.Approximately(burn, burned)) SetEmission(1 + 1.5f * (burned = burn));
                return;
            }
            if (ReducedFlashing)
            {
                flaring = false;
                SetEmission(1f);
                return;
            }
            float progress = Mathf.Clamp01((Time.time - flareAt) / Mathf.Max(.001f, settings.FlareSeconds));
            SetEmission(Mathf.Lerp(settings.FlareMultiplier, 1f, progress));
            flaring = progress < 1f;
        }

        private void Apply(bool boss)
        {
            requestedBoss = null;
            flaring = false;
            animationBinding.SetFormAnticipation(false);
            IsBoss = animationBinding.SelectVisual(boss ? bossVisual : null);
            SetEmission(1f);
        }

        private void SetEmission(float multiplier)
        {
            if (properties == null) return;
            foreach (var skin in bossSkins)
            {
                if (!skin) continue;
                skin.GetPropertyBlock(properties);
                properties.SetColor(EmissionColor, baseEmission * multiplier);
                skin.SetPropertyBlock(properties);
            }
        }

        [ContextMenu("Preview Boss Form")]
        private void PreviewBoss() => RequestBoss(true);

        [ContextMenu("Preview Normal Form")]
        private void PreviewNormal() => RequestBoss(false);
    }
}
