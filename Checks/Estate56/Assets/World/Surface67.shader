// Block 67: straw, whitewash, boards, tiles and stone that look like themselves. The colour and the soft shade of the models stay, the pattern is drawn by the shader,
// so no model needs a new map and every roof of a kind changes at once. Lit like URP Lit.
Shader "Conclusion/Surface67"
{
    Properties
    {
        [MainTexture] _BaseMap("Shade of the model",2D)="white" {}
        [MainColor] _BaseColor("Colour",Color)=(1,1,1,1)
        _Smoothness("Smoothness",Range(0,1))=.1
        [Enum(Straw,0,Whitewash,1,Boards,2,Tiles,3,Stone,4,Timber,5,Ashlar,6)] _Kind("Kind",Float)=0
        _Force("How strong the pattern is",Range(0,2))=1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness, _Kind, _Force;
        CBUFFER_END
        struct Corner { float4 at:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct Point { float4 clip:SV_POSITION; float3 at:TEXCOORD0; float3 normal:TEXCOORD1; centroid float2 uv:TEXCOORD2; half4 light:TEXCOORD3; float3 own:TEXCOORD4; float3 face:TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float3 Side() { float3 x=GetObjectToWorldMatrix()._m00_m10_m20; x.y=0; float l=length(x); float3 z=GetObjectToWorldMatrix()._m02_m12_m22; x=l>1e-3*length(z)?x/l:float3(1,0,0); return x; }
            Point Vert(Corner c)
            {
                Point p=(Point)0; UNITY_SETUP_INSTANCE_ID(c); UNITY_TRANSFER_INSTANCE_ID(c,p);
                p.at=TransformObjectToWorld(c.at.xyz); p.clip=TransformWorldToHClip(p.at); p.normal=TransformObjectToWorldNormal(c.normal); p.uv=TRANSFORM_TEX(c.uv,_BaseMap);
                // Metres from the foot of the thing, turned as it is, always upright: some models lie on their back in their files.
                float3 side=Side(); float3 rel=p.at-GetObjectToWorldMatrix()._m03_m13_m23, deep=cross(side,float3(0,1,0)); p.own=float3(dot(rel,side),rel.y,dot(rel,deep)); p.face=float3(dot(p.normal,side),p.normal.y,dot(p.normal,deep)); p.light=half4(SampleSHVertex(p.normal),ComputeFogFactor(p.clip.z)); return p;
            }
            float Roll(float2 p) { float3 q=frac(p.xyx*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float Soft(float2 p) { float2 i=floor(p), f=frac(p); f=f*f*(3-2*f); return lerp(lerp(Roll(i),Roll(i+float2(1,0)),f.x),lerp(Roll(i+float2(0,1)),Roll(i+1),f.x),f.y); }
            // A pattern finer than the screen can show fades to its own middle instead of shimmering.
            float Fine(float2 p,float2 by) { float2 w=fwidth(p)*by; return saturate(1.25-max(w.x,w.y)); }

            half4 Frag(Point p):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(p);
                float3 n=normalize(p.normal), f=normalize(p.face); half3 tone=_BaseColor.rgb; half3 shade=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv).rgb; half shine=_Smoothness, hollow=1;
                // u runs along the wall or the ridge, v goes up.
                float3 a=abs(f); bool flat=a.y>.93; float u=a.x>a.z?p.own.z:p.own.x; float v=flat?(a.x>a.z?p.own.x:p.own.z):p.own.y; float2 q=float2(u,v);
                float lift=0; // small heights, for the light
                if(_Kind<.5)
                {
                    // Sheaves in courses: each one hangs over the next with a ragged edge and a shadow under it.
                    float rise=max(.35,sqrt(saturate(1-f.y*f.y))); float s=p.own.y/rise; if(flat) s=v;
                    float row=.46, ragged=(Soft(float2(u*7,11))-.5)*.10+(Soft(float2(u*23,floor(s/row)*7.3))-.5)*.09; float h=(s+ragged)/row, k=floor(h), t=frac(h);
                    float near=Fine(q,float2(34,5)), mid=Fine(q,float2(9,2));
                    float strand=Soft(float2(u*46+k*17.3+Soft(float2(u*3,s*2))*1.6,s*3.1)), lock=Soft(float2(u*11+k*5.1,s*1.3)), patch=Soft(q*float2(.55,.8)+3.7);
                    float edge=smoothstep(0,.13,t), lip=smoothstep(.34,.10,t)*edge;
                    half3 dark=tone*half3(.60,.53,.44), pale=saturate(tone*half3(1.17,1.17,1.10));
                    half3 c=lerp(tone,lerp(dark,pale,smoothstep(.15,.85,strand)),.62*near*_Force); c*=1+(lock-.5)*.30*mid*_Force; c*=.93+.16*patch; c=lerp(c,c*half3(.86,.88,.90),smoothstep(.62,.9,Soft(q*.33+9))*.7);
                    c*=lerp(1,lerp(.64,1,edge)+.10*lip,mid*_Force); tone=c; hollow=lerp(1,.75+.25*edge,mid);
                    // The dents of the model made a roof look like crumpled paper: the light sees the slope, the strands give the grain.
                    if(f.y>.18) { float2 w=pow(a.xz,4)+1e-5; w/=w.x+w.y; float3 slope=normalize(float3(sign(f.x)*w.x*rise,max(f.y,.35),sign(f.z)*w.y*rise)); f=normalize(lerp(f,slope,.72)); float3 side=Side(); n=normalize(side*f.x+float3(0,f.y,0)+cross(side,float3(0,1,0))*f.z); shade=lerp(shade,half3(1,1,1)*max(.82,dot(shade,half3(.3,.6,.1))),.55); }
                    lift=(strand*.010*near+lock*.014*mid)*smoothstep(0,.07,t)*smoothstep(1,.93,t)*_Force; shine=.04;
                }
                else if(_Kind<1.5)
                {
                    // Lime laid on by hand, year after year: broad strokes, thin places where the clay shows, splashes of the street at the foot.
                    float near=Fine(q,float2(20,20)); float bend=Soft(q*1.3)*2.2; float stroke=Soft(float2(u*2.1+bend,v*13+bend*2.5)), cloud=Soft(q*.9+5)*.6+Soft(q*2.3)*.4, grain=Soft(q*31);
                    tone*=1+((stroke-.5)*.085*near+(cloud-.5)*.13+(grain-.5)*.045*near)*_Force; half3 clay=half3(.70,.53,.37); tone=lerp(tone,lerp(tone,clay,.55),smoothstep(.70,.86,cloud+(grain-.5)*.12)*.55*_Force);
                    if(!flat) { float foot=saturate(1-(v-.05)/(.50+.35*Soft(float2(u*1.7,2)))); tone=lerp(tone,tone*half3(.72,.63,.50),foot*foot*.75*_Force); } lift=(stroke*.006+cloud*.012)*near*_Force;
                }
                else if(_Kind>5.5)
                {
                    // Cut stone in courses: joints, blocks of their own tone, damp at the foot and under the top.
                    float2 cell=float2(u/.92,v/.44); cell.x+=.5*fmod(abs(floor(cell.y)),2)+.13*Roll(float2(floor(cell.y),5)); float2 id=floor(cell), in1=frac(cell); float2 away=min(in1,1-in1)*float2(.92,.44); float near=Fine(q,float2(9,9)), mid=Fine(q,float2(1.1,2.2)); float r=Roll(id);
                    float cloud=Soft(q*.45)*.6+Soft(q*1.7+3)*.4, grain=Soft(q*27); float joint=1-smoothstep(.010,.030,min(away.x,away.y)+(grain-.5)*.008); if(flat) joint=0;
                    tone*=1+((r-.5)*.20*mid+(cloud-.5)*.20+(grain-.5)*.12*Fine(q,float2(27,27)))*_Force; tone=lerp(tone,tone*half3(1.04,.97,.88),Roll(id+31)*.5*mid); tone*=1-joint*.34*lerp(.25,1,near)*mid*_Force;
                    if(!flat) { float foot=saturate(1-v/(.9+.8*Soft(float2(u*.8,2)))); tone=lerp(tone,tone*half3(.70,.66,.54),foot*.7); tone*=1-.12*smoothstep(.55,.9,Soft(float2(u*2.3,v*.22+8))); } lift=((1-joint)*(.012+r*.004)+grain*.004)*near*_Force;
                }
                else if(_Kind<2.5 || _Kind>4.5)
                {
                    // Grain of the wood: up and down on boards, along the wall on round timber.
                    float2 g=_Kind>4.5?float2(v,u):float2(u,v); float near=Fine(q,float2(26,26)); float wave=Soft(g*float2(5,.7))*1.7; float grain=Soft(float2(g.x*38+wave*4,g.y*1.9)), vein=Soft(float2(g.x*13+wave*2,g.y*.8+7)), cloud=Soft(q*1.1+2);
                    tone*=1+((grain-.5)*.34*near+(vein-.5)*.28*near+(cloud-.5)*.18)*_Force; float2 knot=float2(g.x*3.1,g.y*1.4); float2 kc=floor(knot); float2 kd=frac(knot)-.5-(float2(Roll(kc),Roll(kc+9))-.5)*.5; float eye=length(kd*float2(1,2.2)); if(Roll(kc+3)>.78) tone*=lerp(1,.66+.25*sin(eye*46)*.5,smoothstep(.20,.06,eye)*near*_Force);
                    lift=(grain*.006+vein*.005)*near*_Force;
                }
                else if(_Kind<3.5)
                {
                    // Every tile has its own fire: a little redder, paler, mossier.
                    float2 cell=float2(u/.24,v/.19); cell.x+=.5*fmod(abs(floor(cell.y)),2); float2 id=floor(cell); float near=Fine(q,float2(5,5)); float r=Roll(id), r2=Roll(id+17); tone*=1+((r-.5)*.22)*near*_Force; tone=lerp(tone,tone*half3(1.08,.95,.86),r2*.35*near);
                    float moss=smoothstep(.60,.85,Soft(q*.7+1)*.7+Soft(q*5)*.3); tone=lerp(tone,half3(.40,.42,.24)*(.7+.5*r),moss*.24*_Force); tone*=1+(Soft(q*27)-.5)*.14*Fine(q,float2(27,27)); lift=0;
                }
                else
                {
                    float near=Fine(q,float2(24,24)); float cloud=Soft(q*1.4)*.6+Soft(q*4.1+3)*.4, grain=Soft(q*29); tone*=1+((cloud-.5)*.34+(grain-.5)*.20*near)*_Force;
                    float moss=smoothstep(.62,.85,Soft(q*.8+4))*saturate(f.y*.7+.35); tone=lerp(tone,half3(.38,.42,.26),moss*.38*_Force); lift=(cloud*.016+grain*.006)*near*_Force;
                }
                // The small heights turn the light a little.
                float3 dx=ddx(p.at), dy=ddy(p.at); float3 r1=cross(dy,n), r2=cross(n,dx); float det=dot(dx,r1); float2 slope67=float2(clamp(ddx(lift),-.5*length(dx),.5*length(dx)),clamp(ddy(lift),-.5*length(dy),.5*length(dy))); /* a jump between two tiles is no slope: it drew dotted lines */ float3 tilt=(slope67.x*r1+slope67.y*r2)*sign(det); n=normalize(abs(det)*n-tilt*.9+n*1e-9);

                SurfaceData s=(SurfaceData)0; s.albedo=saturate(tone)*shade; s.smoothness=shine; s.occlusion=hollow; s.alpha=1;
                InputData d=(InputData)0; d.positionWS=p.at; d.positionCS=p.clip; d.normalWS=n; d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(p.at); d.shadowCoord=TransformWorldToShadowCoord(p.at); d.fogCoord=p.light.w; d.bakedGI=SampleSHPixel(p.light.rgb,n); d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(p.clip); d.shadowMask=half4(1,1,1,1);
                half4 c=UniversalFragmentPBR(d,s); c.rgb=MixFog(c.rgb,p.light.w); return half4(c.rgb,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 Vert(Corner c):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(c); float3 at=TransformObjectToWorld(c.at.xyz), n=TransformObjectToWorldNormal(c.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 to=normalize(_LightPosition-at);
                #else
                float3 to=_LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(at,n,to)));
            }
            half4 Frag():SV_Target { return 0; }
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
            #pragma multi_compile_instancing
            float4 Vert(Corner c):SV_POSITION { UNITY_SETUP_INSTANCE_ID(c); return TransformObjectToHClip(c.at.xyz); }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Point { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; };
            Point Vert(Corner c) { UNITY_SETUP_INSTANCE_ID(c); Point p; p.clip=TransformObjectToHClip(c.at.xyz); p.normal=TransformObjectToWorldNormal(c.normal); return p; }
            half4 Frag(Point p):SV_Target { return half4(NormalizeNormalPerPixel(p.normal),0); }
            ENDHLSL
        }
    }
}
