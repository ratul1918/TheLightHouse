Shader "TheLightHouse/DrownedWake"
{
 Properties
 {
    _BaseMap("Shallows",2D)="white"{}
    _BaseColor("Skin",Color)=(1,1,1,1)
    _Smoothness("Wetness",Range(0,1))=.42
    _Metallic("Metal",Float)=0
    _Cull("Cull",Float)=2
    _Cutoff("Cutoff",Float)=.5
    _ZWrite("Depth",Float)=1
 }
 SubShader
 {
    Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
    Pass
    {
        Tags{"LightMode"="UniversalForwardOnly"}
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex Mariner
        #pragma fragment Undertow
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile _ _ADDITIONAL_LIGHTS
        #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
        #pragma multi_compile_fragment _ _SHADOWS_SOFT
        #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
        #pragma multi_compile_fog
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
        Varyings Mariner(Attributes input,float2 layer:TEXCOORD3,out float4 skull:TEXCOORD12)
        {
            skull=float4(input.dynamicLightmapUV,layer);
            return LitPassVertex(input);
        }
        float4 _Brine;
        float hash(float2 v){
            float3 p=frac(v.xyx*float3(.1031,.103,.0973));
            p+=dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z);
        }
        float grain(float2 p){
            float2 i=floor(p), f=frac(p);
            f=f*f*(3-2*f);
            return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
        }
        float ink(float r,float width){return 1-smoothstep(1-width,1+width,r);}
        void Mask(float2 local,float coverage,inout SurfaceData s)
        {
            // The FBX head pivot sits behind the jaw. Map in skull space to cross the UV seams.
            float2 p=local.xy*1000;
            float seed=_Brine.x;
            float2 g=p+seed*180;
            float salt=grain(g*.36);
            float decay=grain(g*.074)*.64+salt*.36;
            float edge=decay-.5;
            float face=coverage*ink(length((p-float2(8,74))/float2(74,103)),.24);
            float2 q=p-float2(10,102);
            q.y-=q.x*.108;
            float side=sign(q.x);
            q.x=abs(q.x)-30;
            q.y-=q.x*.23+1.6*side;
            float socket=length(q/float2(26,14))+edge*.43;
            float trench=ink(socket, .18);
            float ring=ink(socket*.67,.4);
            float2 eye=q-float2(2*side,1);
            float iris=ink(length(eye/float2(3.6,3.0)),.14)*lerp(_Brine.y,1,step(0,side));
            float thread=grain(float2(g.x*.35,g.y*.028));
            float bleed=smoothstep(.48,.84,thread+edge*.25)*ink(abs(q.x)/19,.35)*smoothstep(5,20,-q.y)*ink(-q.y/58,.64);
            float2 m=p-float2(13,34);
            m.x+=.08*m.y;
            float open=_Brine.z;
            float depth=length(float2(m.x/(20+.12*m.y),m.y/open))+edge*.23;
            float mouth=ink(depth,.093);
            float lip=ink(depth/1.27,.22);
            float cell=m.x*.176+seed*13+sign(m.y)*.3;
            float variation=hash(float2(floor(cell),side+sign(m.y)));
            float tooth=ink(abs(frac(cell)-.5)/.43,.12)*smoothstep(.43+variation*.32,.75+variation*.21,depth)
                *ink(depth/.99,.06)*step(.16,variation)*ink(abs(m.x)/18,.19);
            float ridge=(p.y-69);
            float nostril=ink(length(float2((abs(p.x-10)-4.5+ridge*.44)/3.2,ridge/7.2))+edge*.63,.49);
            float fracture=abs(grain(g*.022+salt*.04)-.47);
            float split=ink(fracture/.024,.75)*smoothstep(.42,.85,decay+.13);
            float3 bone=lerp(float3(.027,.021,.018),float3(.32,.34,.28),decay);
            bone*=.48+saturate(s.albedo.r*3.8);
            bone*=1-.66*smoothstep(.47,.77,thread+edge*.58)*smoothstep(14,42,-q.y);
            bone*=.48+.52*ink(abs(p.x-9)/52,.48);
            bone*=1-.57*ring-.28*bleed;
            bone=lerp(bone,bone*float3(.31,.11,.08),split*.83);
            bone*=1-.49*smoothstep(121,183,p.y)*grain(g*.12);
            bone=lerp(bone,float3(.043,.012,.012)*(.45+decay),lip);
            bone=lerp(bone,float3(.002,.0026,.0028),max(max(trench,nostril),mouth));
            bone+=tooth*float3(.48,.39,.24)*(.2+salt*.54);
            float spot=ink(length((eye-float2(1,1.3))/1.2),.3);
            s.albedo=lerp(s.albedo,bone,face);
            s.smoothness=lerp(s.smoothness,.24+.21*decay+.22*lip,face);
            s.occlusion=1-face*.96*max(trench,mouth);
            s.emission=face*iris*float3(.68,.91,.80)*(.82+1.4*spot)*_Brine.w;
        }
        half4 Undertow(Varyings input,float4 skull:TEXCOORD12):SV_Target
        {
            SurfaceData s;
            InitializeStandardLitSurfaceData(input.uv,s);
            InputData data;
            InitializeInputData(input,s.normalTS,data);
            InitializeBakedGIData(input,data);
            float2 local=skull.xy;
            half stain=saturate((s.albedo.g-.06)*4);
            // Bleach the saturated teal in the scan without losing weave contrast.
            half fibre=dot(s.albedo,half3(.213,.715,.072));
            half cool=saturate((max(s.albedo.g,s.albedo.b)-s.albedo.r)*5);
            s.albedo=lerp(s.albedo,fibre.xxx,.13h+.39h*cool);
            s.albedo*=lerp(half3(.81,.82,.83),half3(1.08,1.07,1.02),stain);
            s.smoothness=lerp(.18,_Smoothness,stain);
            if(skull.w>.5)
            {
                s.albedo=skull.w>1.5 ? lerp(half3(.009,.006,.004),half3(.29,.248,.17),skull.z*skull.z)
                                    : half3(.019,.031,.023)*skull.z;
                s.smoothness=skull.w>1.5 ? .20 : .46;
            }
            else if(skull.z>.01 && abs(local.x)<.115 && abs(local.y-.08)<.131)
                Mask(local,skull.z,s);
            // A cold grazing reflection on brine-soaked edges. Fog still owns distance.
            half rim=1-saturate(dot(data.normalWS,data.viewDirectionWS));
            half sky=saturate(.48+.52*data.normalWS.y);
            half sheen=rim*rim*sky;
            s.emission+=s.occlusion*(s.albedo*half3(.044,.071,.085)*sky+
                half3(.014,.028,.036)*sheen*s.smoothness);
            half4 col=UniversalFragmentPBR(data,s);
            col.rgb=MixFog(col.rgb,data.fogCoord);
            return half4(col.rgb,1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
