Shader "TheLightHouse/Lens Shard"
{
    // A splinter of the great lens held to the eye. What it shows is a second picture of the same view.
    Properties
    {
        [HideInInspector] _Through("Second sight", 2D) = "black" {}
        _Tint("Glass", Color) = (.86,1,.95,1)
        _Bend("Bend at the ground edges", Range(0,.2)) = .07
        _Enlarge("Enlarge", Range(.6,1)) = .86
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Through); SAMPLER(sampler_Through);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Bend, _Enlarge;
                float4 _Centre;
                float _Flash, _Sight;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float4 screen : TEXCOORD0; half3 n : TEXCOORD1; float3 os : TEXCOORD2; };
            V Vert(float3 p : POSITION, float3 n : NORMAL)
            {
                V o;
                o.positionCS = TransformObjectToHClip(p);
                o.screen = ComputeScreenPos(o.positionCS);
                o.n = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(n));
                o.os = p;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                half3 n = normalize(i.n);
                float2 at = _Centre.xy + (uv - _Centre.xy) * _Enlarge - n.xy * _Bend;
                half ground = smoothstep(.05,.35,length(n.xy));
                // The bevel pulls the colours apart, as the whole lens does.
                float2 split = n.xy * .0035 + (uv - _Centre.xy) * .010;
                half3 c;
                c.r = SAMPLE_TEXTURE2D(_Through, sampler_Through, saturate(at + split)).r;
                c.g = SAMPLE_TEXTURE2D(_Through, sampler_Through, saturate(at)).g;
                c.b = SAMPLE_TEXTURE2D(_Through, sampler_Through, saturate(at - split)).b;
                c = c * _Tint.rgb * 1.35 + half3(.004,.010,.010);
                // Striae left by the grinding wheel.
                half line_ = .5 + .5*sin(i.os.y*900 + sin(i.os.x*160)*1.4);
                c *= .97 + .03*line_;
                c = lerp(c, dot(c, half3(.3,.5,.2)) * half3(.62,.80,.80), ground * .55);
                half edge = pow(1 - saturate(n.z), 2);
                c += half3(.10,.15,.15) * edge * (.4 + .6*saturate(n.y+.3)) + half3(.05,.07,.07)*ground*saturate(n.y);
                c = lerp(c, half3(1.0,.93,.78)*(1.5 + .5*line_ + 1.6*edge), _Flash * (.55 + .45*(1-ground)));
                return half4(c, max(_Sight, .15 + .85*edge));
            }
            ENDHLSL
        }
    }
}
