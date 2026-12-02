using System;
using UnityEngine;

namespace TheLightHouse
{
    [Serializable]
    public struct AtmospherePreset
    {
        public Color fogColor;
        [Min(0f)] public float fogDensity;
        public Color ambientColor;
        public Color directionalLightColor;
        [Min(0f)] public float directionalLightIntensity;
        [Min(0f)] public float skyboxExposure;
        [Range(0f,1f)] public float postProcessWeight;

        internal static AtmospherePreset Lerp(AtmospherePreset a, AtmospherePreset b, float t) => new()
        {
            fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
            ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t),
            directionalLightColor = Color.Lerp(a.directionalLightColor, b.directionalLightColor, t),
            directionalLightIntensity = Mathf.Lerp(a.directionalLightIntensity, b.directionalLightIntensity, t),
            skyboxExposure = Mathf.Lerp(a.skyboxExposure, b.skyboxExposure, t),
            postProcessWeight = Mathf.Lerp(a.postProcessWeight, b.postProcessWeight, t)
        };
    }

    [CreateAssetMenu(menuName="The LightHouse/Atmosphere Settings",fileName="AtmosphereSettings")]
    public sealed class AtmosphereSettings : ScriptableObject
    {
        [Min(.01f)] public float blendSeconds=3f;
        public AtmospherePreset dusk;
        public AtmospherePreset night;
        public AtmospherePreset storm;
        public AtmospherePreset finale;
        public AtmospherePreset dawn;
        [SerializeField] CampaignAtmospherePreset[] campaign;
        [Min(0f)] public float cloudWindSpeed = .075f;
        [Range(0f, 1f)] public float skyFlashScale = .28f;
        public Color lightningColor = new(.71f, .83f, 1f);

        internal bool HasCampaign => campaign?.Length == (int)CampaignEnvironmentPhase.Count;
        internal CampaignAtmospherePreset Campaign(CampaignEnvironmentPhase phase) => campaign[(int)phase];

        public AtmospherePreset For(GameState state)
        {
            return state switch
            {
                GameState.Night=>night,
                GameState.Storm=>storm,
                GameState.Finale=>finale,
                GameState.Dawn=>dawn,
                GameState.Ending=>dawn,
                _=>dusk
            };
        }
    }

    public enum CampaignEnvironmentPhase
    {
        Arrival, Morning, Daylight, LateAfternoon, Sunset, Twilight, NightDrizzle,
        StormFront, MidnightStorm, Investigation, Predawn, DawnWatch, Sunrise, Count
    }

    [Serializable]
    public struct CampaignAtmospherePreset
    {
        [Range(0f, 30f)] public float hour;
        [Min(0f)] public float transitionSeconds;
        public GameState volume;
        public Vector2 sunAngles;
        public AtmospherePreset light;
        public Color skyHorizon, skyZenith;
        [Range(0f, 1f)] public float daylight, clouds, rain, wind, ocean, lightning, wetness;

        internal static CampaignAtmospherePreset Lerp(CampaignAtmospherePreset a, CampaignAtmospherePreset b, float t)
        {
            return new CampaignAtmospherePreset
            {
                hour = Mathf.Lerp(a.hour, b.hour, t),
                light = AtmospherePreset.Lerp(a.light, b.light, t),
                sunAngles = new Vector2(Mathf.LerpAngle(a.sunAngles.x, b.sunAngles.x, t), Mathf.LerpAngle(a.sunAngles.y, b.sunAngles.y, t)),
                skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, t),
                skyZenith = Color.Lerp(a.skyZenith, b.skyZenith, t),
                daylight = Mathf.Lerp(a.daylight, b.daylight, t),
                clouds = Mathf.Lerp(a.clouds, b.clouds, t),
                rain = Mathf.Lerp(a.rain, b.rain, t),
                wind = Mathf.Lerp(a.wind, b.wind, t),
                ocean = Mathf.Lerp(a.ocean, b.ocean, t),
                lightning = Mathf.Lerp(a.lightning, b.lightning, t),
                wetness = Mathf.Lerp(a.wetness, b.wetness, t)
            };
        }
    }
}
