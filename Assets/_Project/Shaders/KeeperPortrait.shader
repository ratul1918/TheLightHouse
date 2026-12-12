Shader "TheLightHouse/Keeper Portrait"
{
    Properties
    {
        _BaseMap("Fabric", 2D) = "white" {}
        _Dye("Dye",Vector) = (1,1,1,1)
        _Smoothness("Sheen",Range(0,1))=.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _Dye;
            float _Smoothness;
            CBUFFER_END
            struct V {float4 position:SV_POSITION; float2 uv:TEXCOORD0; half3 normal:TEXCOORD1;};
            V vert(float3 pos:POSITION, float3 normal:NORMAL, float2 uv:TEXCOORD0)
            {
                V o;
                o.position=TransformObjectToHClip(pos);
                o.normal=TransformWorldToViewDir(TransformObjectToWorldNormal(normal));
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 n=normalize(i.normal);
                half3 cloth=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_Dye.rgb;
                half key=saturate(dot(n,normalize(half3(-.7,.75,.70)))*.82+.18);
                half edge=pow(1-saturate(n.z),3)*saturate(n.x+.38);
                half3 light=half3(.36,.45,.56)+key*half3(1.62,1.40,1.12);
                half shine=pow(saturate(dot(n,normalize(half3(-.5,.6,1.5)))),30)*_Smoothness;
                return half4(cloth*light+edge*half3(.29,.53,.63)+shine*.15,1);
            }
            ENDHLSL
        }
    }
}
