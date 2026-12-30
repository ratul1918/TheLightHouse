Shader "TheLightHouse/Harrow Storm Sky"
{
    Properties
    {
        _SkyZenithColor("Zenith Dark Slate", Color) = (0.04, 0.065, 0.095, 1.0)
        _SkyHorizonColor("Horizon Fog Charcoal", Color) = (0.05, 0.075, 0.098, 1.0)
        _CloudDarkColor("Cloud Dark Shadow", Color) = (0.02, 0.03, 0.045, 1.0)
        _CloudHighlightColor("Cloud Highlight Slate", Color) = (0.09, 0.13, 0.17, 1.0)
        _MoonGlowColor("Lunar Glow Color", Color) = (0.28, 0.36, 0.45, 1.0)
        _MoonDirection("Moon Direction", Vector) = (-0.55, 0.45, 0.70, 0.0)
        _MoonVisibility("Moon Visibility", Range(0, 1)) = 1
        _SunDirection("Sun Direction", Vector) = (0.85, 0.16, 0.50, 0)
        _SunGlowColor("Solar Glow", Color) = (0, 0, 0, 0)
        _CloudCoverage("Cloud Coverage", Range(0, 1)) = 0.72
        _HeadlandHeight("Headland Height", Range(0, 0.2)) = 0.115
        _CloudTravel("Cloud Travel", Float) = 0
        _WindSpeed("Wind Speed", Range(0.01, 0.5)) = 0.06
        _Exposure("Exposure Boost", Range(0.1, 3.0)) = 1.0
        _LightningIntensity("Lightning Flash Boost", Range(0.0, 5.0)) = 0.0
    }
    SubShader
    {
        Tags 
        { 
            "Queue" = "Background" 
            "RenderType" = "Background" 
            "PreviewType" = "Skybox" 
        }
        Cull Off 
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            TEXTURE2D(_HarrowSkyDensity);
            SAMPLER(sampler_HarrowSkyDensity);
            CBUFFER_START(UnityPerMaterial)
                half4 _SkyZenithColor;
                half4 _SkyHorizonColor;
                half4 _CloudDarkColor;
                half4 _CloudHighlightColor;
                half4 _MoonGlowColor;
                float4 _MoonDirection;
                float _MoonVisibility;
                float4 _SunDirection;
                half4 _SunGlowColor;
                float _CloudCoverage;
                float _CloudTravel;
                float _HeadlandHeight;
                float _WindSpeed;
                float _Exposure;
                float _LightningIntensity;
            CBUFFER_END

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1.0, 0.0));
                float c = hash(i + float2(0.0, 1.0));
                float d = hash(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float total = 0.0;
                float amp = 0.5;
                float freq = 1.0;
                for (int i = 0; i < 4; i++)
                {
                    total += valueNoise(p * freq) * amp;
                    freq *= 2.05;
                    amp *= 0.5;
                }
                return total;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDir = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDir);
                float upFactor = saturate(dir.y);

                // Sky atmospheric gradient
                half3 skyBase = lerp(_SkyHorizonColor.rgb, _SkyZenithColor.rgb, pow(upFactor, 0.65));

                // Volumetric Overcast Storm Cloud projection
                float2 windDir = float2(0.85, 0.52);
                float timeOffset = _Time.y * _WindSpeed + _CloudTravel;
                float2 uv = (dir.xz / max(0.12, dir.y + 0.28)) * 1.8;

                float n1 = fbm(uv + windDir * timeOffset);
                float n2 = fbm(uv * 1.8 - windDir * (timeOffset * 1.35) + float2(1.4, 2.7));
                float cloudNoise = n1 * 0.65 + n2 * 0.35;
                // The source contains only the upper hemisphere. Keep the authored sea and horizon.
                float2 skyUV = float2(atan2(dir.x,dir.z)*0.159155 + .5 + timeOffset*.013,
                    asin(saturate(dir.y))*.63662);
                half3 skies = SAMPLE_TEXTURE2D_LOD(_HarrowSkyDensity,sampler_HarrowSkyDensity,
                    float2(skyUV.x,clamp(skyUV.y,.005,.995)),0).rgb;
                float density = lerp(lerp(skies.r,skies.b,_MoonVisibility),skies.g,smoothstep(.66,.96,_CloudCoverage));
                cloudNoise += (density-.5)*.24*smoothstep(.015,.25,upFactor);
                float cloudEdge = lerp(0.64, 0.16, _CloudCoverage);
                float stormClouds = smoothstep(cloudEdge, cloudEdge + 0.30, cloudNoise);

                // Lunar glow through thin cloud overcast
                float3 moonDir = normalize(_MoonDirection.xyz);
                float moonDot = saturate(dot(dir, moonDir));
                float moonHalo = pow(moonDot, 18.0) * 0.8 + pow(moonDot, 4.0) * 0.35;
                half3 lunarGlow = _MoonGlowColor.rgb * moonHalo * (1.0 - stormClouds * 0.7) * _MoonVisibility;

                float sunDot = saturate(dot(dir, normalize(_SunDirection.xyz)));
                float sunDisc = smoothstep(0.99968, 0.99986, sunDot);
                float sunHalo = pow(sunDot, 16.0) * 0.23 + pow(sunDot, 100.0) * 0.35;

                // Cloud shading: dark heavy storm bellies with slate-blue edge rim
                half3 cloudColor = lerp(_CloudDarkColor.rgb, _CloudHighlightColor.rgb, pow(stormClouds, 1.5));
                cloudColor = lerp(_SkyHorizonColor.rgb * lerp(0.65, 1.08, cloudNoise),
                    cloudColor, _MoonVisibility);
                cloudColor += lunarGlow * (stormClouds * 0.5 + 0.5);

                // Blend sky and clouds
                half3 finalColor = lerp(skyBase, cloudColor, saturate(stormClouds * 1.25) * saturate(upFactor * 3.5 + 0.1));

                // Horizon fog blend: smooth transition into sea-level dense fog
                float horizonFog = pow(1.0 - abs(dir.y), 3.5);
                finalColor *= 1 + (density-.5)*smoothstep(.02,.32,upFactor)*.31;
                finalColor = lerp(finalColor, _SkyHorizonColor.rgb, horizonFog * 0.95);
                finalColor += _SunGlowColor.rgb * (sunHalo + sunDisc * 1.6) *
                    (1.0 - stormClouds * 0.88) * smoothstep(-0.045, 0.035, dir.y);

                // Sample a circle so the headlands join across the skybox seam.
                if (dir.y > -0.04 && dir.y < _HeadlandHeight)
                {
                    float2 coast = normalize(dir.xz) * 5.0;
                    float ridge = valueNoise(coast) * 0.81 + valueNoise(coast * 4.0) * 0.19;
                    float crags = valueNoise(coast * 19.0) * 0.09;
                    float height = _HeadlandHeight * saturate((ridge - 0.41) * 1.6 + crags);
                    float land = (1.0 - smoothstep(height - 0.002, height, dir.y))
                        * smoothstep(0.0, 0.017, height) * smoothstep(-0.04, 0.01, dir.y);
                    // Banks of mist cross the far shore, so it is never one flat cut-out.
                    float bank = valueNoise(coast * 2.3 + float2(timeOffset * 1.7, dir.y * 31));
                    float drift = valueNoise(coast * 6.1 - float2(timeOffset * 2.6, dir.y * 74));
                    float shroud = smoothstep(.22, .74, bank * .68 + drift * .32 + .30 * (1 - dir.y / max(.02, _HeadlandHeight)));
                    land *= 1 - .86 * shroud;
                    half3 slate = lerp(_SkyZenithColor.rgb, dot(_SkyZenithColor.rgb, half3(.3,.5,.2)).xxx, .45) * half3(0.40, 0.45, 0.50);
                    float seaMist = 1 - smoothstep(-.008,.046,dir.y);
                    slate = lerp(slate,_SkyHorizonColor.rgb,.34*seaMist+.11*_CloudCoverage);
                    finalColor = lerp(finalColor, slate, land * (0.47 + ridge * 0.36));
                }

                // The lantern deck looks beyond the finite ocean mesh.
                if (dir.y < 0.0)
                {
                    // The mesh stops just short of the true horizon. Keep that sliver in its haze.
                    float depth = saturate((-dir.y - .035) * 5.0);
                    half3 sea = lerp(unity_FogColor.rgb * half3(.70, .76, .82),
                        _SkyZenithColor.rgb * half3(.09, .16, .24), sqrt(depth));
                    finalColor = lerp(finalColor, sea, smoothstep(0.0, .006, -dir.y));
                }

                // Lightning flash burst
                half3 lightningColor = half3(0.65, 0.78, 0.95) * _LightningIntensity;
                finalColor += lightningColor * (0.4 + stormClouds * 0.6);

                finalColor *= _Exposure;
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
