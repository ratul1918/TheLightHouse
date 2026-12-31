#ifndef HARROW_NIGHT
#define HARROW_NIGHT

// The coast at night as it is seen through a wet pane. Used where a wall has no real opening behind the glass.
float _HarrowWindowRain;

float NightHash(float2 p) { return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453); }
float NightNoise(float2 p)
{
    float2 c = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(NightHash(c),NightHash(c+float2(1,0)),f.x), lerp(NightHash(c+float2(0,1)),NightHash(c+1),f.x), f.y);
}

half3 Outside(float3 dir, float2 pane, float seed, half night)
{
    float rise = dir.y / max(.05, length(dir.xz));
    float turn = atan2(dir.x, dir.z);
    float cloud = NightNoise(float2(turn*3.1 + _Time.y*.012, rise*5)) * .6 + NightNoise(float2(turn*8.3 + _Time.y*.03, rise*12)) * .4;
    half3 sky = lerp(half3(.115,.13,.155), half3(.040,.058,.082), night);
    sky *= .45 + 1.1 * smoothstep(.25,.8,cloud);
    sky += half3(.05,.065,.08) * exp(-abs(rise)*9);
    // The same air as over the island, so a dusk window is not a midnight one.
    half3 air = unity_FogColor.rgb;
    sky = lerp(sky, air * (.55 + .8 * cloud), .7);
    float chop = NightNoise(float2(turn*36, 3/max(.02,-rise) + _Time.y*.6));
    half3 sea = lerp(half3(.010,.017,.024), air * .30, .6) + half3(.05,.065,.075) * pow(chop,5);
    half3 view = lerp(sea, sky, smoothstep(-.012,.012,rise));
    // Water running down the outside of the glass.
    float2 g = float2(pane.x*23, pane.y*3.2);
    float lane = floor(g.x), at = frac(g.x);
    float fall = frac(g.y + _Time.y*lerp(.12,.4,NightHash(float2(lane,seed))) + NightHash(float2(lane,7)));
    float wet = saturate(_HarrowWindowRain * 1.3);
    float run = smoothstep(.34,.0,abs(at-.5)) * smoothstep(.0,.1,fall) * smoothstep(.55,.12,fall) * step(.5,NightHash(float2(lane,3+seed)));
    view = lerp(view, sky*1.7+.012, run*wet*.75);
    float grime = NightNoise(pane*float2(7,11)+seed);
    return view * (.62 + .38*smoothstep(.2,.8,grime));
}
#endif
