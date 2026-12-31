Shader "TheLightHouse/Harrow Grass"
{
    // Modelled blades, drawn in instanced cells by HarrowMeadow. There is no cutout picture to go missing or shimmer.
    Properties
    {
        _Green("Living blade", Color) = (.215,.275,.155,1)
        _Straw("Dead blade", Color) = (.470,.415,.290,1)
        _Root("Shade at the root", Range(0,1)) = .38
        _Reach("Draw distance", Float) = 78
        _Lean("Wind lean", Range(0,1)) = .34
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+40" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Green, _Straw;
            float _Root, _Reach, _Lean;
        CBUFFER_END
        float4 _CoastalWind;      // drift XZ, gust, rain
        float4 _GrassTread[4];    // feet XYZ, radius

        struct Blade
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;    // across, up the blade
            half4 trait : COLOR;      // phase, dryness, seed head
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float Hash(float2 p) { return frac(sin(dot(p, float2(41.3,289.1))) * 9583.7); }

        float3 Bend(Blade v, out float3 root, out half3 normal)
        {
            root = TransformObjectToWorld(float3(0,0,0));
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            normal = TransformObjectToWorldNormal(v.normalOS);
            float away = distance(root, GetCameraPositionWS());
            float h = Hash(root.xz);
            // Every tuft sinks into the ground at its own distance, so no ring is visible.
            float stand = 1 - smoothstep(.72, 1, away / (_Reach * lerp(.55, 1, h)));
            p.y = lerp(root.y - .06, p.y, stand);
            float lift = max(0, p.y - root.y);
            float2 way = normalize(float2(-.88,.47));
            float gust = .22 + _CoastalWind.z;
            float roll = sin(dot(p.xz, way) * .62 - dot(_CoastalWind.xy, way) * 1.9 + h * .9) * .5 + .5;
            float shiver = sin(_Time.y * (4.2 + 3 * h) + v.trait.r * 6.283 + p.x * 1.7) * .16;
            float2 push = way * gust * (_Lean * (.35 + roll) + shiver * .3) * lift * v.uv.y;
            for (int k = 0; k < 4; k++)
            {
                float2 d = root.xz - _GrassTread[k].xz;
                float near = length(d);
                float press = (1 - smoothstep(.12, max(.13,_GrassTread[k].w), near)) * step(abs(root.y - _GrassTread[k].y), 1.2);
                push += d / max(.05, near) * press * lift * .95;
                p.y -= press * lift * .55;
            }
            p.xz += push;
            p.y -= dot(push,push) * .45 / max(.12, lift);
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "IslandLighting.hlsl"
            struct Pixel
            {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 look : TEXCOORD2;   // across, up, dryness, seed
                half2 fogTone : TEXCOORD3;
            };
            Pixel Vert(Blade v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Pixel o;
                float3 root;
                o.pos = Bend(v, root, o.normal);
                o.positionCS = TransformWorldToHClip(o.pos);
                float broad = sin(root.x * .31 + 1.7 * sin(root.z * .19)) * sin(root.z * .27 + 1.3 * sin(root.x * .23)) * .5 + .5;
                o.look = half4(v.uv, saturate(v.trait.g * .62 + broad * .58 - .12), v.trait.b);
                o.fogTone = half2(ComputeFogFactor(o.positionCS.z), .82 + .36 * Hash(root.zx + v.trait.r));
                return o;
            }
            half4 Frag(Pixel i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(i.pos);
                half3 n = normalize(i.normal) * (front ? 1 : -1);
                // Light a meadow as one surface, with only some of each blade's own facing.
                n = normalize(lerp(half3(0,1,0), n, .30));
                half up = i.look.y;
                half3 albedo = lerp(_Green.rgb, _Straw.rgb, saturate(i.look.z + .34 * up * up));
                albedo = lerp(albedo, half3(.17,.125,.075), i.look.w);
                half rib = 1 - .24 * (1 - smoothstep(0, .16, abs(i.look.x - .5)));
                albedo *= rib * i.fogTone.y * (1 - .34h * _GlobalWetness);
                half ao = lerp(_Root, 1, smoothstep(0, .62, up));
                albedo *= lerp(ao, 1, .55h);
                half4 lit = IslandLight(i.positionCS, i.pos, n, albedo, 0, .18 + .40 * _GlobalWetness * up, ao, i.fogTone.x);
                // Thin blades pass light on, and a whole meadow of them is never as black as one leaf in shade.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos));
                half through = saturate(dot(-n, sun.direction) * .5 + .5) * sun.shadowAttenuation * up;
                half3 glow = albedo * (SampleSH(half3(0,1,0)) * 1.25 + sun.color * through * .42);
                // Wet blades catch the moon along their length, as the wet ground behind them does.
                half3 along = normalize(cross(n, half3(n.z, 0, -n.x)) + half3(0,.8,0));
                half across = dot(along, normalize(sun.direction + view));
                half sheen = pow(saturate(1 - across * across), 9) * (.025 + .15 * _GlobalWetness) * up * i.fogTone.y;
                glow += sun.color * sun.shadowAttenuation * sheen + SampleSH(half3(0,1,0)) * .10 * _GlobalWetness * up;
                lit.rgb += glow * ComputeFogIntensity(InitializeInputDataFog(float4(i.pos,1), i.fogTone.x));
                return lit;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float4 Vert(Blade v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 root; half3 n;
                return TransformWorldToHClip(Bend(v, root, n));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float4 Vert(Blade v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 root; half3 n;
                return TransformWorldToHClip(Bend(v, root, n));
            }
            half4 Frag() : SV_Target { return half4(0,1,0,0); }
            ENDHLSL
        }
    }
}
