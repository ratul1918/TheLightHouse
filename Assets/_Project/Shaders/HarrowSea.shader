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
                half3 swell : TEXCOORD3;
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
            float _CampaignSeaState, _FerrySpeed;
            float4 _CoastalWind;
            float4 _ShoreLantern;
            float4 _FarewellSubmersion;
            // The survey stops 50 m out. Its last row holds a shoal that would otherwise run on to the horizon.
            float InSurvey(float2 uv)
            {
                float2 rim = smoothstep(0, .03, min(uv, 1 - uv));
                return rim.x * rim.y;
            }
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

                // Vertical slope and horizontal compression of this displaced wave.
                normal.xz -= d * (steepness * cos(f));
                normal.y -= steepness * sin(f);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);

                #if defined(_COASTAL_SURF)
                // Carry the outermost ring of the grid out to the haze. Its real edge,
                // 250 m out, showed as a hard line from the lantern gallery.
                bool rim = max(abs(worldPos.x),abs(worldPos.z)) > 249;
                if (rim) worldPos.xz *= 3.6;
                #endif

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
                float bed = SAMPLE_TEXTURE2D_LOD(_Bed, sampler_Bed, fieldUV, 0).r * InSurvey(fieldUV);
                float cove = smoothstep(7, 18, length(worldPos.xz - float2(-4,-30)));
                float energy = lerp(_Shelter, 1, cove * (1 - smoothstep(.04,.73,bed)));
                energy *= rim ? 0 : 1;
                waveOffset *= energy;
                waveNormal = lerp(float3(0,1,0),waveNormal,energy);
                #endif
                output.swell = half3(waveNormal.xz,1-waveNormal.y);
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
                float chop = .72 + _CoastalWind.z * .82;
                half horizon = smoothstep(10,95,surfaceDepth);
                float3 n = normalize(float3(input.swell.x,1-input.swell.z,input.swell.y));

                #if defined(_COASTAL_SURF)
                float2 p = input.worldPos.xz;
                half4 chopA = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p * float2(.072,.127) - _CoastalWind.xy*.035);
                half4 chopB = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p.yx * float2(.233,-.154) + t*float2(.019,.022));

                half2 slope = (chopA.rg-.5) + (chopB.gr-.5)*(1-.78*horizon);
                n = normalize(n + float3(slope.x,0,slope.y) * (.42 * chop * (1-.88*horizon)));
                float bed = SAMPLE_TEXTURE2D(_Bed, sampler_Bed, p / _BedSpan + .5).r * InSurvey(p / _BedSpan + .5);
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
                half backwash = smoothstep(.29,.71,grain) * (1 - smoothstep(.04,.24,abs(edge - wash*1.48)));
                half shoreFoam = saturate((.88*fringe + .61*lace) * air + .105*fringe +
                    backwash * (.11 + .19*_CampaignSeaState) * (1-surge));
                // Measure along the viewing ray so the bed stays legible at boot depth.
                float optical = min(waterDepth,verticalDepth / max(.53,abs(GetWorldSpaceNormalizeViewDir(input.worldPos).y)));
                float depthFade = .09 + .98 * (1-exp2(-1.72*optical));
                half contactLine = (1-smoothstep(.025,.20,waterDepth)) * smoothstep(.006,.037,waterDepth);
                // A second and third line of spent foam ride in over the shelf.
                half swash = .5 + .5 * sin(8.6*verticalDepth - 1.05*t + 2.4*chopA.a + .16*p.x);
                half spent = smoothstep(.80,.97,swash) * (1-smoothstep(.35,1.35,verticalDepth)) * smoothstep(.40,.66,grain);
                shoreFoam = saturate(shoreFoam*.86 + contactLine * (.40+.66*grain) + spent*(.34+.3*_CampaignSeaState));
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
                float fresnel = .0204 + .9796 * pow(1.0 - NdotV, 5.0);

                // Moonlight specular reflection
                float3 halfDir = normalize(viewDir + mainLight.direction);
                float NdotH = saturate(dot(n, halfDir));
                float specular = pow(NdotH, lerp(165,58,_CoastalWind.z)) * _Smoothness;

                // Optical depth absorption
                #if defined(_COASTAL_SURF)
                half day = saturate(dot(mainLight.color, half3(.23,.68,.09)));
                half3 sky = max(0,SampleSH(half3(0,1,0)));
                half3 shallow = _ShallowColor.rgb * half3(8.4,5.1,3.14) * (.16 + .84*day);
                half3 deep = _DeepColor.rgb * half3(3.9,5.9,4.9) * (.21 + .72*day);
                float path = min(waterDepth, verticalDepth / max(.32,NdotV));
                half3 transmission = exp2(-max(.01,path)*float3(1.9,1.05,.83));
                half3 waterColor = lerp(deep * .46,shallow * half3(.65,.86,.92),transmission);
                half shelf = 1-smoothstep(.48,1.6,verticalDepth);
                waterColor += half3(.012,.038,.052)*shelf*(1-day);
                float3 lamp = _ShoreLantern.xyz-input.worldPos;
                float lampDist2=dot(lamp,lamp);
                if (_ShoreLantern.w>0 && lampDist2<324)
                {
                    float3 h=SafeNormalize(viewDir+SafeNormalize(lamp));
                    half streak=pow(saturate(dot(n,h)),70);
                    waterColor+=half3(1,.59,.22)*streak*_ShoreLantern.w*(1-smoothstep(8,324,lampDist2));
                }
                half3 reflected = reflect(-viewDir,n);
                half3 reflection = lerp(unity_FogColor.rgb,sky,saturate(reflected.y*1.6));
                reflection = max(reflection,half3(.025,.043,.056)*(.22+.78*day));
                half glint = pow(saturate(dot(n,halfDir)), 28) * (.055+.09*_CoastalWind.z);
                waterColor = lerp(waterColor,reflection,saturate(fresnel+.06*horizon));
                waterColor += mainLight.color * (specular*.63 + glint);
                waterColor *= 1 + (1-horizon)*(.18*(chopB.b-.5)+.15*(flecks.b-.5));
                // Moonlit spray separates cross-sea crests even outside the beacon sweep.
                half roughSea = smoothstep(.05,.78,_CampaignSeaState);
                half breaker = smoothstep(.065-.036*roughSea,.195-.06*roughSea,input.swell.z+.095*(chopA.a-.5));
                half crest = breaker * smoothstep(-.14,.69,_CampaignSeaState);
                // Torn into streaks along the wind. One soft patch per crest read as mould on the water.
                float2 lee = float2(-.88,.47);
                float2 torn = float2(dot(p,lee)*.16, dot(p,float2(-lee.y,lee.x))*.92);
                half shred = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, torn - t*float2(.05,0)).b;
                half spray = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p*2.3 + slope*.2).b;
                crest *= smoothstep(.44,.72,shred*.62 + spray*.38 + .10*crest);
                shoreFoam = saturate(shoreFoam + crest*(.25+.75*grain)*(1-.55*horizon));
                // Resolve the bow fan and the two diverging shoulders of the stern trail.
                if (_FerrySpeed > .005 && dot(keel,keel)<361)
                {
                    float astern = 2.4-dot(keel,_FerryKeel.zw);
                    float beam = abs(dot(keel,float2(_FerryKeel.w,-_FerryKeel.z)));
                    float band = abs(beam-.36-.31*astern+.36*(flecks.b-.5));
                    half wing = 1-smoothstep(.055,.24+.047*max(0,astern),band);
                    half churn = smoothstep(4.5,5.6,astern)*(1-smoothstep(.28,1.42,beam));
                    half wake = saturate(wing+churn*.61)*smoothstep(-.26,.85,astern)*(1-smoothstep(4,16,astern));
                    shoreFoam = saturate(shoreFoam + wake*_FerrySpeed*(.26+grain));
                }
                waterColor += roughSea * (1-day) * half3(.003,.009,.016) * (.7 + .3*n.y - .55*n.x);
                half3 bubbles = _FoamColor.rgb * (.095 + .99*day + .17*roughSea*(1-day)) * (.46 + .91*grain);
                half3 surfaceColor = lerp(waterColor, bubbles, shoreFoam*_Whitewater);
                // Advect a thin bank of cold vapour along sheltered water.
                half veil = smoothstep(.36,.68,chopA.b*.6+chopB.b*.4)*shelf*smoothstep(3,12,surfaceDepth);
                surfaceColor=lerp(surfaceColor,half3(.17,.235,.26),veil*.19);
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

                half3 seen = MixFog(surfaceColor, input.fogFactor);
                #if defined(_COASTAL_SURF)
                // Meet the sea painted under the skybox horizon in Harrow Storm Sky.
                half far = smoothstep(90,620,surfaceDepth);
                seen = lerp(seen, unity_FogColor.rgb * half3(.70,.76,.82), far);
                alpha = max(alpha, far);
                #endif
                return half4(seen, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
