Shader "TheLightHouse/Local shore ripple"
{
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input { float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 position:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Output Vert(Input i)
            {
                Output o;
                o.position=TransformObjectToHClip(i.vertex.xyz);
                o.uv=i.uv*2-1;
                o.color=half4(i.color.rgb*(.12h+GetMainLight().color*.44h), i.color.a);
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float d=length(i.uv)+.018*sin(i.uv.x*13+i.uv.y*9+_Time.y*4);
                float foam=saturate(1-abs(d-.82)*17)+.34*saturate(1-abs(d-.6)*19);
                return half4(i.color.rgb,i.color.a*foam);
            }
            ENDHLSL
        }
    }
}
