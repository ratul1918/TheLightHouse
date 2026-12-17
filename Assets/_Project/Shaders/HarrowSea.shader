Shader "TheLightHouse/Harrow Sea"
{
    Properties
    {
        [NoScaleOffset] _Bed("Coastal elevation", 2D) = "black" {}
        [NoScaleOffset] _Ripples("Capillary waves", 2D) = "gray" {}
        _MeanTide("Mean tide", Float) = -.55
        _BedSpan("Survey span", Float) = 100
        _Whitewater("Breakers", Range(0,1)) = .78
        _Shelter("Sheltered swell", Range(.05,.45)) = .22
        _DeepColor("Deep Sea Color", Color) = (0.02, 0.055, 0.095, 1.0)
        _ShallowColor("Shallow Water Color", Color) = (0.045, 0.115, 0.165, 1.0)
        _FoamColor("Sea Foam Color", Color) = (0.58, 0.68, 0.74, 1.0)
        _WaveHeight("Wave Amplitude", Range(0.0, 1.2)) = 0.22
        _WaveSpeed("Wave Speed", Range(0.1, 3.0)) = 0.95
        _FoamDistance("Shore Foam Range", Range(0.1, 3.0)) = 0.85
        _Smoothness("Surface Smoothness", Range(0.5, 0.99)) = 0.92
    }
    SubShader
    {
        Tags 
        { 
            "RenderPipeline" = "UniversalPipeline" 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _COASTAL_SURF
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                float _WaveHeight;
                float _WaveSpeed;
                float _FoamDistance;
                float _Smoothness;
                float _MeanTide, _BedSpan, _Whitewater, _Shelter;
            CBUFFER_END
            #if defined(_COASTAL_SURF)
                TEXTURE2D(_Bed);
                SAMPLER(sampler_Bed);
                TEXTURE2D(_Ripples);
                SAMPLER(sampler_Ripples);
            #endif
            float _CampaignSeaState;
            float4 _FarewellSubmersion;
            float4 _FerryKeel; // World centre XZ and unit bow direction XZ

            void GerstnerWave(float2 dir, float steepness, float wavelength, float speed, float3 pos, inout float3 offset, inout float3 normal)
            {
                float k = 2.0 * PI / wavelength;
                float c = sqrt(9.8 / k) * speed;
                float2 d = normalize(dir);
                float f = k * (dot(d, pos.xz) - c * _Time.y);
                float a = steepness / k;

                offset.x += d.x * (a * cos(f));
                offset.y += a * sin(f);
                offset.z += d.y * (a * cos(f));

                normal.x -= d.x * (steepness * sin(f));
                normal.y -= steepness * cos(f);
                normal.z -= d.y * (steepness * sin(f));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);

                float3 waveOffset = float3(0, 0, 0);
                float3 waveNormal = float3(0, 1, 0);

                float amp = _WaveHeight * (1.0 + _CampaignSeaState);
                float spd = _WaveSpeed;
                // Primary rolling North Atlantic swell
                GerstnerWave(float2(0.82, 0.48), amp * 0.70, 24.0, spd * 0.82, worldPos, waveOffset, waveNormal);
                // Crossing choppy storm swell
                GerstnerWave(float2(-0.52, 0.85), amp * 0.40, 14.0, spd * 1.05, worldPos, waveOffset, waveNormal);
                // High frequency water texture
                GerstnerWave(float2(0.38, -0.92), amp * 0.20, 6.0, spd * 1.35, worldPos, waveOffset, waveNormal);

                #if defined(_COASTAL_SURF)
                // Break up the swell offshore. Keep the sheltered dock below the deck in a storm.
                float2 fieldUV = worldPos.xz / _BedSpan + .5;
                float bed = SAMPLE_TEXTURE2D_LOD(_Bed, sampler_Bed, fieldUV, 0).r;
                float cove = smoothstep(7, 18, length(worldPos.xz - float2(-4,-30)));
                float energy = lerp(_Shelter, 1, cove * (1 - smoothstep(.04,.73,bed)));
                waveOffset *= energy;
                #endif
                worldPos += waveOffset;
                output.worldPos = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Match the taper of the clinker hull. A swell outside the boat
                // must never wash across the dry sole boards inside it.
                float2 keel = input.worldPos.xz - _FerryKeel.xy;
                if (dot(keel,keel)<7.2 && dot(_FerryKeel.zw,_FerryKeel.zw)>.9)
                {
                    float along = dot(keel,_FerryKeel.zw);
                    float beam = abs(dot(keel,float2(_FerryKeel.w,-_FerryKeel.z)));
                    float station = saturate(along/5.36+.5);
                    float width = lerp(.51,.028,station)+.83*pow(saturate(sin(station*PI)),.78);
                    clip(max(abs(along)-2.58,beam-width*.71));
                }
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);

                // Sample scene depth safely
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float surfaceDepth = input.screenPos.w;
                float waterDepth = sceneDepth - surfaceDepth;

                // Handle skybox or missing depth
                if (sceneDepth > 300.0 || rawDepth <= 0.00001 || waterDepth < 0.0)
                {
                    waterDepth = 20.0;
                }

                // Surface normal from high-frequency wave ripple superposition
                float t = _Time.y * _WaveSpeed;
                float u1 = input.worldPos.x * 0.42 + input.worldPos.z * 0.26 + t * 0.70;
                float v1 = input.worldPos.z * 0.52 - input.worldPos.x * 0.20 + t * 0.88;
                float u2 = input.worldPos.x * 1.35 - input.worldPos.z * 0.85 - t * 1.15;
                float v2 = input.worldPos.z * 1.55 + input.worldPos.x * 0.68 + t * 1.02;

                float chop = 1.0 + _CampaignSeaState * 0.65;
                float3 n = normalize(float3(
                    -(sin(u1) * 0.10 + sin(u2) * 0.04) * chop,
                    1.0,
                    -(cos(v1) * 0.10 + cos(v2) * 0.04) * chop
                ));

                #if defined(_COASTAL_SURF)
                float2 p = input.worldPos.xz;
                half4 chopA = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p * float2(.072,.127) + t*float2(.014,-.027));
                half4 chopB = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p.yx * float2(.233,-.154) + t*float2(.019,.022));
                half2 slope = chopA.rg + chopB.gr - 1;
                n = normalize(n + float3(slope.x,0,slope.y) * (.31 * chop));
                float bed = SAMPLE_TEXTURE2D(_Bed, sampler_Bed, p / _BedSpan + .5).r;
                float localDepth = input.worldPos.y - _MeanTide + 1.6 - 2 * bed;
                float verticalDepth = lerp(2.2, max(0,localDepth),smoothstep(0,.25,bed));
                half4 flecks = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p * .88 + slope * .035 + t * float2(.029,-.041));
                // The world-space field anchors shoals at grazing angles. Camera depth resolves thin objects.
                float contact = min(verticalDepth, waterDepth * .68);
                half grain = chopA.b * .33 + chopB.b * .35 + flecks.b * .32;
                half bubblesMask = saturate(1 - abs(flecks.b - .44) * 6.8);
                half surge = .5 + .5 * sin(1.67*t + .46*p.x + .67*p.y + chopA.a*3);
                float wash = _FoamDistance * (.127 + .16*surge + .098*_CampaignSeaState);
                float edge = contact + (chopA.a - .5)*.068 + (grain-.5)*.19;
                half fringe = 1 - smoothstep(.012, max(.09,wash), edge);
                half lace = 1 - smoothstep(.004,.061,abs(edge - wash*.71));
                half air = smoothstep(.34,.67,grain + .07*fringe + .095*lace + .2*bubblesMask - .14);
                half shoreFoam = saturate((.79*fringe + .55*lace) * air + .074*fringe);
                float depthFade = .17 + .89*smoothstep(.005,.61, min(waterDepth,verticalDepth+.12));
                #else
                // The menu ocean has no island depth field.
                float depthFade = smoothstep(0.04, 0.45, waterDepth);

                float shoreDist = waterDepth / max(0.08, _FoamDistance * (1.0 + _CampaignSeaState * 0.45));
                float shoreFoam = 0.0;
                // Beyond the foam range the original falloff is exactly zero.
                UNITY_BRANCH
                if (shoreDist < 1.0 && surfaceDepth > 1.2)
                {
                    float waveLapping = sin(t * 1.5 + input.worldPos.x * 0.5 + input.worldPos.z * 0.4) * 0.5 + 0.5;
                    float foamNoise = sin(input.worldPos.x * 2.5 + t * 1.2) * cos(input.worldPos.z * 2.5 - t * 0.95);
                    float amount = saturate((1.0 - shoreDist) * (0.75 + 0.35 * waveLapping) * (0.85 + 0.3 * foamNoise));
                    shoreFoam = smoothstep(0.35, 0.85, amount) * depthFade * saturate((surfaceDepth - 1.2) * 0.6);
                }

                #endif

                // Lighting & cold North Atlantic Fresnel reflection
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.worldPos);
                Light mainLight = GetMainLight();

                float NdotV = saturate(dot(n, viewDir));
                float fresnel = pow(1.0 - NdotV, 4.0);

                // Moonlight specular reflection
                float3 halfDir = normalize(viewDir + mainLight.direction);
                float NdotH = saturate(dot(n, halfDir));
                float specular = pow(NdotH, 110.0) * _Smoothness;

                // Optical depth absorption
                #if defined(_COASTAL_SURF)
                half day = saturate(dot(mainLight.color, half3(.23,.68,.09)));
                half3 sky = max(0,SampleSH(half3(0,1,0)));
                half3 shallow = _ShallowColor.rgb * half3(8.4,5.1,3.14) * (.16 + .84*day);
                half3 deep = _DeepColor.rgb * half3(3.9,5.9,4.9) * (.21 + .72*day);
                half3 waterColor = lerp(shallow,deep,smoothstep(.03,1.29,verticalDepth + .31*(chopA.a-.5)));
                half3 reflection = min(sky,half3(.44,.58,.73)) * .5 + half3(.039,.073,.098)*(.27+.73*day);
                half glint = pow(saturate(dot(n,halfDir)), 34) * .094;
                waterColor += reflection * (.1 + .93*fresnel + .10*slope.y) + mainLight.color * (specular*.52 + glint);
                waterColor *= .90 + .18 * chopB.b + .15 * (flecks.b - .5);
                half3 bubbles = _FoamColor.rgb * (.095 + .99*day) * (.46 + .91*grain);
                half3 surfaceColor = lerp(waterColor, bubbles, shoreFoam*_Whitewater);
                #else
                float depthFactor = saturate(waterDepth / 2.8);
                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);
                half3 surfaceColor = lerp(waterColor, _FoamColor.rgb, shoreFoam * 0.65);

                half3 ambientReflection = half3(0.035, 0.065, 0.095) * fresnel;
                surfaceColor += mainLight.color * (specular * (1.0 - shoreFoam * 0.4)) + ambientReflection;

                #endif

                // Additional light illumination (sweeping lighthouse beacon & cottage window glow)
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < pixelLightCount; ++i)
                {
                    Light addLight = GetAdditionalLight(i, input.worldPos);
                    float3 addHalf = normalize(viewDir + addLight.direction);
                    float addNdotH = saturate(dot(n, addHalf));
                    float addSpec = pow(addNdotH, 75.0) * _Smoothness;
                    float addDiffuse = saturate(dot(n, addLight.direction));
                    surfaceColor += addLight.color * (addLight.distanceAttenuation * (addDiffuse * 0.35 + addSpec * 1.9));
                }
                #endif

                // Alpha blending: transparent at rock contact, opaque in deep water
                float alpha = saturate(depthFade * 0.95 + shoreFoam * 0.5);
                if (_FarewellSubmersion.w > 0.0)
                {
                    float fromCrane = distance(input.worldPos.xz, _FarewellSubmersion.xy);
                    float mask = 1.0 - smoothstep(_FarewellSubmersion.z * 0.35, _FarewellSubmersion.z, fromCrane);
                    alpha = lerp(alpha, 1.0, mask * _FarewellSubmersion.w);
                }

                return half4(MixFog(surfaceColor, input.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
