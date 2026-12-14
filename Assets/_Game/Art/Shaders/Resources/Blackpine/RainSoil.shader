Shader "Last Light/Rain-soaked forest floor"
{
    Properties
    {
        _BaseMap ("Earth",2D)="white"{}
        _BumpMap ("Humus relief",2D)="bump"{}
        _Gravel ("Gravel",2D)="white"{}
        _Pebbles ("Gravel relief",2D)="bump"{}
        _Canopy ("Root shade",2D)="black"{}
        _Track ("Track width",Float)=0
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
        Pass
        {
            Name "RainSoil"
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BlackpineNoise);SAMPLER(sampler_BlackpineNoise);
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Gravel);SAMPLER(sampler_Gravel);
            TEXTURE2D(_Canopy);SAMPLER(sampler_Canopy);
            TEXTURE2D(_Pebbles);SAMPLER(sampler_Pebbles);
            float _WeatherSeconds;
            CBUFFER_START(UnityPerMaterial)
                half _Track;
            CBUFFER_END
            struct Attributes {float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 normal:NORMAL;};
            struct Varyings {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;half fog:TEXCOORD2;half3 normalWS:TEXCOORD3;};
            Varyings Vert(Attributes a)
            {
                Varyings o;
                o.w=TransformObjectToWorld(a.vertex.xyz);o.pos=TransformWorldToHClip(o.w);
                o.normalWS=TransformObjectToWorldNormal(a.normal);
                o.fog=ComputeFogFactor(o.pos.z);o.uv=a.uv;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.w.xz;
                float2 uv=p*.375;
                float2 map=p.x>400?p-float2(594,150):p-float2(62,0);
                float roots=SAMPLE_TEXTURE2D(_Canopy,sampler_Canopy,map/416+.5).r;
                half3 noise=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,p*.032).rgb;
                half3 grain=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,p*.185).rgb;
                float crossway=abs(i.uv.x*2-1);
                float edge=crossway+(noise.r-.5)*.51+(grain.r-.5)*.34+(grain.b-.5)*.083;
                float path=_Track>0?(1-smoothstep(.39,.88,edge))*(1-smoothstep(.8,.991,crossway)):0;
                float tracks=1-smoothstep(.032,.122,abs(crossway+grain.r*.05-.282));
                float wheel=_Track>2?tracks*path:0;
                half3 soil=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                half3 gravel=SAMPLE_TEXTURE2D(_Gravel,sampler_Gravel,uv*1.72).rgb;
                half3 n=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv),.77h);
                half3 stone=UnpackNormalScale(SAMPLE_TEXTURE2D(_Pebbles,sampler_Pebbles,uv*1.72),.68h);
                n=lerp(n,stone,path);
                half3 base=lerp(soil*half3(.74,.83,.69),gravel*half3(.66,.59,.48),path);
                base*=lerp(.47,1.25,noise.g)*lerp(.77,1.1,grain.g)*(1-.49*wheel);
                float pool=noise.r*.48+grain.r*.31+grain.g*.16+.055*grain.b+.047*wheel;
                float wet=smoothstep(.41,.68,pool);
                float water=smoothstep(.624,.656,pool)*saturate(path+.36)*(1-roots);
                base*=lerp(half3(1,1,1),half3(.19,.25,.16),roots);
                float2 ripples=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,p*.37+_WeatherSeconds*float2(.009,.014)).rg-.5;
                n.xy=lerp(n.xy,ripples*.029,water);
                half3 up=normalize(half3(n.x,max(.45h,n.z),n.y));
                half3 normal=i.normalWS.y<.4?normalize(i.normalWS):up;
                InputData d=(InputData)0;
                d.positionWS=i.w;d.normalWS=normal;d.shadowCoord=TransformWorldToShadowCoord(i.w);
                d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);
                d.bakedGI=SampleSH(normal);d.shadowMask=half4(1,1,1,1);
                SurfaceData s=(SurfaceData)0;
                s.albedo=base*(1-wet*.45-water*.32);s.alpha=1;
                s.smoothness=lerp(.18+.27*wet,.88,water);
                s.occlusion=saturate(.68+grain.g*.4)*(1-.63*roots);s.normalTS=n;
                half4 color=UniversalFragmentPBR(d,s);
                // Cool, broken sky reflections through the crowns. A covered
                // surface and the vertical sides of the stair cut stay matte.
                float3 r=reflect(-d.viewDirectionWS,normal);
                float fresnel=pow(1-saturate(dot(normal,d.viewDirectionWS)),3);
                float canopy=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,r.xz*.24+p*.006).r;
                float reflection=(.21+fresnel*.79)*water*smoothstep(.2,.64,canopy)*saturate(i.normalWS.y);
                color.rgb+=half3(.064,.115,.163)*reflection*saturate(_MainLightColor.b*6);
                float peak=max(color.r,max(color.g,color.b));
                color.rgb/=1+max(peak-.53,0)*1.25;
                // Ground patches extend behind the camera. Splitting fog at their vertices
                // would leave a line where the finer road tessellation begins.
                float eyeDistance=max(0,-TransformWorldToView(i.w).z);
                float density=eyeDistance*unity_FogParams.x;
                color.rgb=lerp(unity_FogColor.rgb,color.rgb,exp2(-density*density));
                return half4(color.rgb,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
