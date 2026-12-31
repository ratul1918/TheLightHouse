Shader "TheLightHouse/Maritime Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal][NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _Mask("Metal / AO / unused / smoothness", 2D) = "white" {}
        [NoScaleOffset] _Deposit("Mineral and runoff detail", 2D) = "white" {}
        _BumpScale("Normal strength", Range(0,1)) = .6
        _Smoothness("Smoothness bias + rain override", Range(0,1)) = .3
        _Response("Smoothness range", Range(0,1)) = .65
        _Exposure("Weather exposure", Range(0,1)) = 1
        _Patina("Surface deposits", Range(0,1)) = .25
        _Gain("Reflectance scale", Range(.5,3)) = 1
        [Enum(Mesh,0,Planar,1,Deck,2,Upright,3,Shaft,4,Bark,5,AlongBoard,6)] _Mapping("Mapping", Float) = 0
        _Tide("Salt line height", Float) = -10
        _Variation("Object variation", Range(0,.25)) = 0
        [Enum(None,0,Masonry,1,Stair,2)] _TowerWear("Tower wear", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale, _Smoothness, _Response, _Exposure;
            half _Patina, _Gain, _Mapping, _Tide, _Variation, _TowerWear;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "IslandLighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            TEXTURE2D(_Mask);
            TEXTURE2D(_Deposit);

            struct Vertex
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 board : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 wear : TEXCOORD3;
            };

            // 0 in Act I, 1 by Act V. Set by HarrowDressing for the chapter that is loaded.
            float _HouseDecay;

            Pixel Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.pos = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                float3 n = abs(o.normal);
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                bool joined = (_Mapping == 2 || _Mapping == 6) && v.board.w >= 2;
                if (joined) origin = v.board.xyz;
                float seed = frac(dot(origin, float3(.731, .517, .373)));
                seed = frac(seed * (seed + 13.27));
                float2 uv = v.uv;
                float height = p.y;
                if (_Mapping == 1)
                    uv = n.y > max(n.x,n.z) ? p.xz : float2(n.x > n.z ? p.z : p.x, p.y);
                if (_Mapping == 2)
                    uv = float2(n.y > n.z ? p.z : p.y, n.x > .85 ? p.z : p.x) + seed * float2(.83, .61);
                if (_Mapping == 6)
                    uv = float2(n.y > n.x ? p.x : p.y, n.z > .85 ? p.x : p.z) + seed * float2(.71, .47);
                if (_Mapping == 3 || _Mapping == 5)
                {
                    uv = float2(n.x > n.z ? p.z : p.x, n.y > .85 ? p.z : p.y);
                    if (_Mapping == 5) height -= origin.y;
                }
                o.uv = uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.wear = half4(ComputeFogFactor(o.positionCS.z), height, (seed * 2 - 1) * _Variation,
                               _Mapping == 2 ? (joined ? v.board.w-2 : abs(v.positionOS.z)) : 0);
                return o;
            }

            half4 Frag(Pixel i) : SV_Target
            {
                // Inside the tower the wall is a drum. Flat mapping stretched the stone round it
                // and set the same pale block at every repeat.
                float3 facing = normalize(i.normal);
                float reachXZ = length(i.pos.xz);
                bool drum = _TowerWear > .5h && _TowerWear < 1.5h && _Exposure < .01h && _Mapping == 1 &&
                    reachXZ > 4.2 && reachXZ < 5.8 && abs(dot(facing.xz, i.pos.xz / max(.01, reachXZ))) > .8;
                float2 gx = ddx(i.uv), gy = ddy(i.uv);
                half lime = 0;
                if (drum)
                {
                    float2 out2 = i.pos.xz / reachXZ, round2 = float2(out2.y, -out2.x);
                    float bend = 5.08;
                    gx = float2(dot(ddx(i.pos).xz, round2), ddx(i.pos).y) * _BaseMap_ST.xy;
                    gy = float2(dot(ddy(i.pos).xz, round2), ddy(i.pos).y) * _BaseMap_ST.xy;
                    // A whole number of repeats closes the seam behind the stairs.
                    float turn = atan2(i.pos.x, i.pos.z) / 6.2831853;
                    i.uv = float2(turn * round(6.2831853 * bend * _BaseMap_ST.x), i.pos.y * _BaseMap_ST.y);
                }
                half3 albedo = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv, gx, gy).rgb;
                half4 mask = SAMPLE_TEXTURE2D_GRAD(_Mask, sampler_BaseMap, i.uv, gx, gy);
                half3 detail = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, i.uv, gx, gy));
                if (drum)
                {
                    // Two shifted layings of the same stone, swapped along broad ragged patches.
                    float2 field = float2(atan2(i.pos.x, i.pos.z) * 1.2732395, i.pos.y * .23);
                    half3 patchy = SAMPLE_TEXTURE2D_LOD(_Deposit, sampler_BaseMap, field * .5 + .13, 2).rgb;
                    half3 other = SAMPLE_TEXTURE2D_LOD(_Deposit, sampler_BaseMap, field * .5 + float2(.61,.47), 2).rgb;
                    half grain = dot(albedo, half3(.3,.59,.11));
                    half a = smoothstep(.44h, .5h, saturate(dot(patchy, half3(2,5,1))) + (grain - .3h) * .3h);
                    half b2 = smoothstep(.52h, .58h, saturate(dot(other, half3(2,5,1))) - (grain - .3h) * .3h);
                    float2 one = i.uv + float2(.37,.61), two = float2(-i.uv.x + .19, i.uv.y + .29);
                    albedo = lerp(albedo, SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, one, gx, gy).rgb, a);
                    mask = lerp(mask, SAMPLE_TEXTURE2D_GRAD(_Mask, sampler_BaseMap, one, gx, gy), a);
                    detail = lerp(detail, UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, one, gx, gy)), a);
                    float2 fx = gx * float2(-1,1), fy = gy * float2(-1,1);
                    albedo = lerp(albedo, SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, two, fx, fy).rgb, b2);
                    mask = lerp(mask, SAMPLE_TEXTURE2D_GRAD(_Mask, sampler_BaseMap, two, fx, fy), b2);
                    half3 mirrored = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, two, fx, fy));
                    mirrored.x = -mirrored.x;
                    detail = lerp(detail, mirrored, b2);
                    // The one white block and the orange ones gave every copy away.
                    half tone = dot(albedo, half3(.3,.59,.11));
                    albedo = lerp(albedo, tone * half3(1.02,1,.93), saturate((albedo.r - albedo.b) * 3.4h - .1h) * .8h);
                    albedo *= lerp(1, .21h / max(.21h, tone), .9h);
                    // Old limewash, worn off to waist height by hands and wet coats.
                    half3 coat = SAMPLE_TEXTURE2D_GRAD(_Deposit, sampler_BaseMap, i.uv * .43, gx * .43, gy * .43).rgb;
                    float storey = frac((i.pos.y - .15) / 3.2) * 3.2;
                    lime = smoothstep(.5h, .74h, saturate(dot(coat, half3(2,5,1))) * .62h + saturate(dot(other, half3(2,5,1))) * .5h) *
                        smoothstep(.7, 1.7, i.pos.y < 9.8 ? storey : 3);
                    albedo = lerp(albedo, half3(.40,.385,.33) * (.72h + tone), lime * .55h);
                    detail.xy *= 1 - .45h * lime;
                }

                // Within arm's reach the stone runs out of picture. Lay the same picture over it again, finer.
                float closeness = 1 - smoothstep(.9, 4.2, distance(i.pos, _WorldSpaceCameraPos));
                UNITY_BRANCH if ((_Mapping == 1 || _Mapping == 4) && closeness > .01 && mask.r < .5h)
                {
                    float2 closeUV = i.uv.yx * float2(5.3,-5.3) + .31;
                    float2 cx = gx.yx * float2(5.3,-5.3), cy = gy.yx * float2(5.3,-5.3);
                    half3 speck = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, closeUV, cx, cy).rgb;
                    half3 usual = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 9).rgb;
                    half3 pits = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, closeUV, cx, cy));
                    half tone = dot(speck, half3(.3,.59,.11)) / max(.04h, dot(usual, half3(.3,.59,.11)));
                    albedo *= lerp(1, clamp(tone, .62h, 1.42h), .42h * closeness);
                    detail.xy += half2(-pits.y, pits.x) * .5h * closeness;
                }

                // Projected coordinates and the bevel atlas have different tangent frames.
                float3 n = normalize(i.normal);
                float3 r = cross(ddy(i.pos), n);
                float3 s = cross(n, ddx(i.pos));
                float2 du = gx, dv = gy;
                float3 t = r * du.x + s * dv.x;
                float3 b = r * du.y + s * dv.y;
                float orientation = sign(dot(r, ddx(i.pos)));
                t *= rsqrt(max(dot(t,t), 1e-16));
                b *= rsqrt(max(dot(b,b), 1e-16));
                half3 normalWS = normalize(n + (t * detail.x + b * detail.y) * orientation * _BumpScale);

                float2 streakUV = float2(i.pos.x + i.pos.z * .73, i.pos.y + i.pos.z * .18) * float2(.31,.085);
                if (abs(n.y) > .72) streakUV = i.pos.xz * .19;
                half3 stain = SAMPLE_TEXTURE2D(_Deposit, sampler_BaseMap, streakUV).rgb;
                half crust = saturate(dot(stain, half3(2,5,1)));
                if (_Mapping == 4)
                {
                    // Offset the second course horizontally. Keep the mortar level and use
                    // the same mask for the mineral colour and its surface response.
                    float2 course = i.uv + float2(.47,0);
                    half3 spare = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, course).rgb;
                    half3 alternate = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, course));
                    half3 wash = SAMPLE_TEXTURE2D(_Deposit, sampler_BaseMap,
                        float2(i.pos.z - i.pos.x*.52, i.pos.y)*float2(.119,.16)).rgb;
                    half band = smoothstep(.22,.81,saturate(dot(wash,half3(2,5,1))));
                    albedo = lerp(albedo,spare,band);
                    detail = lerp(detail,alternate,band);
                    normalWS = normalize(n + (t * detail.x + b * detail.y) * orientation * _BumpScale);
                    albedo *= lerp(half3(.74,.83,.84),half3(1.09,1.04,.94),band);
                    // A few pale blocks in the picture marked every repeat around the shaft.
                    half shade = dot(albedo, half3(.3,.59,.11));
                    albedo *= lerp(1, .17h / max(.17h, shade), .86h);
                    albedo *= lerp(half3(.86,.9,.92), half3(1.09,1.08,1.02), crust);
                }
                half damp = 1 - smoothstep(_Tide - .4, _Tide + .42, i.wear.y + .24 * crust);
                half salt = saturate(1 - abs(i.wear.y - _Tide + .24 * crust) * 8);
                half wet = _Exposure * _GlobalWetness;
                half edge = smoothstep(.42,.5,i.wear.w);
                albedo *= _BaseColor.rgb * _Gain * (1 + i.wear.z);
                albedo *= 1 + _Patina * (crust - .5) + .14 * edge;
                albedo *= lerp(half3(1,1,1),half3(.76,.91,.72),damp * crust);
                albedo = lerp(albedo, half3(.45,.43,.36), _Patina * salt * .24);
                half runnels = smoothstep(.22,.85,crust) * (1-abs(n.y));
                albedo *= 1 - .23 * damp - .15 * wet - .14 * runnels * saturate(damp + wet);
                albedo *= lerp(half3(1,1,1),half3(.73,.86,.62),damp * runnels * _Patina);
                // The controller already raises _Smoothness on its explicit renderer list.
                half rainGloss = max(_Smoothness - .3h, _Exposure * _GlobalWetSmoothnessBoost);
                half streak = saturate(wet * runnels * 1.35) * smoothstep(.54,.89,
                    .5+.5*sin(i.pos.y*7.1 + _Time.y*2.6 + crust*17));
                albedo *= 1-.082*streak;
                half lip = 0;
                half tread = 0;
                half gloss = clamp(.14*streak + mask.a * _Response + .045h + rainGloss + .12h * damp, .06h, .79h);
                // World-space salt wash and boot polish reuse the deposit sample.
                // Keep the mortar and wear continuous across the segmented shaft.
                if (_TowerWear > .5h)
                {
                    half mottling = saturate(1.9h * stain.g + .35h * crust);
                    if (_TowerWear < 1.5h)
                    {
                        half runoff = smoothstep(.22h,.72h,mottling) * (1-abs(n.y));
                        albedo *= lerp(half3(1.06,1.035,.99),half3(.78,.86,.87),runoff);
                        half dampCourse = runoff * smoothstep(9.5,19.0,i.pos.y) * saturate(.45h+i.pos.x*.1h);
                        albedo *= lerp(half3(1,1,1),half3(.75,.87,.95),dampCourse);
                        gloss += .064h * runoff + .12h * dampCourse;
                        // Tar and weed under each band, and the sea's reach at the foot of it.
                        half3 fallen = SAMPLE_TEXTURE2D_LOD(_Deposit, sampler_BaseMap, float2(atan2(i.pos.x,i.pos.z) * 1.909859, i.pos.y * .047), 1).rgb;
                        half tar = smoothstep(.34h,.9h,saturate(dot(fallen, half3(2,5,1)))) * (1-abs(n.y)) * saturate(.55h + .45h * _HouseDecay);
                        albedo *= lerp(half3(1,1,1), half3(.40,.42,.38), tar);
                        half foot = _Exposure * (1 - smoothstep(.2,2.6,i.pos.y - 1.3 * crust));
                        albedo *= lerp(half3(1,1,1), half3(.46,.53,.40), foot * .8h);
                        gloss += .1h * tar + .08h * foot;
                    }
                    else
                    {
                        half track = saturate(1.65 - abs(length(i.pos.xz) - 3.94) * 2.48);
                        half polish = track * saturate(n.y) * (.55h+.45h*crust);
                        albedo *= lerp(half3(.82,.75,.68),half3(1.13,1.14,1.13),
                            saturate(.46h + polish - mottling*.38h));
                        // Worn front edge of the 111 treads on the 2.5 turn flight.
                        if(i.pos.y>6.55 && i.pos.y<26.51 && track>.01h && n.y>.65h)
                        {
                            float step = round((i.pos.y-6.55)*(111.0/19.95));
                            float angle = radians(345.0+(step-1.0)*(900.0/111.0));
                            float inset = abs(dot(i.pos.xz,float2(cos(angle),-sin(angle))));
                            half wear = (1.0h-smoothstep(.052,.116,inset))*track;
                            albedo = lerp(albedo,half3(.62,.53,.37),wear*(.83h-.23h*mottling));
                            // Bare metal at the nosing reflects the stairwell even in deep shade.
                            lip = wear * (.93h-.25h*mottling);
                            tread = track * (.48h+.46h*crust+.17h*stain.g);
                            gloss += .09h*wear;
                        }
                        // On ascent the front face hides the top surface. Pick out only
                        // the worn upper bevel of each riser in the same stair annulus.
                        if(i.pos.y>6.55 && i.pos.y<26.51 && track>.01h && abs(n.y)<.14h)
                        {
                            float level = (i.pos.y-6.55)*(111.0/19.95);
                            half rim = 1.0h-smoothstep(.045,.19,abs(level-round(level)));
                            lip = max(lip,track*rim*(.46h-.14h*mottling));
                            tread = track*(.25h+.18h*crust);
                        }
                        gloss += .10h * polish;
                    }
                    gloss = min(.8h,gloss);
                }
                half indoor = step(_Exposure,.01h) * _HouseDecay;
                UNITY_BRANCH if (indoor > .01h)
                {
                    float2 along = float2(i.pos.x + i.pos.z, i.pos.y);
                    half3 broad = SAMPLE_TEXTURE2D(_Deposit, sampler_BaseMap, along * float2(.21,.13) + .37).rgb;
                    half bloom = saturate(dot(broad, half3(2,5,1)));
                    half3 fall = SAMPLE_TEXTURE2D(_Deposit, sampler_BaseMap, along * float2(1.13,.055)).rgb;
                    half run = smoothstep(.3h,.86h,saturate(dot(fall, half3(2,5,1))));
                    half upright = saturate(1 - abs(n.y) * 1.6);
                    // Rain finds the joints first: long runs down walls, rings on boards.
                    half seep = upright * run * (.35h + .65h * bloom) + (1 - upright) * smoothstep(.42h,.8h,bloom) * .8h;
                    albedo *= lerp(half3(1,1,1), half3(.44,.47,.42), saturate(seep * indoor * 1.15h));
                    gloss += .2h * seep * indoor;
                    // Limewash and paper lift away from the damp and leave the brown ground coat.
                    if (_TowerWear < .5h && _Mapping > .5h && _Mapping < 1.5h && upright > .5h)
                    {
                        half scab = bloom * .62h + crust * .38h;
                        half from = lerp(1.02h,.5h,indoor);
                        half bare = smoothstep(from, from + .035h, scab);
                        half curl = smoothstep(from - .06h, from, scab) * (1 - bare);
                        albedo = lerp(albedo, albedo * half3(.42,.36,.30), bare);
                        albedo *= 1 + .5h * curl;
                    }
                    // The night the sea came in. Ground floor and cellar keep its line.
                    if (_HouseDecay > .5h && i.pos.y < 3)
                    {
                        float reach = (i.pos.y > -.3 ? .16 : -4.35) + lerp(-.2,.92,_HouseDecay) + .13 * (bloom - .5) + .03 * sin(along.x * 2.3);
                        half under = 1 - smoothstep(reach - .16, reach, i.pos.y);
                        half line_ = saturate(1 - abs(i.pos.y - reach) * 24) * upright;
                        half weed = under * upright * smoothstep(.3h,.62h,run * .5h + crust * .5h) * smoothstep(reach, reach - .5, i.pos.y);
                        albedo *= lerp(half3(1,1,1), half3(.55,.6,.57), under);
                        albedo = lerp(albedo, half3(.075,.105,.048) * (.6h + crust), weed * .72h);
                        albedo = lerp(albedo, half3(.5,.49,.44), line_ * (.25h + .5h * crust));
                        gloss += .24h * under;
                    }
                    gloss = min(.84h, gloss);
                }
                half4 surface = IslandLight(i.positionCS, i.pos, normalWS, albedo, mask.r, gloss,
                                   lerp(1, mask.g, .42h), i.wear.x);
                surface.rgb=max(surface.rgb,lip*half3(.16h,.13h,.085h)+tread*half3(.042h,.050h,.061h));
                return surface;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
