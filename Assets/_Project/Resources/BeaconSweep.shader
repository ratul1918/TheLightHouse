Shader "TheLightHouse/BeaconSweep"
{
    Properties { _BeamIntensity ("Lamp output", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _BeamIntensity;
            struct Output { float4 clip : SV_POSITION; float3 uv : TEXCOORD0; float2 fade : TEXCOORD1; };
            Output Vert(float3 p : POSITION, float3 uv : TEXCOORD0)
            {
                Output o;
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                float3 axis = TransformObjectToWorldDir(float3(0,0,1));
                float3 eye = GetCameraPositionWS() - origin;
                float3 side = cross(axis,normalize(eye));
                side *= rsqrt(max(dot(side,side),0.00001));
                float3 world = origin + axis*p.z + side*p.x;
                if (uv.z > 0.5)
                    world = origin + mul((float3x3)UNITY_MATRIX_I_V, float3(p.xy,0));
                o.clip = TransformWorldToHClip(world);
                o.uv = uv;
                o.fade = float2(smoothstep(2,9,length(eye)),pow(saturate(dot(axis,normalize(eye))),12));
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float soft = saturate(1-i.uv.x*i.uv.x);
                float mist = soft*soft*(1-i.uv.y)*(1-i.uv.y)/(1+6*i.uv.y);
                float r2 = dot(i.uv.xy,i.uv.xy);
                float lens = .82*exp2(-8*r2) + 2.35*exp2(-75*r2);
                lens += .16*exp2(-19*abs(i.uv.y)-4*i.uv.x*i.uv.x);
                float energy = i.uv.z > .5 ? lens*(.8+3*i.fade.y) : mist*(.64+i.fade.y);
                return half4(half3(1,.81,.51)*energy*i.fade.x*_BeamIntensity,0);
            }
            ENDHLSL
        }
    }
}
