// The ground of the big world: eight paints from two masks in one pass. Lit like URP Lit, so the old meadow in the middle does not stand out.
Shader "Conclusion/Ground"
{
    Properties
    {
        [NoScaleOffset] _Paint0("Meadow, woods, steppe, needles",2D)="red" {}
        [NoScaleOffset] _Paint1("Road, sand, rock, glade",2D)="black" {}
        [NoScaleOffset] _Layers("Paints",2DArray)="" {}
        _Land("Corner x, corner z, side, tile",Vector)=(-240,-240,480,16)
        _Smoothness("Smoothness",Range(0,1))=.05
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Paint0); SAMPLER(sampler_Paint0);
        TEXTURE2D(_Paint1);
        TEXTURE2D_ARRAY(_Layers); SAMPLER(sampler_Layers);
        CBUFFER_START(UnityPerMaterial)
            float4 _Land;
            half _Smoothness;
        CBUFFER_END
        struct Corner { float4 at:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            struct Point { float4 clip:SV_POSITION; float3 at:TEXCOORD0; float3 normal:TEXCOORD1; half fog:TEXCOORD2; half3 light:TEXCOORD3; };
            Point Vert(Corner c)
            {
                Point p;
                p.at=TransformObjectToWorld(c.at.xyz);
                p.clip=TransformWorldToHClip(p.at);
                p.normal=TransformObjectToWorldNormal(c.normal);
                p.fog=ComputeFogFactor(p.clip.z);
                p.light=SampleSHVertex(p.normal);
                return p;
            }
            half4 Frag(Point p):SV_Target
            {
                float2 on=(p.at.xz-_Land.xy)/_Land.z, uv=p.at.xz/_Land.w, dx=ddx(uv), dy=ddy(uv);
                half4 a=SAMPLE_TEXTURE2D(_Paint0,sampler_Paint0,on), b=SAMPLE_TEXTURE2D(_Paint1,sampler_Paint0,on);
                half share[8]={a.r,a.g,a.b,a.a,b.r,b.g,b.b,b.a};
                half4 seen[8];
                half most=0, steep=smoothstep(.80,.62,normalize(p.normal).y);
                int i;
                UNITY_UNROLL for(i=0;i<8;i++)
                {
                    seen[i]=0;
                    UNITY_BRANCH if(share[i]>.004)
                    {
                        seen[i].rgb=SAMPLE_TEXTURE2D_ARRAY_GRAD(_Layers,sampler_Layers,uv,i,dx,dy).rgb;
                        // Rock on a steep wall is painted from the side.
                        if(i==6 && steep>0)
                        {
                            half side=smoothstep(.3,.7,abs(p.normal.x)/(abs(p.normal.x)+abs(p.normal.z)));
                            float2 fromZ=float2(p.at.x,p.at.y)/_Land.w, fromX=float2(p.at.z,p.at.y)/_Land.w;
                            half3 wall=lerp(SAMPLE_TEXTURE2D_ARRAY_GRAD(_Layers,sampler_Layers,fromZ,i,dx,dy).rgb,SAMPLE_TEXTURE2D_ARRAY_GRAD(_Layers,sampler_Layers,fromX,i,dx,dy).rgb,side);
                            // Beds of stone, a little darker and lighter.
                            wall*=.94+.10*sin(p.at.y*3.1+sin(p.at.x*.23)+sin(p.at.z*.19)*1.2)*steep;
                            seen[i].rgb=lerp(seen[i].rgb,wall,steep);
                        }
                        // Lighter grains of a paint come through first, so borders look worn and not airbrushed.
                        seen[i].a=share[i]+saturate(share[i]*4)*(dot(seen[i].rgb,half3(.3,.6,.1))-.5)*.55;
                        most=max(most,seen[i].a);
                    }
                }
                half3 sum=0; half all=1e-4;
                UNITY_UNROLL for(i=0;i<8;i++) { half w=max(0,seen[i].a-most+.30)*step(.004,share[i]); sum+=seen[i].rgb*w; all+=w; }

                SurfaceData s=(SurfaceData)0;
                s.albedo=sum/all; s.smoothness=_Smoothness; s.occlusion=1; s.alpha=1;
                InputData d=(InputData)0;
                d.positionWS=p.at;
                d.positionCS=p.clip;
                d.normalWS=normalize(p.normal);
                d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(p.at);
                d.shadowCoord=TransformWorldToShadowCoord(p.at);
                d.fogCoord=p.fog;
                d.bakedGI=SampleSHPixel(p.light,d.normalWS);
                d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(p.clip);
                d.shadowMask=half4(1,1,1,1);
                half4 c=UniversalFragmentPBR(d,s);
                c.rgb=MixFog(c.rgb,p.fog);
                return half4(c.rgb,1);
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
            float4 Vert(Corner c):SV_POSITION { return TransformObjectToHClip(c.at.xyz); }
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
            struct Point { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; };
            Point Vert(Corner c) { Point p; p.clip=TransformObjectToHClip(c.at.xyz); p.normal=TransformObjectToWorldNormal(c.normal); return p; }
            half4 Frag(Point p):SV_Target { return half4(NormalizeNormalPerPixel(p.normal),0); }
            ENDHLSL
        }
    }
}
