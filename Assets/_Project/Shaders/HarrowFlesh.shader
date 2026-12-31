Shader "TheLightHouse/Harrow Flesh"
{
    // Bodies. The drowned carry baked masks (skin, eye, bone, weed) and their bind position, so decay
    // stays on the body as it moves. The living have neither and find their skin by its colour.
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal][NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _MetallicGlossMap("Metal / smoothness", 2D) = "black" {}
        _BumpScale("Normal strength", Range(0,2)) = .9
        _Smoothness("Wet gloss", Range(0,1)) = .46
        _Relief("Relief from the painted detail", Range(0,3)) = 0
        [NoScaleOffset] _Grain("Grain", 3D) = "gray" {}
        [NoScaleOffset] _Cloud("Cloud", 3D) = "gray" {}
        _Seed("Body", Float) = 1
        _Decay("Decay", Range(0,1)) = 1
        _Painted("Keep the painted rot", Range(0,1)) = 0
        [Toggle] _Living("Living", Float) = 0
        [Toggle] _Bare("Bare hand with nail coordinates", Float) = 0
        _Flesh("Bare skin in the paint", Range(0,1)) = 1
        _Pallor("How close to the sea", Range(0,1)) = 0
        [NoScaleOffset] _EmissionMap("Glow", 2D) = "black" {}
        [HDR] _EmissionColor("Glow colour", Color) = (0,0,0,1)
        _Scatter("Light through skin", Range(0,1)) = .5
        [HideInInspector] _Cutoff("", Float) = .5
        [HideInInspector] _Surface("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseMap_TexelSize;
            half4 _BaseColor;
            half _BumpScale, _Smoothness, _Relief, _Decay, _Living, _Bare, _Painted, _Flesh, _Pallor, _Scatter, _Cutoff, _Surface;
            half4 _EmissionColor;
            float _Seed;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma editor_sync_compilation
            // The dead, the living and a bare hand share nothing but their light. Apart, each compiles in seconds.
            #pragma shader_feature_local _ _LIVING_ON
            #pragma shader_feature_local _ _BARE_ON
            #include_with_pragmas "IslandLighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_EmissionMap);
            TEXTURE3D(_Grain); TEXTURE3D(_Cloud); SAMPLER(sampler_Grain);

            struct Vertex
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0; float4 rest : TEXCOORD1; float4 nail : TEXCOORD2; half4 mask : COLOR;
            };
            struct Pixel
            {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0; half3 normal : TEXCOORD1; half4 tangent : TEXCOORD2;
                float3 uvFog : TEXCOORD3; float4 rest : TEXCOORD4; half4 mask : TEXCOORD5; float4 nail : TEXCOORD6;
            };

            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.pos = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.normal = n.normalWS;
                o.tangent = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uvFog = float3(TRANSFORM_TEX(v.uv, _BaseMap), ComputeFogFactor(o.positionCS.z));
                o.nail = v.nail;
                #if defined(_LIVING_ON) && !defined(_BARE_ON)
                o.rest = float4(v.positionOS.xyz, 0);
                #else
                o.rest = v.rest;
                #endif
                #if defined(_LIVING_ON)
                o.mask = half4(1,0,0,0);
                #else
                o.mask = v.mask;
                #endif
                return o;
            }

            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                return SAMPLE_TEXTURE3D_LOD(_Grain, sampler_Grain, (i + f*f*(3-2*f) + .5) / 32, 0).r;
            }
            // Three octaves, baked: one sample here instead of three and their arithmetic.
            float Cloud(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Cloud, sampler_Grain, p / 16, 0).r; }

            // Tilt a normal by a height field, in metres, using only screen derivatives.
            half3 Emboss(half3 n, float3 pos, float height)
            {
                float3 dx = ddx(pos), dy = ddy(pos);
                float3 r = cross(dy, n), s = cross(n, dx);
                float det = dot(dx, r);
                float3 slope = sign(det) * (clamp(ddx(height),-.004,.004) * r + clamp(ddy(height),-.004,.004) * s);
                return normalize(abs(det) * n - slope + n * 1e-9);
            }

            half Lum(half3 c) { return dot(c, half3(.3,.59,.11)); }

            half4 Frag(Pixel i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 uv = i.uvFog.xy;
                #if defined(_BARE_ON)
                half3 paint = 0, bump = half3(0,0,1);
                half4 metal = 0;
                #else
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                half4 metal = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, uv);
                half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, uv), _BumpScale);
                if (_Relief > 0)
                {
                    float2 t = _BaseMap_TexelSize.xy * 1.5;
                    half here = Lum(paint);
                    bump.xy -= _Relief * half2(Lum(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv + float2(t.x,0)).rgb) - here,
                                               Lum(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv + float2(0,t.y)).rgb) - here);
                }
                #endif
                half eye = step(.5h, i.mask.g), bone = step(.3h, i.mask.b), weed = step(.5h, i.mask.a);
                half added = saturate(eye + bone + weed);
                half3 n0 = normalize(i.normal);
                if (added > .5h) { if (dot(n0, GetWorldSpaceViewDir(i.pos)) < 0) n0 = -n0; }
                else n0 *= IS_FRONT_VFACE(face, 1, -1);
                half3 tan = i.tangent.xyz - n0 * dot(n0, i.tangent.xyz);
                tan = dot(tan,tan) > 1e-4h ? normalize(tan) : normalize(cross(n0, half3(.31h,.87h,.39h)));
                half3 bit = cross(n0, tan) * i.tangent.w;
                half3 n = lerp(normalize(tan * bump.x + bit * bump.y + n0 * bump.z), n0, added);
                half3 view = GetWorldSpaceNormalizeViewDir(i.pos);
                float near = 1 - smoothstep(4, 9, distance(_WorldSpaceCameraPos, i.pos));

                half lum = Lum(paint);
                half3 albedo = paint * _BaseColor.rgb;
                half gloss = _Smoothness, ao = 1, skin, blood = 0, glow = 0, metallic = 0;
                float3 rest = i.rest.xyz;

                #if defined(_BARE_ON)
                {
                    float3 p = rest;
                    n = n0; skin = 1;
                    half dorsal = i.nail.z, back = smoothstep(-.1h, .45h, dorsal);
                    float joint = i.nail.w, blotch = Cloud(p * 70), pore = Noise(p * 1500) * near, grain = Noise(p * 620 + 9) * near;
                    half3 tone = lerp(half3(.37h,.232h,.168h), half3(.46h,.262h,.198h), blotch);
                    tone = lerp(tone, half3(.49h,.285h,.23h), (1 - back) * .55h);
                    tone = lerp(tone, half3(.27h,.17h,.12h), smoothstep(.62, .82, Cloud(p * 210)) * back * .4h);
                    // Folds over the back of a joint, one line across the inside of it.
                    float wobble = (Cloud(p * 260) - .5) * .0016;
                    float over = exp(-joint * joint / (2 * .0042 * .0042));
                    float fold = pow(saturate(.5 + .5 * sin((joint + wobble * 1.8) * 2700)), 2) * over * back * saturate(Cloud(p * 330 + 3) * 2.6 - .55);
                    float inside = exp(-pow((joint + wobble * .5) / .00055, 2)) * (1 - back);
                    tone = lerp(tone, half3(.43h,.19h,.145h), over * back * .42h);
                    tone *= 1 - .26h * fold - .42h * inside;
                    // Veins under the back of the hand.
                    float line_ = abs(Cloud(p * float3(38, 38, 21) + 5) - .5);
                    half vein = saturate(1 - line_ * 17) * smoothstep(.5h, .9h, n0.y) * smoothstep(.055, .085, i.rest.w);
                    tone = lerp(tone, half3(.23h,.195h,.175h), vein * .30h);
                    float height = -.00011 * pore - .00010 * grain - .00026 * fold - .0005 * inside + .0004 * vein;
                    gloss = .36h + .10h * (blotch - .5h) - .08h * pore;

                    float2 q = float2(i.nail.x, i.nail.y * 2 - 1);
                    float edge = pow(pow(abs(q.x), 3.2) + pow(abs(q.y), 3.2), .3125);
                    half plate = (1 - smoothstep(.93, .99, edge)) * step(.1h, dorsal) * step(i.rest.w, .024);
                    half groove = exp(-pow((edge - 1.02) / .07, 2)) * step(.0h, dorsal) * step(i.rest.w, .026);
                    float ridges = Noise(float3(q.x * 26, q.y * 1.2, 4));
                    half3 horn = lerp(half3(.47h,.285h,.225h), half3(.51h,.33h,.265h), ridges);
                    horn = lerp(horn, half3(.54h,.41h,.34h), smoothstep(.93, .98, length(float2(q.x * .8, q.y - 1.45)) < .86 ? 1 : 0) * .55h);
                    horn = lerp(horn, half3(.46h,.38h,.28h), smoothstep(-.70, -.78, q.y));
                    horn = lerp(horn, half3(.12h,.085h,.06h), smoothstep(-.88, -.95, q.y) * .8h);
                    tone *= 1 - .34h * groove * (1 - plate);
                    tone = lerp(tone, horn, plate);
                    height = lerp(height, .00035 + .00005 * ridges, plate) - .00022 * groove * (1 - plate);
                    gloss = lerp(gloss, .50h, plate);
                    skin = 1 - .6h * plate;
                    ao = 1 - .3h * fold - .4h * inside - .4h * groove * (1 - plate);
                    albedo = tone * .70h * _BaseColor.rgb;
                    n = Emboss(n, i.pos, height);
                    metallic = 0;
                }
                #elif defined(_LIVING_ON)
                {
                    // Skin is the only red thing these men wear.
                    half red = (paint.r - paint.b) / max(.06h, paint.r);
                    skin = smoothstep(.20h, .34h, red) * smoothstep(.16h, .30h, paint.r) * smoothstep(.02h, .06h, paint.r - paint.g) * _Flesh;
                    half white = smoothstep(.3h, .5h, lum) * (1 - skin);
                    // The painted skin is one flat pink. Bring back weather, blood and pores.
                    float3 q = i.rest.xyz * 1.0;
                    float2 pores = uv * 620;
                    float fine = Noise(float3(pores, 1)) * near;
                    float blotch = Cloud(float3(uv * 46, 2));
                    half3 weathered = lerp(half3(.50h,.335h,.255h), half3(.60h,.36h,.285h), blotch);
                    weathered = lerp(weathered, half3(.42h,.315h,.25h), smoothstep(.55, .8, Cloud(float3(uv * 90, 5))) * .45h);
                    half cold = saturate(1 - abs(Cloud(float3(uv * 60, 8)) - .5) * 30);
                    half3 drained = lerp(half3(.40h,.405h,.36h), half3(.25h,.215h,.25h), smoothstep(.45, .7, Cloud(float3(uv * 34, 3))) * .8h);
                    drained = lerp(drained, half3(.12h,.14h,.155h), cold * .6h);
                    weathered = lerp(weathered, drained, _Pallor);
                    half3 shade = pow(saturate(lum / .52h), 1.35h);
                    albedo = lerp(albedo, weathered * shade * _BaseColor.rgb, skin * .78h);
                    albedo *= 1 - skin * .16h * smoothstep(.6, .95, fine);
                    albedo = lerp(albedo, albedo * half3(.93h,.92h,.88h), white);
                    gloss = lerp(_Smoothness, .40h + .14h * (blotch - .5h) - .10h * fine, skin);
                    n = Emboss(n, i.pos, -skin * .00022 * fine * near);
                    // Woven cloth instead of flat paint.
                    metallic = metal.r * (1 - skin);
                    float2 weave = uv * 900;
                    half thread = .5h + .25h * (sin(weave.x + weave.y * .5) + sin(weave.y - weave.x * .5));
                    half wool = (1 - skin) * (1 - white) * near;
                    albedo *= 1 - .13h * wool * thread;
                    n = Emboss(n, i.pos, wool * .00016 * thread);
                }
                #else
                {
                    float3 p = rest + _Seed * float3(3.1, 1.7, 5.3);
                    half region = saturate(i.mask.r);
                    // Pale paint on a bare part of the body is skin. Hair, collar and cuffs are darker or bluer.
                    half pale = smoothstep(.36h, .48h, pow(max(lum, 1e-4h), .4545h));
                    pale *= smoothstep(-.52h, -.34h, (paint.r - paint.b) / max(.05h, lum));
                    skin = region * max(pale, step(.1h, i.mask.g)) * (1 - added);
                    half gore = saturate(i.rest.w) * (1 - added);

                    float broad = Cloud(p * 13), mid = Cloud(p * 38), fine = Noise(p * 420) * near;
                    // Rips in the cloth over ribs, thigh and upper arm.
                    half trunk = smoothstep(.72, .84, rest.y) * (1 - smoothstep(1.40, 1.47, rest.y)) * (1 - smoothstep(.62, .7, abs(rest.x)));
                    float tear = Cloud(p * float3(7.5, 4.2, 7.5) + 11) + .16 * (mid - .5);
                    half open = smoothstep(.635, .665, tear) * max(trunk, .8h * smoothstep(.32,.42,rest.y) * (1 - smoothstep(.62,.7,rest.y))) * (1 - region) * (1 - added) * _Decay;
                    half lip_ = smoothstep(.585, .635, tear) * (1 - open) * step(.01h, trunk) * (1 - region) * (1 - added);
                    skin = max(skin, open);

                    // Flesh: wax, bruise, bile, then black where it has gone.
                    half detail = lerp(1, saturate(pow(max(lum,1e-4h), .7h) * 2.0h), 1 - open);
                    half3 wax = lerp(half3(.33h,.36h,.29h), half3(.44h,.43h,.36h), broad);
                    half3 dead = lerp(wax, half3(.185h,.155h,.20h), smoothstep(.47, .70, Cloud(p * 19 + 4)) * .85h);
                    dead = lerp(dead, half3(.27h,.29h,.125h), smoothstep(.54, .74, Cloud(p * 27 + 9)) * .62h);
                    float ridge = abs(Cloud(p * 30 + 21) - .5), branch = abs(Cloud(p * 71 + 2) - .5);
                    half vein = saturate(1 - ridge * 34) * .85h + saturate(1 - branch * 20) * .35h;
                    dead = lerp(dead, half3(.085h,.10h,.115h), saturate(vein) * .62h);
                    // Blood leaves the hands last and settles there. Unpainted white fingers read as gloves.
                    half reach = max(smoothstep(.66, .82, abs(rest.x)), smoothstep(.36, .44, abs(rest.x)) * (1 - smoothstep(1.08, 1.18, rest.y)));
                    half3 cold = lerp(half3(1,1,1), lerp(half3(.50h,.52h,.55h), half3(.66h,.65h,.58h), broad), reach);
                    // Holes eaten through the skin, wet inside.
                    float eaten = Cloud(p * 31 + 40) + .10 * (fine - .5);
                    half hole = smoothstep(.645, .70, eaten) * (1 - gore) * _Decay;
                    half rim = smoothstep(.58, .65, eaten) * (1 - hole);
                    half ribs = 0;
                    if (open > .01h && rest.y > 1.08)
                    {
                        float bar = frac((rest.y + abs(rest.x) * .38) * 26);
                        ribs = smoothstep(.18, .42, bar) * (1 - smoothstep(.62, .88, bar)) * smoothstep(1.08, 1.14, rest.y);
                    }
                    half3 meat = lerp(half3(.045h,.013h,.011h), half3(.125h,.036h,.026h), mid);
                    meat = lerp(meat, half3(.028h,.012h,.012h), smoothstep(.45, .7, Cloud(p * 52)));
                    if (i.mask.g > .1h) detail = .62h;
                    half3 flesh = dead * detail * (1 - .16h * fine);
                    half3 kept = paint * _BaseColor.rgb;
                    kept = lerp(Lum(kept).xxx, kept, .8h) * half3(.62h,.62h,.52h) * (1 - .3h * saturate(vein));
                    // A quarter of green marks grafted skin, which has no paint of its own.
                    half graft = step(.1h, i.mask.g) * (1 - eye);
                    flesh = lerp(flesh, kept, _Painted * (1 - open) * (1 - graft));
                    flesh *= cold;
                    flesh = lerp(flesh, half3(.20h,.085h,.075h), rim * .75h);
                    half inside = max(hole, max(open * (1 - ribs) * smoothstep(.40, .58, mid + .12), 0));
                    flesh = lerp(flesh, meat, inside);
                    flesh = lerp(flesh, half3(.27h,.235h,.155h) * (.4h + .7h * mid), ribs * open * .85h);
                    // Sockets, lips and nose: old black blood that ran down the chin.
                    half run = smoothstep(.42, .7, Cloud(p * float3(95, 9, 60))) * (rest.y < 1.72 && rest.y > 1.52 ? 1 : 0) * smoothstep(.05, .0, abs(rest.x) - .012) * smoothstep(.02, .06, rest.z);
                    half stain = saturate(gore * (.75h + .7h * mid) + run * .72h * region);
                    flesh = lerp(flesh, meat * .55h, smoothstep(.10h, .75h, stain));
                    blood = max(inside, stain) * skin;

                    // Cloth: soaked, slimed from below, salted above the waist.
                    half3 rag = lerp(lum.xxx * half3(1.05h,1,.9h), paint, .62h) * _BaseColor.rgb * lerp(.42h, .92h, broad);
                    rag = lerp(rag, paint * _BaseColor.rgb * lerp(.45h, .85h, broad), _Painted);
                    half slime = smoothstep(.40, .76, Cloud(p * float3(16, 5, 16) + 3) + .16 * (1 - saturate(rest.y / 1.2)));
                    rag = lerp(rag, half3(.036h,.041h,.022h) * (.5h + mid), slime * .7h);
                    half salt = smoothstep(.56, .78, Cloud(p * 120 + 13)) * smoothstep(.8, 1.5, rest.y);
                    rag = lerp(rag, half3(.30h,.30h,.27h), salt * .22h);
                    rag *= 1 - .8h * lip_;
                    albedo = lerp(rag, flesh, skin);
                    // The throat bag has no paint of its own.
                    half throat = step(.985h, i.rest.w) * (1 - added);
                    albedo = lerp(albedo, meat * .30h, throat);

                    gloss = lerp(_Smoothness - .20h + .26h * slime, .47h + .16h * (mid - .5h), skin);
                    gloss = lerp(gloss, .80h, blood * .85h);
                    metallic = metal.r * (1 - skin);
                    ao = 1 - .75h * saturate(gore) - .45h * inside - .5h * throat;
                    float height = skin * (.00035 * fine * near - .0008 * mid + .0008 * saturate(vein)) - skin * (.0021 * inside - .0007 * rim)
                                 - .0035 * open + .0042 * ribs * open + .0007 * lip_ + .0003 * slime * (1 - skin);
                    n = Emboss(n, i.pos, height * near * (1 - added));

                    if (eye > .5h)
                    {
                        float2 d = (uv - .5) * 2;
                        float r = length(d);
                        half3 white = lerp(half3(.36h,.35h,.27h), half3(.15h,.045h,.03h), saturate(smoothstep(.45, .95, r) * .8 + saturate(1 - abs(Cloud(p * 190) - .5) * 22) * smoothstep(.25, .6, r)));
                        half iris = 1 - smoothstep(.33, .46, r);
                        half3 fogged = lerp(half3(.34h,.40h,.385h), half3(.52h,.57h,.53h), Cloud(p * 210));
                        albedo = lerp(white, fogged, iris);
                        albedo *= 1 - .5h * (1 - smoothstep(.0, .09, abs(r - .41)));
                        albedo = lerp(albedo, half3(.22h,.26h,.25h), (1 - smoothstep(.06, .19, r)) * .5h);
                        gloss = .90h; ao = 1; n = n0;
                        // Light comes back out of a dead eye the way it does from an animal's.
                        glow = iris * (1 - smoothstep(.0, .36, r)) * pow(saturate(dot(n0, view)), 3);
                    }
                    if (bone > .5h)
                    {
                        half age = saturate(i.rest.w);
                        albedo = lerp(half3(.44h,.38h,.25h), half3(.055h,.038h,.024h), saturate(age * (.7h + .8h * mid)));
                        if (i.mask.b < .8h) albedo = lerp(half3(.17h,.17h,.145h), half3(.02h,.02h,.017h), saturate(age * 1.1h)) * (.6h + .6h * mid);
                        gloss = i.mask.b < .8h ? .22h : .62h;
                    }
                    if (weed > .5h)
                    {
                        albedo = lerp(half3(.030h,.040h,.014h), half3(.075h,.085h,.022h), mid);
                        gloss = .78h;
                        n = Emboss(n0, i.pos, .001 * mid * near);
                    }
                }
                #endif

                half4 c = IslandLight(i.positionCS, i.pos, n, albedo, metallic, saturate(gloss), ao, i.uvFog.z);

                // Light that enters skin and leaves again: soft past the terminator, warm in the living, bile in the dead.
                half3 through = half3(.62h,.60h,.34h);
                #if defined(_LIVING_ON)
                through = half3(1,.30h,.17h);
                #endif
                half amount = _Scatter * skin * (1 - blood * .7h);
                UNITY_BRANCH if (amount > .01h)
                {
                    half3 soft = 0;
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos));
                    #define PASS_THROUGH(L) { half w = dot(n, L.direction); soft += L.color * min(L.distanceAttenuation,4) * L.shadowAttenuation * (saturate((w + .45h) / 1.45h) - saturate(w)); }
                    PASS_THROUGH(sun)
                    #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.pos;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light l = GetAdditionalLight(lightIndex, i.pos, half4(1,1,1,1));
                        PASS_THROUGH(l)
                    LIGHT_LOOP_END
                    #endif
                    c.rgb += soft * albedo * through * amount;
                }
                c.rgb += glow * half3(.10h,.125h,.11h);
                #if !defined(_BARE_ON)
                c.rgb += SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, uv).rgb * _EmissionColor.rgb;
                #endif
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
