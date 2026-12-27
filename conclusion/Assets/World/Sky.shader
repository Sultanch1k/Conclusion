// The sky of the big world. The horizon has the colour of the fog, so far hills melt into it.
Shader "Conclusion/Sky"
{
    Properties
    {
        _Top("Day, above",Color)=(.20,.45,.72,1)
        _Mid("Day, lower",Color)=(.52,.74,.86,1)
        _NightTop("Night, above",Color)=(.02,.04,.10,1)
        _NightMid("Night, lower",Color)=(.07,.11,.21,1)
        _Dusk("Low sun",Color)=(1,.62,.40,1)
        _Cover("Clouds",Range(0,1))=.5
        _Day("Daylight",Range(0,1))=1
        _Gold("Low sun share",Range(0,1))=0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Mid, _NightTop, _NightMid, _Dusk;
                half _Cover, _Day, _Gold;
            CBUFFER_END
            struct Point { float4 clip:SV_POSITION; float3 way:TEXCOORD0; };
            Point Vert(float4 at:POSITION) { Point p; p.clip=TransformObjectToHClip(at.xyz); p.way=at.xyz; return p; }

            float Hash(float2 p) { p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
            float Lump(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*f*(f*(f*6-15)+10);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            float Cloud(float2 p)
            {
                float v=0, k=.5;
                for(int i=0;i<4;i++) { v+=k*Lump(p); p=mul(float2x2(1.6,1.2,-1.2,1.6),p)+3.1; k*=.5; }
                return v/.94;
            }
            half4 Frag(Point p):SV_Target
            {
                float3 d=normalize(p.way);
                float up=saturate(d.y);
                half3 lamp=_MainLightColor.rgb/max(.001,max(_MainLightColor.r,max(_MainLightColor.g,_MainLightColor.b)));
                half3 c=lerp(lerp(_NightMid.rgb,_NightTop.rgb,pow(up,.6)),lerp(_Mid.rgb,_Top.rgb,pow(up,.6)),_Day);
                float s=dot(d,_MainLightPosition.xyz), at=saturate(s);
                // Warm light spreads low around the evening sun.
                c=lerp(c,_Dusk.rgb,_Gold*.75*saturate(1-up*2.4)*(.35+.65*saturate(s*.5+.5)));
                // Stars.
                float2 grid=float2(atan2(d.x,d.z)*60,d.y*95), cell=floor(grid);
                float lot=Hash(cell);
                c+=step(.985,lot)*smoothstep(.28,.02,length(frac(grid)-.5))*frac(lot*913)*.9*(1-_Day)*smoothstep(.05,.3,d.y);
                // The sun by day, the moon by night.
                half night=1-_Day;
                c+=lamp*(pow(at,9)*.10+pow(at,120)*.30)*lerp(.35,1,_Day);
                float disc=smoothstep(lerp(.99925,.9990,night),lerp(.99955,.9992,night),s);
                c=lerp(c,lerp(half3(.86,.92,1),half3(1.6,1.45,1.15),_Day),disc);
                // Soft heaps of cloud that drift slowly.
                if(d.y>.02)
                {
                    float2 q=d.xz/(d.y+.16)*1.15+_Time.y*float2(.0035,.0012);
                    float body=Cloud(q), low=lerp(.72,.40,_Cover), mass=smoothstep(low,low+.20,body);
                    float lit=saturate(.62+(body-Cloud(q+_MainLightPosition.xz*.16))*3.2);
                    half3 bright=lerp(half3(.16,.20,.31),lerp(half3(1,.99,.96),lerp(half3(1,.99,.96),_Dusk.rgb,.7),_Gold),_Day), dim=lerp(half3(.07,.09,.17),lerp(half3(.62,.71,.80),half3(.56,.46,.52),_Gold),_Day);
                    c=lerp(c,lerp(dim,bright,lit)+lamp*pow(at,14)*.12*_Day,mass*.93*smoothstep(.02,.16,d.y));
                }
                c=lerp(unity_FogColor.rgb,c,smoothstep(-.01,.20,d.y));
                return half4(c+(Hash(p.clip.xy)-.5)/255,1);
            }
            ENDHLSL
        }
    }
}
