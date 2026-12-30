using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class AtmosphereController : MonoBehaviour
    {
        [SerializeField] AtmosphereSettings settings;
        [SerializeField] Light directionalLight;
        [SerializeField] Material skyboxMaterial;
        [SerializeField] Volume duskVolume, nightVolume, stormVolume, finaleVolume, dawnVolume;
        [SerializeField] StormController stormController;
        [SerializeField] ReferenceRain rain;
        [SerializeField] WindZone wind;
        [SerializeField, Range(0,1)] float skyBounce = .35f;
        [SerializeField,Range(0,.35f)] float nightFill=.18f;
        [SerializeField] Color overcast = new(.87f,.96f,1.10f);
        [SerializeField] Color readingLight = new(1f,.78f,.54f);
        [SerializeField] Color utilityLight = new(.76f,.87f,.92f);
        [SerializeField] Color groundBounce = new(.78f,.72f,.65f);
        [SerializeField] bool enableFog = true;
        [SerializeField] bool limitPointShadowsOnLowerQuality = true;

        static readonly int Exposure = Shader.PropertyToID("_Exposure");
        static readonly int Horizon = Shader.PropertyToID("_SkyHorizonColor");
        static readonly int Zenith = Shader.PropertyToID("_SkyZenithColor");
        static readonly int CloudCoverage = Shader.PropertyToID("_CloudCoverage");
        static readonly int CloudTravel = Shader.PropertyToID("_CloudTravel");
        static readonly int Glow = Shader.PropertyToID("_SunGlowColor");
        static readonly int SunDirection = Shader.PropertyToID("_SunDirection");
        static readonly int MoonDirection = Shader.PropertyToID("_MoonDirection");
        static readonly int MoonVisibility = Shader.PropertyToID("_MoonVisibility");
        static readonly int Flash = Shader.PropertyToID("_LightningIntensity");
        static readonly int SeaState = Shader.PropertyToID("_CampaignSeaState");

        static CampaignAtmospherePreset? departingSky;
        static ActFlowController departingCampaign;
        Material originalSky, sky;
        WetLookController wetLook;
        AtmospherePreset previewFrom, previewTarget, previewDisplayed;
        CampaignAtmospherePreset from, target, displayed;
        readonly float[] fromWeights = new float[5];
        readonly float[] targetWeights = new float[5];
        readonly List<(Light light, LightShadows shadows)> pointShadows = new();
        Volume[] volumes;
        CampaignEnvironmentPhase phase;
        int act;
        int lastQuality = -1;
        float elapsed, duration, cloudTravel;
        static readonly int WindField = Shader.PropertyToID("_CoastalWind");
        [SerializeField, Range(0,.4f)] float gustResponse = .19f;
        [SerializeField, Range(0,.25f)] float squallMist = .09f;
        Vector2 drift;
        internal float Gust { get; private set; }
        bool fading, customSky, dryNight;

        public float FictionalHour => Mathf.Repeat(displayed.hour, 24f);
        internal CampaignEnvironmentPhase Phase => phase;
        static readonly int WindowRain = Shader.PropertyToID("_HarrowWindowRain");

        internal float WindStrength => Mathf.Clamp01(displayed.wind);
        internal float RainIntensity => displayed.rain;
        internal float OceanIntensity => displayed.ocean;
        internal bool IsBlending => fading;

        int highQuality, ultraQuality;

        void Awake()
        {
            if (!settings) return;
            highQuality = System.Array.IndexOf(QualitySettings.names, "PC");
            ultraQuality = System.Array.IndexOf(QualitySettings.names, "Ultra");
            act = gameObject.scene.name switch { "Act1" => 1, "Act2" => 2, "Act3" => 3, "Act4" => 4, "Act5" => 5, _ => 0 };
            if (act > 0)
            {
                if (!TryGetComponent<CoastalWind>(out _)) gameObject.AddComponent<CoastalWind>();
                foreach (var fixture in FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {
                    if (fixture.gameObject.scene != gameObject.scene || fixture.type != LightType.Point) continue;
                    switch (fixture.name)
                    {
                        // The tread edges sit near the falloff of the centreline lamps.
                        // Extend only the existing stair pools, keeping the power state
                        // and the exposure outside the tower unchanged.
                        case "Library Stair Light" when act is 2 or 3 or 5:
                            fixture.range = Mathf.Max(fixture.range, 5.25f);
                            break;
                        case "Upper stair bulkhead light" when act is 2 or 3 or 5:
                            fixture.intensity = Mathf.Max(fixture.intensity, 3.05f);
                            fixture.range = Mathf.Max(fixture.range, 7.95f);
                            break;
                        case "Living Room Bedside Light":
                        case "Keeper Desk Lamp Light":
                        case "Library Desk Light":
                            fixture.color = readingLight;
                            break;
                        case "Archive Workshop Light":
                        case "Secret Room Overhead Light":
                            fixture.color = utilityLight;
                            break;
                    }
                }
            }
            volumes = new[] { duskVolume, nightVolume, stormVolume, finaleVolume, dawnVolume };
            wetLook = GetComponent<WetLookController>();
            if (!TryGetComponent<ThreatLight>(out _)) gameObject.AddComponent<ThreatLight>();
            originalSky = RenderSettings.skybox;
            Material source = skyboxMaterial ? skyboxMaterial : originalSky;
            if (source)
            {
                sky = new Material(source) { name = source.name + " (scene)" };
                customSky = sky.HasProperty(CloudCoverage);
                RenderSettings.skybox = sky;
            }

            if (act == 0 || !settings.HasCampaign)
            {
                act = 0;
                PreviewState(GameState.Dusk);
                FinishTransition();
                return;
            }

            if (!rain) rain = FindAnyObjectByType<ReferenceRain>();
            if (!wind) wind = FindAnyObjectByType<WindZone>();
            if (!stormController) stormController = FindAnyObjectByType<StormController>();
            if (stormController) stormController.BindAtmosphere();
            if (directionalLight) RenderSettings.sun = directionalLight;
            if (limitPointShadowsOnLowerQuality)
                foreach (var light in FindObjectsByType<Light>())
                    if (light.gameObject.scene == gameObject.scene && light.type == LightType.Point &&
                        light.shadows != LightShadows.None && light.name is not ("Dock Lantern Light" or "Secret Room Overhead Light"))
                        pointShadows.Add((light, light.shadows));

            // Only carry the last visible sky across a live campaign scene change.
            if (act == 2 && departingCampaign && departingCampaign == ActFlowController.Instance &&
                departingSky is { } previous)
            {
                displayed = previous;
                ApplyCampaign(0f, immediate: true);
            }
            else SetPhase(EntryPhase, immediate: true);
            departingSky = null;
            departingCampaign = null;
            if (act == 2)
            {
                SetPhase(CampaignEnvironmentPhase.Sunset, immediate: false);
                // Dialogue can keep Daniel in Act 1 for part or all of sunset.
                duration *= 1f - Mathf.InverseLerp(settings.Campaign(EntryPhase).hour, target.hour, displayed.hour);
            }
        }

        void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.GameStateChanged += StateChanged;
        }

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.GameStateChanged -= StateChanged;
            if (act != 0) GameEvents.RaiseStormAudioChanged(transform, 0f, 0f, 0f, 0f);
        }

        void OnDestroy()
        {
            if (act == 1 && phase == CampaignEnvironmentPhase.Sunset && ActFlowController.Instance)
            {
                departingSky = displayed;
                departingCampaign = ActFlowController.Instance;
            }
            if (act != 0)
            {
                Shader.SetGlobalFloat(SeaState, 0f);
                Shader.SetGlobalVector(WindField, Vector4.zero);
                Shader.SetGlobalFloat(WindowRain, 0f);
            }
            if (sky && RenderSettings.skybox == sky) RenderSettings.skybox = originalSky;
            if (sky) Destroy(sky);
        }

        CampaignEnvironmentPhase EntryPhase => act switch
        {
            1 => CampaignEnvironmentPhase.Arrival,
            2 => CampaignEnvironmentPhase.LateAfternoon,
            3 => CampaignEnvironmentPhase.StormFront,
            4 => CampaignEnvironmentPhase.Investigation,
            _ => CampaignEnvironmentPhase.Predawn
        };

        internal void RestoreCommitted(HashSet<string> flags, bool generatorDead)
        {
            if (act == 0) return;
            CampaignEnvironmentPhase restored = act switch
            {
                1 when flags.Contains("A1-B05") || flags.Contains("A1-B06") => CampaignEnvironmentPhase.LateAfternoon,
                1 when flags.Contains("A1-B04") => CampaignEnvironmentPhase.Daylight,
                1 when flags.Contains("A1-B02") => CampaignEnvironmentPhase.Morning,
                2 when flags.Contains("A2-B03") => CampaignEnvironmentPhase.NightDrizzle,
                2 when flags.Contains("A2-B01") || flags.Contains("A2-B02") => CampaignEnvironmentPhase.Twilight,
                3 when flags.Contains("A3-B09") => CampaignEnvironmentPhase.Investigation,
                3 when generatorDead || flags.Contains("A3-B02") => CampaignEnvironmentPhase.MidnightStorm,
                4 when flags.Contains("A4-B06") => CampaignEnvironmentPhase.Predawn,
                5 when flags.Contains("A5-B04") || flags.Contains("A5-B06") => CampaignEnvironmentPhase.Sunrise,
                5 when flags.Contains("A5-B03") => CampaignEnvironmentPhase.DawnWatch,
                _ => EntryPhase
            };
            if (act == 2 && restored == EntryPhase) return;
            SetPhase(restored, immediate: true);
            if (act == 2 && restored == CampaignEnvironmentPhase.Twilight)
                StartDryNight(immediate:true);
        }

        void Beat(StoryBeatTriggeredEvent beat)
        {
            if(act==2 && beat.Id=="A2-B02")
            {
                StartDryNight(immediate:false);
                return;
            }
            CampaignEnvironmentPhase next = (act, beat.Id) switch
            {
                (1, "A1-B02") => CampaignEnvironmentPhase.Morning,
                (1, "A1-B04") => CampaignEnvironmentPhase.Daylight,
                (1, "A1-B05") => CampaignEnvironmentPhase.LateAfternoon,
                (1, "A1-B06") => CampaignEnvironmentPhase.Sunset,
                (2, "A2-B01") when phase==CampaignEnvironmentPhase.Sunset => CampaignEnvironmentPhase.Twilight,
                (2, "A2-B03") => CampaignEnvironmentPhase.NightDrizzle,
                (3, "A3-B02") => CampaignEnvironmentPhase.MidnightStorm,
                (3, "A3-B09") => CampaignEnvironmentPhase.Investigation,
                (4, "A4-B06") => CampaignEnvironmentPhase.Predawn,
                (5, "A5-B03") => CampaignEnvironmentPhase.DawnWatch,
                (5, "A5-B04") => CampaignEnvironmentPhase.Sunrise,
                _ => phase
            };
            if (next != phase) SetPhase(next, immediate: false);
        }

        void StartDryNight(bool immediate)
        {
            if(dryNight || phase==CampaignEnvironmentPhase.NightDrizzle) return;
            dryNight=true;
            phase=CampaignEnvironmentPhase.Twilight;
            from=displayed;
            target=settings.Campaign(CampaignEnvironmentPhase.NightDrizzle);
            target.rain=target.wetness=0;
            BeginTransition(target.volume,target.light.postProcessWeight,target.transitionSeconds);
            if(immediate) FinishTransition();
        }

        void SetPhase(CampaignEnvironmentPhase next, bool immediate)
        {
            dryNight=false;
            phase = next;
            from = displayed;
            target = settings.Campaign(next);
            BeginTransition(target.volume, target.light.postProcessWeight, target.transitionSeconds);
            if (immediate) FinishTransition();
        }

        void StateChanged(GameStateChangedEvent change)
        {
            if (act == 0) PreviewState(change.Current);
        }

        public void PreviewState(GameState state)
        {
            if (!settings || act != 0) return;
            previewFrom = previewDisplayed;
            previewTarget = settings.For(state);
            BeginTransition(state, previewTarget.postProcessWeight, settings.blendSeconds);
        }

        void BeginTransition(GameState volumeState, float weight, float seconds)
        {
            for (int i = 0; i < volumes.Length; i++)
            {
                fromWeights[i] = volumes[i] ? volumes[i].weight : 0f;
                targetWeights[i] = 0f;
            }

            int index = volumeState switch
            {
                GameState.Night => 1,
                GameState.Storm => 2,
                GameState.Finale => 3,
                GameState.Dawn or GameState.Ending => 4,
                _ => 0
            };
            targetWeights[index] = weight;
            elapsed = 0f;
            duration = seconds;
            fading = true;
        }

        void FinishTransition()
        {
            SetProgress(1f);
            if (act != 0) ApplyCampaign(0f, immediate: true);
        }

        void SetProgress(float amount)
        {
            fading = amount < 1f;
            float t = Mathf.SmoothStep(0f, 1f, amount);
            for (int i = 0; i < volumes.Length; i++)
                if (volumes[i]) volumes[i].weight = Mathf.Lerp(fromWeights[i], targetWeights[i], t);

            if (act != 0) displayed = CampaignAtmospherePreset.Lerp(from, target, t);
            else
            {
                previewDisplayed = AtmospherePreset.Lerp(previewFrom, previewTarget, t);
                ApplyLight(previewDisplayed, stormController ? stormController.FlashIntensity : 0f);
            }
        }

        void Update()
        {
            if (!settings) return;
            if (fading)
            {
                elapsed += Time.deltaTime;
                SetProgress(Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration)));
            }
            if(act==2 && !fading)
            {
                if(phase==CampaignEnvironmentPhase.Sunset) SetPhase(CampaignEnvironmentPhase.Twilight, immediate:false);
                else if(!dryNight && phase==CampaignEnvironmentPhase.Twilight) StartDryNight(immediate:false);
            }
            if (act != 0) ApplyCampaign(Time.deltaTime, immediate: false);
            else if (!fading) ApplyLight(previewDisplayed, stormController ? stormController.FlashIntensity : 0f);
        }

        void ApplyCampaign(float dt, bool immediate)
        {
            int quality = QualitySettings.GetQualityLevel();
            if (quality != lastQuality)
            {
                foreach (var (light, shadows) in pointShadows)
                    if (light) light.shadows = (quality == highQuality || quality == ultraQuality) ? shadows : LightShadows.None;
                lastQuality = quality;
            }

            CampaignAtmospherePreset weather = displayed;
            if (stormController)
            {
                bool actThreeStorm = act == 3 && phase is CampaignEnvironmentPhase.StormFront or CampaignEnvironmentPhase.MidnightStorm;
                stormController.Present(weather.lightning, actThreeStorm, dt);
                float response = stormController.RemoteGain;
                if (actThreeStorm)
                {
                    weather.rain = Mathf.Clamp01(weather.rain * response);
                    weather.wind = Mathf.Clamp01(weather.wind * response);
                }
            }
            float flash = stormController ? stormController.FlashIntensity : 0f;
            Quaternion rotation = Quaternion.Euler(weather.sunAngles.x, weather.sunAngles.y, 0f);
            if (directionalLight) directionalLight.transform.rotation = rotation;
            ApplyLight(weather.light, flash);
            float gustCycle = .66f*Mathf.Sin(Time.time*.81f)+.34f*Mathf.Sin(Time.time*1.47f+.83f);
            Gust = weather.wind * (1+gustResponse*gustCycle);
            Vector2 axis = rain ? rain.Direction : new Vector2(-.88f,.47f);
            drift += axis * (Gust * dt);
            Shader.SetGlobalVector(WindField, new Vector4(drift.x,drift.y,Gust,weather.rain));
            RenderSettings.fogDensity *= 1 + squallMist * weather.rain * Gust;
            cloudTravel += Gust * dt * settings.cloudWindSpeed;
            if (customSky)
            {
                var direction = rotation * Vector3.back;
                sky.SetColor(Horizon, weather.skyHorizon);
                sky.SetColor(Zenith, weather.skyZenith);
                sky.SetFloat(CloudCoverage, weather.clouds);
                sky.SetFloat(CloudTravel, cloudTravel);
                sky.SetColor(Glow, weather.light.directionalLightColor * weather.daylight);
                sky.SetVector(SunDirection, direction);
                sky.SetVector(MoonDirection, direction);
                sky.SetFloat(MoonVisibility, 1f - weather.daylight);
            }

            if (rain) rain.SetWeather(weather.rain, Gust);
            if (wind) wind.windMain = Gust;
            if (wetLook) wetLook.ApplyWeather(weather.wetness, immediate);
            Shader.SetGlobalFloat(WindowRain, weather.rain);
            Shader.SetGlobalFloat(SeaState, Mathf.Lerp(-.68f, .9f, weather.ocean + .12f*(Gust-displayed.wind)));
            GameEvents.RaiseStormAudioChanged(transform, weather.rain, weather.wind, weather.ocean, weather.daylight);
        }

        void ApplyLight(AtmospherePreset preset, float flash)
        {
            RenderSettings.fog = enableFog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = preset.fogColor;
            RenderSettings.fogDensity = preset.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var options = GameSettingsManager.Instance ? GameSettingsManager.Instance.CurrentOptions : null;
            float brightness = options == null ? 1f : Mathf.Clamp(options.brightness, .2f, 2f);
            Color ambient = preset.ambientColor * brightness;
            float night = 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,.35f,preset.ambientColor.maxColorComponent));
            float cold = Mathf.Clamp01(displayed.rain + (1-displayed.daylight)*.55f);
            Color tint = Color.Lerp(Color.white,overcast,cold);
            RenderSettings.ambientSkyColor = ambient * tint * (1+skyBounce);
            RenderSettings.ambientEquatorColor = ambient * Color.Lerp(Color.white,tint,.5f) * (1+skyBounce*.32f+night*nightFill);
            RenderSettings.ambientGroundColor = ambient * Color.Lerp(Color.white,groundBounce,skyBounce)*(1+night*nightFill*.65f);
            if (directionalLight)
            {
                directionalLight.color = Color.Lerp(preset.directionalLightColor, settings.lightningColor, Mathf.Clamp01(flash));
                directionalLight.intensity = preset.directionalLightIntensity + flash;
            }
            if (!sky) return;
            if (sky.HasProperty(Exposure)) sky.SetFloat(Exposure, preset.skyboxExposure);
            if (customSky) sky.SetFloat(Flash, flash * settings.skyFlashScale);
        }
    }
}
