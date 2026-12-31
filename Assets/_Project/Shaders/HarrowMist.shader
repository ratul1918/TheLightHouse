Shader "TheLightHouse/Harrow Mist"
{
    // Drifting vapour that thins out where it meets land, water or the eye, instead of being sliced by them.
    Properties
    {
        [MainTexture] _BaseMap("Puff", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Soft("Depth softness", Float) = 2.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Soft;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Vertex { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Pixel { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float4 screen : TEXCOORD2; half fog : TEXCOORD3; };
            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.pos = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.screen = ComputeScreenPos(o.positionCS);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Pixel i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.color;
                float raw = SampleSceneDepth(i.screen.xy / i.screen.w);
                float gap = LinearEyeDepth(raw, _ZBufferParams) - i.screen.w;
                // The sea writes no depth, so fade against its mean level as well.
                float over = saturate((i.pos.y + .75) / .8);
                float2 rim = saturate(min(i.uv, 1 - i.uv) * 5);
                c.a *= saturate(gap / _Soft) * smoothstep(.6, 4, i.screen.w) * over * smoothstep(0,1,rim.x) * smoothstep(0,1,rim.y);
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
