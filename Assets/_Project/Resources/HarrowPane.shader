Shader "TheLightHouse/Harrow Pane"
{
    // Cottage glass. From the yard it glows behind a drawn blind, from the room it is the night outside.
    Properties
    {
        _Room("A point inside the house", Vector) = (-8.5,1.8,-5.2,0)
        [HDR] _Warm("Lamp behind the blind", Color) = (2,1.56,.76,1)
        _Night("Night 0 dusk to 1 storm", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Room;
            half4 _Warm;
            half _Night;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Assets/_Project/Shaders/IslandLighting.hlsl"
            #include "Assets/_Project/Shaders/HarrowNight.hlsl"
            struct Pixel { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; half fog : TEXCOORD1; };
            Pixel Vert(float3 p : POSITION)
            {
                Pixel o;
                o.pos = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Pixel i) : SV_Target
            {
                // Out of the flat glass itself, whichever way its faces were wound.
                float3 n = normalize(cross(ddy(i.pos), ddx(i.pos)));
                if (dot(n, _Room.xyz - i.pos) < 0) n = -n;
                float3 ray = normalize(i.pos - _WorldSpaceCameraPos);
                float2 pane = float2(abs(n.x) > abs(n.z) ? i.pos.z : i.pos.x, i.pos.y);
                half3 c;
                if (dot(n, ray) < 0)
                {
                    c = Outside(ray, pane, 3, _Night);
                    // The room comes back faintly off the glass.
                    half grazing = pow(1 - saturate(-dot(n, ray)), 4);
                    c += half3(.030,.021,.011) * (.35h + grazing);
                }
                else
                {
                    half cloth = .78h + .22h * NightNoise(pane * float2(38,4));
                    half low = smoothstep(.75, 2.1, i.pos.y);
                    c = _Warm.rgb * cloth * lerp(.42h, 1, low);
                    // The lamp stands to one side behind the cloth, and the folds hang in uneven stripes.
                    half folds = .5h + .5h * sin(pane.x * 31 + 2.1 * sin(pane.x * 7.3) + pane.y * .6);
                    c *= .62h + .38h * folds;
                    half pool = exp(-1.6 * pow(frac(pane.x * .37 + .2) - .5, 2) * 7 - .55 * pow(i.pos.y - 1.55, 2) * step(i.pos.y, 4));
                    c *= .45h + .9h * pool;
                }
                return half4(MixFog(c, InitializeInputDataFog(float4(i.pos,1), i.fog)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
