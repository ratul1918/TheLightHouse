Shader "TheLightHouse/Harrow Flood"
{
    // Seawater standing in the yard. The rooms are cut out of it, and something long lies under the surface.
    Properties
    {
        [NoScaleOffset] _Ripples("Capillary waves", 2D) = "gray" {}
        _Deep("Deep water", Color) = (.010,.019,.024,1)
        _Silt("Silt over the stones", Color) = (.050,.058,.052,1)
        _Foam("Foam", Color) = (.46,.53,.55,1)
        _Murk("How fast it turns opaque", Range(1,8)) = 3.4
        _Chop("Chop", Range(0,2)) = 1
        _Spume("Drifting foam", Range(0,1)) = .55
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-1" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "IslandLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Silt, _Foam;
                half _Murk, _Chop, _Spume;
            CBUFFER_END
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples);
            float4 _FloodRooms[12];   // xMin, zMin, xMax, zMax
            float _FloodRoomCount;
            float4 _FloodBeast;       // x, z, heading (sin, cos)
            float4 _FloodBeastShape;  // presence, half length, half width, speed
            float _CampaignSeaState;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0;
                float4 screen : TEXCOORD1;
                half4 kind : TEXCOORD2;  // depth over the ground, spill, fog, inside a doorway
            };

            // The same swell is worked out in RisingWater.Swell, for whatever floats.
            float Swell(float2 p)
            {
                float t = _Time.y;
                return .55*sin(dot(p,float2(.62,.41)) + t*1.15) + .30*sin(dot(p,float2(-.95,1.30)) - t*1.62) + .15*sin(dot(p,float2(2.1,.7)) + t*2.3);
            }

            // Along the body, across it, and how much of it there is.
            float3 Beast(float2 p)
            {
                float2 d = p - _FloodBeast.xy, bow = _FloodBeast.zw;
                float along = dot(d,bow) / max(.1,_FloodBeastShape.y), side = dot(d,float2(bow.y,-bow.x));
                float tail = saturate(.35 - along*.75);
                side += .62 * tail * sin(along*4.2 + _Time.y*1.5);
                float wide = _FloodBeastShape.z * pow(saturate(1 - along*along), .55) * lerp(1, .22, smoothstep(.15,-1,along));
                return float3(along, side, wide);
            }

            Varyings Vert(float3 positionOS : POSITION, half4 color : COLOR)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(positionOS);
                float depth = color.r * 2;
                p.y += Swell(p.xz) * .055 * saturate(depth * 1.6) * (1 + .5*_CampaignSeaState);
                float3 b = Beast(p.xz);
                p.y += _FloodBeastShape.x * saturate(depth*1.4) * .085 * exp(-b.y*b.y*.8) * exp(-pow(b.x-.62,2)*7);
                o.pos = p;
                o.positionCS = TransformWorldToHClip(p);
                o.screen = ComputeScreenPos(o.positionCS);
                o.kind = half4(depth, color.g, ComputeFogFactor(o.positionCS.z), color.b);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.pos.xz;
                if (i.kind.w < .5h)
                    for (int k = 0; k < (int)_FloodRoomCount; k++)
                    {
                        float4 room = _FloodRooms[k];
                        if (all(p > room.xy) && all(p < room.zw)) discard;
                    }
                // The tower is round.
                if (i.kind.w < .5h && dot(p,p) < 24.5) discard;

                float2 uv = i.screen.xy / i.screen.w;
                float behind = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - i.screen.w;
                float3 view = GetWorldSpaceNormalizeViewDir(i.pos);
                float under = behind * max(.12, view.y);      // straight down, to whatever is there
                float far = smoothstep(6, 60, i.screen.w);

                float t = _Time.y;
                half4 a = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p*float2(.11,.17) + t*float2(.021,-.013));
                half4 b = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p.yx*float2(.31,-.27) + t*float2(-.027,.031));
                half4 c = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p*.83 + (a.rg-.5)*.08 + t*float2(.05,.033));
                half4 d = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p.yx*2.1 - t*float2(.09,-.06));
                half2 slope = ((a.rg-.5)*.55 + (b.gr-.5)*.6 + ((c.rg-.5)*.7 + (d.rg-.5)*.6)*(1-far)) * _Chop * (1 - .5*far);
                slope += float2(i.kind.y * .35, 0) * (c.b - .5);
                // Rings where the rain falls.
                half3 n = normalize(half3(slope.x*.62, 1, slope.y*.62));

                // Long, dark, just below. The moon goes out over it.
                float3 beast = Beast(p);
                half body = _FloodBeastShape.x * smoothstep(1.15, .62, abs(beast.y) / max(.05,beast.z)) * step(abs(beast.x),1);
                float wedge = abs(abs(beast.y) - beast.z - (.62 - beast.x) * .85);
                half wake = _FloodBeastShape.x * _FloodBeastShape.w * smoothstep(.30,.04,wedge) * smoothstep(-1.5,.2,beast.x) * step(beast.x,.72);
                n = normalize(n + half3(beast.y,0,0) * body * .10);

                half grain = a.b*.34 + b.b*.33 + c.b*.33;
                half murk = 1 - exp(-_Murk * max(0, min(under, i.kind.x*1.4)));
                half3 water = lerp(_Silt.rgb, _Deep.rgb, saturate(i.kind.x*1.35));
                water = lerp(water, half3(.0012,.0018,.0022), body*.92);

                half ndv = saturate(dot(n,view));
                half fresnel = .16 + .22*far + (.84 - .22*far) * pow(1-ndv, 4);
                half3 bounce = reflect(-view,n);
                half3 sky = max(0, SampleSH(half3(0,1,0)));
                half3 mirror = max(lerp(unity_FogColor.rgb*.8, sky*1.25, saturate(bounce.y*1.5)), half3(.020,.030,.040)*(.5+n.x*1.6+.5*c.b));

                Light moon = GetMainLight(TransformWorldToShadowCoord(i.pos));
                half3 toMoon = normalize(moon.direction + half3(0,.12,0));
                half3 h = normalize(view + toMoon);
                half ndh = saturate(dot(n,h));
                // A broken path of light, then the hard sparks inside it.
                half path = pow(ndh, 14)*.13 + pow(ndh, 160)*3*smoothstep(.45,.75,d.b*.7+c.b*.5);
                half3 glint = moon.color * moon.shadowAttenuation * path;
                // Every small face turned to the sky's paler side catches a little of it.
                half facet = saturate(dot(n.xz, normalize(half2(moon.direction.xz) + .001h)) * 2.6 + .04);
                mirror += half3(.060,.082,.105) * facet * facet * (.55 + .45*c.b) * (1 + .8*far);
                half3 lit = moon.color * saturate(moon.direction.y) * moon.shadowAttenuation * .5 + sky;

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.pos;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, i.pos, half4(1,1,1,1));
                    half3 fall = l.color * min(l.distanceAttenuation, 3) * l.shadowAttenuation;
                    half3 hl = normalize(view + l.direction);
                    half s = pow(saturate(dot(n,hl)), 90);
                    glint += fall * s * .9;
                    lit += fall * saturate(l.direction.y*.7+.3) * .45;
                LIGHT_LOOP_END
                #endif

                // Foam gathers against anything that stands in the water, runs out at the rim and drifts in torn rafts.
                half surge = .5 + .5*sin(t*1.3 + p.x*.6 + p.y*.45 + a.a*3);
                half lace = smoothstep(.40,.66, grain + .10*surge);
                half contact = smoothstep(.17 + .07*surge, .015, under) * smoothstep(0,.012,under);
                half rim = smoothstep(.15,.02, i.kind.x) * .7;
                float2 torn = p*float2(.055,.12) + t*float2(.011,.004) + slope*.05;
                half raft = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, torn).b*.55 + SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, torn*2.7+.31).b*.45;
                raft = smoothstep(.47,.62,raft) * smoothstep(.40,.60,grain) * _Spume * saturate(i.kind.x*4);
                half foam = saturate((contact*.9 + rim) * lace + raft + i.kind.y*lace + wake*(.35+.65*lace));
                foam *= 1 - body*.7;

                half3 col = water * (.35 + lit*1.6);
                col = lerp(col, mirror, saturate(fresnel) * (1-body*.75)) + glint * (1-body*.6);
                col = lerp(col, _Foam.rgb * (.15 + .11*far + lit*.9), foam);
                half alpha = saturate(max(murk, fresnel*.9) + foam*.6 + body*.4);
                alpha *= smoothstep(0, .035, i.kind.x + i.kind.y);
                col = MixFog(col, InitializeInputDataFog(float4(i.pos,1), i.kind.z));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
