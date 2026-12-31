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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _BeamIntensity;
            struct Output { float4 clip : SV_POSITION; float3 uv : TEXCOORD0; float2 fade : TEXCOORD1; float eyeDepth : TEXCOORD2; };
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
                o.eyeDepth = o.clip.w;
                o.fade = float2(smoothstep(2,9,length(eye)),pow(saturate(dot(axis,normalize(eye))),12));
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                // A bell across the shaft, so neither side ever shows a line.
                float soft = saturate(1-i.uv.x*i.uv.x);
                float mist = exp(-5.5*i.uv.x*i.uv.x)*soft*(1-i.uv.y)*(1-i.uv.y)/(1+6*i.uv.y);
                float r2 = dot(i.uv.xy,i.uv.xy);
                float lens = .62*exp2(-9*r2) + 1.1*exp2(-60*r2);
                lens += .10*exp2(-19*abs(i.uv.y)-6*i.uv.x*i.uv.x);
                lens *= saturate(1-r2)*saturate(1-r2);
                float energy = i.uv.z > .5 ? lens*(.8+3*i.fade.y) : mist*(.64+i.fade.y);
                energy *= i.fade.x*_BeamIntensity;
                // Round off the hot middle, and let go where the glow would cut into ironwork or the roof.
                energy = .92*(1-exp(-1.15*energy));
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clip)), _ZBufferParams) - i.eyeDepth;
                energy *= saturate(behind*.8);
                return half4(half3(1,.81,.51)*energy,0);
            }
            ENDHLSL
        }
    }
}
