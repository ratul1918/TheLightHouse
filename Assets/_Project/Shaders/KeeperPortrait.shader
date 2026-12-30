Shader "TheLightHouse/Keeper Portrait"
{
    Properties
    {
        _BaseMap("Fabric", 2D) = "white" {}
        [Normal][NoScaleOffset] _BumpMap("Folds, used by the body in play", 2D) = "bump" {}
        _Studio("Wardrobe",Range(0,1))=0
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
            float _Studio;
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
                half3 original=cloth*light+edge*half3(.29,.53,.63)+shine*.15;
                half side=saturate(dot(n,normalize(half3(.62,.84,.32)))*.8+.2);
                half3 studio=cloth*(half3(.078,.11,.155)+side*half3(.72,.61,.50));
                studio+=half3(.045,.073,.11)*pow(1-saturate(n.z),3)*saturate(.28-n.x);
                studio+=shine*.032;
                return half4(lerp(original,studio,_Studio),1);
            }
            ENDHLSL
        }
    }
}
