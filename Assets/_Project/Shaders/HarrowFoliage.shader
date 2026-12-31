Shader "TheLightHouse/Harrow Foliage"
{
    // Needles and fern. Both sides of a card take the light of the crown they belong to, and nothing on them shines.
    Properties
    {
        [MainTexture] _BaseMap("Card", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Cutoff("Cutoff", Range(0,1)) = .32
        _Smoothness("Smoothness", Range(0,1)) = .08
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff, _Smoothness;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        struct Vertex { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        half Cover(float2 uv)
        {
            // Keep thin needles from dissolving as the picture gets smaller.
            half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a;
            float2 size = fwidth(uv) * 512;
            a *= 1 + .22 * max(0, .5 * log2(max(dot(size,size), 1)));
            return a;
        }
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
            struct Pixel { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; half fog : TEXCOORD3; };
            Pixel Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                o.pos = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Pixel i) : SV_Target
            {
                clip(Cover(i.uv) - _Cutoff);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                // Every point already carries the direction out of its crown, whichever side of the card is seen.
                half3 n = normalize(i.normal + half3(0,.55,0));
                albedo *= 1 - .3h * _GlobalWetness;
                InputData input = (InputData)0;
                input.positionWS = i.pos;
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                // Needles have no shine to speak of, so wrapped light is enough. This is most of the island's overdraw.
                half3 light = SampleSH(n) * .8h;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos));
                light += sun.color * (sun.shadowAttenuation * saturate(dot(n, sun.direction) * .7h + .3h));
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                InputData inputData = input;
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, i.pos, half4(1,1,1,1));
                    light += lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(n, lamp.direction) * .65h + .35h));
                LIGHT_LOOP_END
                #endif
                // Roll off the light, not the picture, so needles near a lamp keep their own shadows and never glow.
                light /= 1 + max(0, Luminance(light) - .3h) * 1.5h;
                half4 lit = half4(MixFog(albedo * light, InitializeInputDataFog(float4(i.pos,1), i.fog)), 1);
                return lit;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Pixel { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 way = normalize(_LightPosition - p);
                #else
                float3 way = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, way)));
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half4 Frag(Pixel i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Pixel { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half4 Frag(Pixel i) : SV_Target { clip(Cover(i.uv) - _Cutoff); return 0; }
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
            #pragma multi_compile_instancing
            struct Pixel { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; };
            Pixel Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Pixel i) : SV_Target { clip(Cover(i.uv) - _Cutoff); return half4(normalize(i.normal),0); }
            ENDHLSL
        }
    }
}
