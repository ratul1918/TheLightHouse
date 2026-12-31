// The painted coast behind the account gate, set moving. The sea rolls and drifts,
// cloud passes, the lamp turns and lights the fog and the water, and the house is not empty.
Shader "TheLightHouse/Living Coast"
{
    Properties
    {
        [PerRendererData] _MainTex ("Night view", 2D) = "black" {}
        _Mask ("Water, sky, lamps", 2D) = "black" {}
        _Clock ("Seconds", Float) = 0
        _Sweep ("Lamp turn", Float) = 0
        _Swell ("Sea height", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "Coast"
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Clock, _Sweep, _Swell;
            CBUFFER_END

            static const float Horizon = .302, Aspect = 1.777;
            static const float2 Lamp = float2(.7595, .8790);
            static const float2 Tower = float2(1.38, 3.0);
            static const float3 Flame = float3(1, .66, .34);

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.uv = uv;
                o.color = color;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            float Cloud(float2 p) { return Noise(p) * .55 + Noise(p * 2.1 + 7.3) * .29 + Noise(p * 4.3 + 1.9) * .16; }

            float3 Paint(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb; }
            float3 Mask(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Mask, sampler_Mask, uv, 0).rgb; }

            // Keeps rock and timber from being dragged into the sea.
            float3 Slide(float2 uv, float2 offset, int channel, float3 still)
            {
                float allowed = Mask(uv + offset)[channel];
                return lerp(still, Paint(uv + offset), smoothstep(.35, .95, allowed));
            }

            // Two overlapping passes of the same drift, so the picture never stretches or jumps.
            float3 Drift(float2 uv, float2 heave, float2 flow, float period, int channel, float3 still, float stagger)
            {
                float a = frac(_Clock / period + stagger), b = frac(a + .5);
                float3 first = Slide(uv, heave - flow * (a - .5), channel, still);
                float3 second = Slide(uv, heave - flow * (b - .5), channel, still);
                return lerp(first, second, abs(a * 2 - 1));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float3 mask = Mask(uv);
                float3 still = Paint(uv), colour = still;
                float3 lamp = float3(cos(_Sweep), 0, sin(_Sweep));

                if (mask.r > .003)
                {
                    // The sea as a flat plane seen from the pier.
                    float depth = Horizon / max(Horizon - uv.y, .012);
                    float2 sea = float2((uv.x - .5) * Aspect * depth, depth);
                    float roll = sin(sea.y * 5.2 + sea.x * 1.1 + _Clock * .95) * .55
                               + sin(sea.y * 9.7 - sea.x * 2.3 + _Clock * 1.45) * .28
                               + sin(sea.x * 6.1 + sea.y * 3.0 - _Clock * 1.2) * .22;
                    float near = 1 / depth;
                    float2 heave = float2(.0035 * cos(sea.y * 4.1 + _Clock * .8), .0125 * roll) * near * _Swell;
                    float chop = Noise(sea * float2(9, 14) + float2(_Clock * .5, _Clock * .9)) - .5;
                    heave += float2(.0022, .0030) * chop * near;
                    float2 flow = float2(.030, -.010) * near * (.7 + .6 * Noise(sea * 1.7));
                    float3 moving = Drift(uv, heave, flow, 5.5, 0, still, .35 * Noise(sea * 1.3));
                    // Crests catch the sky, troughs lose it.
                    moving *= 1 + roll * .20 * saturate(near * 1.5 + .25);

                    float2 grid = sea * float2(48, 92) + heave * 260;
                    float glint = Noise(grid + float2(_Clock * 1.1, _Clock * 1.7)) * Noise(grid * 1.7 - float2(_Clock * 1.3, _Clock * .6));
                    glint = smoothstep(.26, .92, glint) * saturate(near * 3.2) * saturate(.62 + roll * .7);

                    // The beam crossing the water, and the steady trail under the lamp.
                    float2 away = sea - Tower;
                    float reach = length(away);
                    float2 aim = float2(lamp.x, -lamp.z);
                    float lit = pow(saturate(dot(away / max(reach, .01), aim)), 26) * exp(-reach * .17);
                    float trail = exp(-pow((uv.x - .60) * 9, 2)) * smoothstep(Horizon, Horizon - .06, uv.y) * .22;
                    moving += Flame * (lit * (.022 + 1.15 * glint + moving * 3.0) + trail * glint);
                    colour = lerp(colour, moving, mask.r);
                }

                if (mask.g > .003)
                {
                    float height = saturate((uv.y - Horizon) / (1 - Horizon));
                    float2 flow = float2(.030, .003) * (.35 + height);
                    float3 moving = Drift(uv, 0, flow, 38, 1, still, 0);
                    float shade = Cloud(float2(uv.x * 3.2 - _Clock * .021, uv.y * 5.5 + _Clock * .004));
                    moving *= .80 + .42 * shade;
                    colour = lerp(colour, moving, mask.g);
                }

                // Sea fret, thickest where the water meets the sky.
                float fret = Cloud(float2(uv.x * 4.5 - _Clock * .035, uv.y * 13 + _Clock * .01));
                float bank = exp(-pow((uv.y - Horizon - .025) * 13, 2)) * saturate(1.35 - uv.x * 1.25);
                colour = lerp(colour, float3(.030, .046, .064), bank * smoothstep(.36, .8, fret) * .62);

                // The turning lamp. One arm swings toward the pier while the other swings out to sea.
                float2 span = (uv - Lamp) * float2(Aspect, 1);
                float haze = .55 + .75 * Cloud(float2(uv.x * 5 - _Clock * .05, uv.y * 8 + _Clock * .02));
                for (int arm = 0; arm < 2; arm++)
                {
                    float side = arm == 0 ? 1 : -1;
                    float toward = lamp.z * side;
                    float2 axis = float2(lamp.x * side, .16 * toward);
                    float length2D = max(length(axis), .05);
                    axis /= length2D;
                    float along = dot(span, axis), across = abs(dot(span, float2(-axis.y, axis.x)));
                    float width = .012 + along * (.105 + .16 * (1 - length2D));
                    float cone = saturate(along * 60) * exp(-pow(across / max(width, .001), 2) * 2.1);
                    float fade = exp(-along / (.50 * length2D + .05)) * smoothstep(1.5, .4, along);
                    float cover = max(lerp(mask.g, max(mask.g, .55), saturate(toward)), smoothstep(.11, .035, along));
                    colour += Flame * cone * fade * haze * cover * (.34 + .20 * saturate(toward));
                }
                float facing = pow(saturate(lamp.z), 10) + pow(saturate(-lamp.z), 24) * .15;
                float bloom = length(span * float2(1, 1.15));
                colour += Flame * (exp(-bloom * 17) * (.10 + .75 * facing) + exp(-bloom * 4.2) * .20 * facing);

                // Lamplight breathes. Someone crosses the cottage window now and then.
                float flicker = .80 + .28 * Noise(float2(_Clock * 3.1, uv.x * 3)) + .10 * Noise(float2(_Clock * 11, 4));
                float lantern = step(.75, uv.y);
                colour += still * mask.b * lerp(flicker - .92, .25 + .9 * facing, lantern);
                float walk = fmod(_Clock, 31) - 9;
                float2 pane = (uv - float2(.8425 + (walk - 1) * .011, .522)) * float2(Aspect, 1);
                float person = smoothstep(.0085, .006, abs(pane.x)) * smoothstep(.016, .012, pane.y);
                person = max(person, smoothstep(.0075, .0055, length(pane - float2(0, .017))));
                float window = step(abs(uv.x - .8425), .012) * step(abs(uv.y - .527), .034);
                colour *= 1 - .86 * person * window * step(0, walk) * step(walk, 2.2);

                float grain = Hash(floor(uv * float2(1672, 941)) + frac(_Clock) * 61) - .5;
                return half4(max(colour + grain * .0045, 0), 1) * i.color;
            }
            ENDHLSL
        }
    }
}
