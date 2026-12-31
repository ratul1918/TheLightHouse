Shader "TheLightHouse/Harrow Embrasure"
{
    // A deep slit window drawn on one flat pane. The reveal, the sill and the night outside are worked out
    // along the line of sight, so the wall behind it stays whole for collision and navigation.
    Properties
    {
        [NoScaleOffset] _BaseMap("Reveal stone", 2D) = "grey" {}
        _Size("Opening width, height, depth, seed", Vector) = (.5,1.2,.55,0)
        _Night("Night 0 dusk to 1 storm", Range(0,1)) = .5
        _Watcher("Someone outside", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Size;
            half _Night, _Watcher;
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Pixel
            {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0;
                float3 local : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Pixel Vert(float3 p : POSITION)
            {
                Pixel o;
                o.pos = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.local = p;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Pixel i) : SV_Target
            {
                // Local +Z looks into the room. The opening narrows towards the glass.
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 ray = normalize(i.local - eye);
                float into = max(1e-3, -ray.z);
                float2 half_ = _Size.xy * .5;
                const float splay = .42;
                float depth = _Size.z;
                // Side planes: |x| = hx (1 - splay * d/depth), d = distance in.
                float dMin = depth;
                int face = 0;
                float2 slope = ray.xy / into;
                float2 toward = float2(slope.x >= 0 ? 1 : -1, slope.y >= 0 ? 1 : -1);
                float2 close_ = slope * toward + half_ * splay / depth * float2(1,.45);
                float2 hit = (half_ - i.local.xy * toward) / max(1e-4, close_);
                if (hit.x < dMin) { dMin = hit.x; face = 1; }
                if (hit.y < dMin) { dMin = hit.y; face = 2; }
                float3 at = float3(i.local.xy + slope * dMin, -dMin);
                float2 far = half_ * float2(1-splay, 1-splay*.45);
                float2 pane = at.xy / far;
                half3 dirWS = normalize(TransformObjectToWorldDir(ray));

                half bar = 0;
                if (face == 0)
                {
                    float2 edge = abs(pane);
                    bar = max(step(.87,edge.x), step(.95,edge.y));
                    bar = max(bar, step(abs(at.x), .011));
                    bar = max(bar, step(abs(frac(pane.y*1.5+.25)-.5)*far.y/1.5, .009));
                }
                if (face == 0 && bar < .5)
                {
                    half3 c = Outside(dirWS, pane, _Size.w, _Night);
                    if (_Watcher > .001)
                    {
                        // A drowned face held against the lower panes. Light finds the brow and cheekbones only.
                        float2 f = float2(at.x, at.y + far.y*.12) / float2(.095,.135);
                        float skull = 1 - smoothstep(.72,1.0, length(f * float2(1 + .28*saturate(-f.y),1)));
                        float eyes = smoothstep(.27,.12, length(float2(abs(f.x)-.38, (f.y-.14)*1.25)));
                        float mouth = smoothstep(.24,.10, length(float2(f.x*.75, (f.y+.52)*.8)));
                        float nose = smoothstep(.12,.04,abs(f.x)) * smoothstep(.12,-.1,f.y) * smoothstep(-.3,-.12,f.y);
                        half3 skin = half3(.085,.098,.092) * (.6 + .5*NightNoise(f*5+3)) * (1-.94*eyes) * (1-.9*mouth) * (1-.35*nose);
                        c = lerp(c, skin, skull * _Watcher);
                    }
                    // The torch comes back off the glass.
                    half glint = pow(saturate(1 - length(pane - (eye.xy/_Size.xy)*.12)*.8), 3);
                    c += glint * .012;
                    return half4(MixFog(c, InitializeInputDataFog(float4(i.pos,1), i.fog)), 1);
                }
                float3 n = face == 1 ? normalize(float3(-toward.x,0,.34)) : face == 2 ? normalize(float3(0,-toward.y,.16)) : float3(0,0,1);
                float3 at3 = TransformObjectToWorld(at);
                half3 albedo = half3(.05,.048,.044);
                half gloss = .3;
                if (face > 0)
                {
                    float2 uv = face == 1 ? float2(at.z, at.y) : float2(at.x, at.z);
                    albedo = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv*.6 + _Size.w*.37, 1.5).rgb;
                    albedo = dot(albedo, half3(.3,.59,.11)) * half3(.78,.76,.70);
                    float deep = saturate(-at.z/depth);
                    albedo *= lerp(1,.5,deep);
                    // Rain that got in stands on the sill and has blackened the stone under it.
                    if (face == 2 && toward.y < 0) { albedo *= .5; gloss = .74; }
                    albedo *= .55 + .45*smoothstep(0,.07, min(abs(at.x) , 1));
                }
                half ao = lerp(1,.6,saturate(-at.z/depth));
                half4 lit = IslandLight(i.positionCS, at3, TransformObjectToWorldNormal(n), albedo, 0, gloss, ao, i.fog);
                // Night light lying along the reveal.
                float spill = face > 0 ? saturate(-at.z/depth) : 0;
                lit.rgb += albedo * spill * spill * lerp(half3(.22,.26,.32), half3(.12,.17,.23), _Night);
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
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
