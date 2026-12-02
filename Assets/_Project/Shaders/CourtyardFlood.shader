Shader "TheLightHouse/Courtyard Flood"
{
    Properties
    {
        _WaterTint ("Shallow water tint", Color) = (.075, .102, .118, .64)
        _RippleTint ("Surface reflection tint", Color) = (.29, .37, .39, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-1" "RenderType"="Transparent" }
        Pass
        {
            Name "Shallow Floodwater"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterTint;
                half4 _RippleTint;
            CBUFFER_END

            float _CampaignSeaState;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                half surge = saturate(0.5 + _CampaignSeaState * 0.45);
                float swell = sin(dot(p, float2(.56, 1.9)) + _Time.y * (1 + 2 * surge));
                float chop = sin(dot(p, float2(1.95, -.70)) - _Time.y * 1.23);
                half grazing = 1.0 - saturate(GetWorldSpaceNormalizeViewDir(input.positionWS).y);
                half glint = pow(saturate(.58 + swell * .23 + chop * .19), 6.0h);
                half2 edge = min(input.uv, 1.0h - input.uv);
                half irregular = (swell * .011h + chop * .007h);
                half depth = smoothstep(.025h, .16h, min(edge.x, edge.y) + irregular);
                half3 color = lerp(_WaterTint.rgb, _RippleTint.rgb, grazing * grazing * (.24 + glint * surge * .48));
                return half4(MixFog(color, input.fog), _WaterTint.a * depth * (.71 + surge * .29));
            }
            ENDHLSL
        }
    }
}
