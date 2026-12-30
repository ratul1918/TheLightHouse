#ifndef HARROW_LIGHTING
#define HARROW_LIGHTING

#pragma target 3.5
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile _ _ADDITIONAL_LIGHTS
#pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
#pragma multi_compile _ _CLUSTER_LIGHT_LOOP
#pragma multi_compile_fragment _ _LIGHT_LAYERS
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float _GlobalWetness;
float _GlobalWetSmoothnessBoost;

half4 IslandLight(float4 positionCS, float3 positionWS, half3 normalWS, half3 albedo,
                  half metal, half smoothness, half ao, half fog)
{
    InputData input = (InputData)0;
    input.positionWS = positionWS;
    input.positionCS = positionCS;
    input.normalWS = normalWS;
    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    input.shadowCoord = TransformWorldToShadowCoord(positionWS);
    input.bakedGI = SampleSH(normalWS);
    half below = saturate((-positionWS.y - 1.2h)*.48h);
    half3 bounce = half3(.019h,.029h,.043h) * (.7h + .3h*normalWS.y);
    input.bakedGI = lerp(input.bakedGI,max(input.bakedGI,bounce),below);
    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    input.shadowMask = 1;
    SurfaceData surface = (SurfaceData)0;
    surface.albedo = saturate(albedo);
    surface.metallic = metal;
    surface.smoothness = smoothness;
    surface.occlusion = ao;
    surface.alpha = 1;
    half3 color = UniversalFragmentPBR(input, surface).rgb;
    // Roll off only the hot end of local lamps, keeping the hue of brass and mortar.
    half peak = max(color.r,max(color.g,color.b));
    half excess = max(0,peak-.68h);
    color *= 1 - .48h*excess/(1+excess);
    return half4(MixFog(color, InitializeInputDataFog(float4(positionWS, 1), fog)), 1);
}
#endif
