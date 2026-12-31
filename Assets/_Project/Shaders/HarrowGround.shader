Shader "TheLightHouse/Harrow Ground"
{
    Properties
    {
        [NoScaleOffset] _Habitat("Paths, pine stands, foundations", 2D) = "black" {}
        _Coverage("Survey extent (metres)", Float) = 100
        _Tide("Sea level", Float) = -.55
        _Rain("Wet darkening", Range(0,.4)) = .21
        _Scale("Ground tiling per metre", Float) = .5
        _Soil("Rocky mud", 2D) = "white" {}
        [Normal] _SoilN("Soil normal", 2D) = "bump" {}
        _SoilM("Soil mask", 2D) = "white" {}
        _Litter("Forest floor", 2D) = "white" {}
        [Normal] _LitterN("Forest normal", 2D) = "bump" {}
        _LitterM("Forest mask", 2D) = "white" {}
        _Moss("Dry grass and moss", 2D) = "white" {}
        [Normal] _MossN("Moss normal", 2D) = "bump" {}
        _MossM("Moss mask", 2D) = "white" {}
        _Verge("Grass", 2D) = "white" {}
        [Normal] _VergeN("Grass normal", 2D) = "bump" {}
        _VergeM("Grass mask", 2D) = "white" {}
        _Trail("Compacted gravel", 2D) = "white" {}
        [Normal] _TrailN("Gravel normal", 2D) = "bump" {}
        _TrailM("Gravel mask", 2D) = "white" {}
        _Strand("Sand", 2D) = "white" {}
        [Normal] _StrandN("Sand normal", 2D) = "bump" {}
        _StrandM("Sand mask", 2D) = "white" {}
        _Gneiss("Exposed stone", 2D) = "white" {}
        [Normal] _GneissN("Stone normal", 2D) = "bump" {}
        _GneissM("Stone mask", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "IslandLighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Coverage, _Tide, _Rain, _Scale;
            CBUFFER_END
            TEXTURE2D(_Habitat);
            SAMPLER(sampler_Habitat);
            SAMPLER(sampler_Soil);

            struct Vertex { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Pixel
            {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.pos = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            struct Layer { half3 albedo; half3 perturbation; half2 aoGloss; };

            // Shared repeat sampler keeps the seven surface sets below the DX11 sampler limit.
            #define GROUND_LAYER(NAME) \
                TEXTURE2D(NAME); TEXTURE2D(NAME##N); TEXTURE2D(NAME##M); \
                Layer Read##NAME(float2 uv, float2 dx, float2 dy) { \
                    Layer v; \
                    v.albedo = SAMPLE_TEXTURE2D_GRAD(NAME, sampler_Soil, uv, dx, dy).rgb; \
                    v.perturbation = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(NAME##N, sampler_Soil, uv, dx, dy)).xzy; \
                    v.perturbation.y = 0; \
                    v.aoGloss = SAMPLE_TEXTURE2D_GRAD(NAME##M, sampler_Soil, uv, dx, dy).ga; \
                    return v; }
            GROUND_LAYER(_Soil)
            GROUND_LAYER(_Litter)
            GROUND_LAYER(_Moss)
            GROUND_LAYER(_Verge)
            GROUND_LAYER(_Trail)
            GROUND_LAYER(_Strand)
            GROUND_LAYER(_Gneiss)

            Layer Blend(Layer a, Layer b, half weight)
            {
                a.albedo = lerp(a.albedo,b.albedo,weight);
                a.perturbation = lerp(a.perturbation,b.perturbation,weight);
                a.aoGloss = lerp(a.aoGloss,b.aoGloss,weight);
                return a;
            }

            half4 Frag(Pixel i) : SV_Target
            {
                float3 p = i.pos;
                float3 n = normalize(i.normal);
                half3 zone = SAMPLE_TEXTURE2D(_Habitat, sampler_Habitat, p.xz / _Coverage + .5).rgb;
                float2 uv = p.xz * _Scale;
                // Lean the survey samples down the face of a drop, where a flat lookup would smear.
                float2 face = uv + p.y * _Scale * float2(.83,.61) * saturate(3 - 3.2 * n.y);
                half patch = SAMPLE_TEXTURE2D(_Litter, sampler_Soil, face * .174).g;
                half grit = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, face * .33).r;
                // Slow drifts, tens of metres across: where the turf holds, where it has gone to mud.
                half field = SAMPLE_TEXTURE2D_LOD(_Litter, sampler_Soil, uv.yx * .031 + .4, 3).g - SAMPLE_TEXTURE2D_LOD(_Litter, sampler_Soil, uv * .017, 9).g;
                field = clamp(field * 5, -.5, .5);
                half breakup = clamp((patch - .23) * 1.8 + (grit - .1) * 1.2, -.38, .38);
                half track = smoothstep(.07,.91,zone.r + breakup * .48);
                half duff = smoothstep(.08,.88,zone.g + breakup);
                half grass = smoothstep(.01,.51,.40 + breakup * .8 + field) * smoothstep(.45,1.15,p.y - _Tide) * (1 - .9 * track) * (1 - .78 * duff) * (1 - zone.b);
                half height = p.y - _Tide + breakup * .46;
                half sand = 1 - smoothstep(.18,.76,height);
                half wrack = saturate(1 - abs(height - .28 + (grit-.14)*.61) * 3.4) * (1-track);
                half bedrock = max(1 - smoothstep(.56,.88,n.y),
                                   smoothstep(.36,.62,grit) * (1-track) * (1-grass) * .5);

                // Evaluate gradients before non-uniform branches. Most of the island is
                // outside the intertidal strip, the tree stands or the narrow routes.
                float3 dx = ddx(p), dy = ddy(p);
                float2 u = dx.xz * _Scale, v = dy.xz * _Scale;
                Layer ground = Read_Soil(uv * .84, u * .84, v * .84);
                ground.albedo *= lerp(half3(1.30,1.12,.90), half3(1.34,1.36,1.24), saturate(.5 + field));
                UNITY_BRANCH if (duff > .01)
                {
                    Layer litter = Read_Litter(uv + .31, u, v);
                    litter.albedo *= half3(.45,.54,.61);
                    ground = Blend(ground,litter,duff * .88);
                }
                half moss = smoothstep(.02,.31,patch) * saturate(.32 + zone.g * .65) * (1 - zone.b);
                UNITY_BRANCH if (moss > .01)
                {
                    Layer turf = Read_Moss(uv * .76, u * .76, v * .76);
                    turf.albedo *= half3(.52,.62,.69);
                    ground = Blend(ground,turf,moss * .87);
                }
                UNITY_BRANCH if (grass > .01)
                {
                    Layer verge = Read_Verge(uv * .93, u * .93, v * .93);
                    verge.albedo = lerp(verge.albedo,verge.albedo.ggg,.39) * half3(1.12,1.42,.86);
                    ground = Blend(ground,verge,grass);
                }
                half gravel = saturate(track * (.94 - .24 * breakup) + zone.b * .35);
                UNITY_BRANCH if (gravel > .01)
                {
                    Layer road = Read_Trail(uv, u, v);
                    road.albedo = lerp(road.albedo, road.albedo.rrr, .58);
                    ground = Blend(ground,road,gravel);
                }
                UNITY_BRANCH if (sand > .01)
                {
                    Layer beach = Read_Strand(uv * .77, u * .77, v * .77);
                    beach.albedo *= half3(1.36,1.44,1.52) * (1 + .19 * breakup - .10 * wrack);
                    ground = Blend(ground,beach,sand);
                    UNITY_BRANCH if (wrack > .025)
                    {
                        Layer pebbles = Read_Trail(uv * 1.47, u * 1.47, v * 1.47);
                        pebbles.albedo *= half3(.48,.54,.51);
                        ground = Blend(ground,pebbles,wrack * .79);
                    }
                }
                UNITY_BRANCH if (bedrock > .01)
                {
                    Layer rock = Read_Gneiss(p.xz * .42, dx.xz * .42, dy.xz * .42);
                    // The island has no tangents. Rotate steep projection offsets into world axes.
                    UNITY_BRANCH if (n.y < .88)
                    {
                        half3 w = max(abs(n) - .26, 0);
                        Layer x = Read_Gneiss(p.zy * .42, dx.zy * .42, dy.zy * .42);
                        Layer z = Read_Gneiss(p.xy * .42, dx.xy * .42, dy.xy * .42);
                        x.perturbation = x.perturbation.yzx;
                        z.perturbation = z.perturbation.xzy;
                        rock = Blend(Blend(x,rock,w.y/max(.001,w.x+w.y)),z,w.z/(w.x+w.y+w.z));
                    }
                    // Broken faces are paler than the ground above them, and darken toward the weed line.
                    half cut = 1 - smoothstep(.5,.85,n.y);
                    rock.albedo *= lerp(half3(1.26,1.64,2.12), half3(2.35,2.65,2.95), cut) * lerp(1, .62 + .38 * smoothstep(.1,1.5,p.y - _Tide), cut);
                    ground = Blend(ground,rock,bedrock);
                }

                float2 gustUV = float2(p.x*.78+p.z*.63,p.z*.78-p.x*.63);
                half hollow = SAMPLE_TEXTURE2D(_Soil,sampler_Soil,gustUV * .063).g;
                half pools = (1-smoothstep(.085,.26,hollow+breakup*.14)) * saturate(n.y);
                half moisture = pools * saturate(.28 + track*.27 + _GlobalWetness*.58 + sand*.18);
                ground.albedo *= lerp(half3(1.03,1.02,.98),half3(.61,.68,.70),moisture);
                ground.albedo *= lerp(half3(1,1,1),half3(.78,.91,.70),duff*(1-track));
                // Standing water in the lowest hollows, wider once the rain has set in.
                half brim = .66h - .25h * _GlobalWetness;
                half puddle = smoothstep(brim, brim + .11h, moisture) * smoothstep(.93,.985,n.y) * (1 - .6h * grass);
                ground.albedo *= lerp(half3(.42,.38,.31), half3(.62,.56,.46), track) * (1 - .5h * puddle);
                half farField = smoothstep(12,56,distance(p,GetCameraPositionWS()));
                half3 detail = ground.perturbation * (1-.48*farField);
                half3 normal = normalize(n + .66 * (detail - n * dot(n,detail)));
                half film = smoothstep(.19,.69,moisture) * _GlobalWetness * smoothstep(.87,.99,n.y);
                normal = normalize(lerp(normal,half3(0,1,0),max(.74*film,.95h*puddle)));
                // Let the strand retain a shallow wet fringe in existing pebble hollows.
                half recess = saturate((1 - ground.aoGloss.x) * 1.6 + pools * .45);
                half tide = 1 - smoothstep(.035,.41,height - sand * recess * .18);
                half fringe = tide * (1 - tide) * 4 * sand * saturate(n.y);
                ground.albedo *= lerp(half3(1,1,1),half3(.66,.74,.77),tide);
                ground.albedo *= (1 + breakup * .39) * (1 - .24 * tide - _Rain * _GlobalWetness);
                half smoothness = min(.77, .07 + ground.aoGloss.y * .64 + .38 * tide + .13 * fringe * recess + _GlobalWetSmoothnessBoost);
                return IslandLight(i.positionCS,p,normal,ground.albedo,0,min(.94,smoothness+.18*moisture+.12*film+.5h*puddle),lerp(1,ground.aoGloss.x,.4),i.fog);
            }
            ENDHLSL
        }
        // The water and the mist read how far away the ground is.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Coverage, _Tide, _Rain, _Scale;
            CBUFFER_END
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Coverage, _Tide, _Rain, _Scale;
            CBUFFER_END
            struct Pixel { float4 positionCS : SV_POSITION; half3 normal : TEXCOORD0; };
            Pixel Vert(float4 p : POSITION, float3 n : NORMAL)
            {
                Pixel o;
                o.positionCS = TransformObjectToHClip(p.xyz);
                o.normal = TransformObjectToWorldNormal(n);
                return o;
            }
            half4 Frag(Pixel i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
