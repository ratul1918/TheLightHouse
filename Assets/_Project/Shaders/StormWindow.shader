Shader "TheLightHouse/Storm Window"
{
    Properties
    {
        _GlassTint ("Glass tint", Color) = (0.32, 0.43, 0.48, 1)
        _Reflectivity ("Dry edge haze", Range(0, 0.3)) = 0.15
        _TrailStrength ("Storm trail visibility", Range(0, 1)) = 0.62
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Window Glass"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlassTint;
                half _Reflectivity;
                half _TrailStrength;
            CBUFFER_END

            float _HarrowWindowRain;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.uv = uv;
                return output;
            }

            float Hash(float value)
            {
                return frac(sin(value * 127.1 + 41.65) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float seed = floor(mul(GetObjectToWorldMatrix(), float4(0, 0, 0, 1)).x * 5.0);
                // Thin moving rivulets on the outside of the pane. Break up vertical
                // repetition independently from the faster falling rain outside.
                float drift = input.uv.y * 1.44 + .09*sin(28*input.uv.y + seed + _Time.y*.39);
                float column = input.uv.x * 39.0 + drift;
                float row = floor(column);
                float offset = lerp(0.13, 0.87, Hash(row + seed));
                float width = max(lerp(.012,.034,Hash(row+13)), fwidth(column)*.26);
                float thread = 1.0 - smoothstep(width, width * 2.7, abs(frac(column) - offset));
                float fall = frac(input.uv.y * 1.8 + _Time.y * lerp(0.16, 0.38, Hash(row)) + Hash(row * 2.4 + seed));
                float stream = smoothstep(.14,.25,fall) * (1-smoothstep(.26,.28+.22*Hash(row+seed+7),fall));
                stream *= .85*(1-saturate(fwidth(column)));
                half rain = saturate(_HarrowWindowRain);
                half trails = thread * stream * smoothstep(0.04, 0.86, rain) * _TrailStrength;
                half grazing = 1.0 - abs(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                half2 frameDistance = min(input.uv, 1.0 - input.uv);
                half border = 1.0 - smoothstep(0.0, 0.13, min(frameDistance.x, frameDistance.y));
                half haze = _Reflectivity * (0.20 + grazing * grazing * 0.65 + border * (0.31 + rain * 0.6));
                float2 grid = input.uv * float2(31, 45);
                float2 cell = floor(grid);
                float key = dot(cell, float2(1, 41)) + seed;
                float2 center = 0.2 + 0.6 * float2(Hash(key), Hash(key + 71));
                float2 drop = (frac(grid) - center) * float2(1.0, .77);
                float bead = (1 - smoothstep(.07, .15, length(drop))) * rain * (.12 + .68 * border);
                bead *= 1 - saturate(fwidth(grid.x) + fwidth(grid.y));
                return half4(_GlassTint.rgb * (0.47 + trails * 0.76 + bead * smoothstep(-.05,.05,drop.y)),
                    saturate(haze + trails + bead));
            }
            ENDHLSL
        }
    }
}
