Shader "TheLightHouse/Harrow Rain"
{
    // A streak of falling water. Close to the eye it is out of focus and gone before it can read as a bar.
    Properties
    {
        _BaseColor("Water", Color) = (.65,.8,.85,.35)
        _Near("Gone at, full at (metres)", Vector) = (1.1, 3.2, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _Near;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            V vert(A i)
            {
                V o;
                float3 world = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(world);
                o.color = i.color * _BaseColor;
                o.color.a *= smoothstep(_Near.x, _Near.y, distance(world, _WorldSpaceCameraPos));
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                // Bright along the middle and thin at both ends. Either axis of the quad may be the long one.
                half2 d = abs(i.uv * 2 - 1);
                half4 c = i.color;
                c.a *= (1 - d.y * d.y) * (1 - d.x * d.x);
                c.a *= 1 - .45h * d.y;
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
