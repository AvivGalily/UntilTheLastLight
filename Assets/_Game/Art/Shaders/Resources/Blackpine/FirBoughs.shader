Shader "Last Light/Silver fir"
{
    Properties
    {
        _Bark ("Trunk",2D)="white"{}
        _Needles ("Branch",2D)="white"{}
        _BarkNormal ("Bark relief",2D)="bump"{}
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Bark);SAMPLER(sampler_Bark);
        TEXTURE2D(_Needles);SAMPLER(sampler_Needles);
        TEXTURE2D(_BarkNormal);SAMPLER(sampler_BarkNormal);
        float _WeatherSeconds;
        struct App
        {
            float4 vertex:POSITION;
            float3 normal:NORMAL;
            float2 uv:TEXCOORD0;
            half4 color:COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Out
        {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            half3 n:TEXCOORD1;
            float2 uv:TEXCOORD2;
            half4 color:COLOR;
            half fog:TEXCOORD3;
        };
        Out Vert(App i)
        {
            UNITY_SETUP_INSTANCE_ID(i);
            Out o;
            o.world=TransformObjectToWorld(i.vertex.xyz);
            float gust=dot(o.world.xz,float2(.28,.47))+_WeatherSeconds*.81;
            float strength=saturate(o.world.y*.119);
            float ripple=sin(gust)*.088+sin(gust*1.74+.7)*.036;
            o.world.xz+=float2(1,.62)*strength*ripple;
            o.world.y+=i.color.a*(.028*sin(gust*3.1)+.03*sin(gust*.65));
            o.pos=TransformWorldToHClip(o.world);
            o.n=TransformObjectToWorldNormal(i.normal);o.uv=i.uv;o.color=i.color;
            o.fog=ComputeFogFactor(o.pos.z);
            return o;
        }
        half4 Depth(Out i):SV_Target
        {
            if(i.color.a>.5h)clip(SAMPLE_TEXTURE2D(_Needles,sampler_Needles,i.uv).a-.33h);
            return 0;
        }
        ENDHLSL
        Pass
        {
            Name "Fir"
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog
            half4 Frag(Out i):SV_Target
            {
                half3 n=normalize(i.n);
                half3 base=i.color.rgb;
                half leaves=i.color.a;
                if(leaves>.5h)
                {
                    half4 branch=SAMPLE_TEXTURE2D(_Needles,sampler_Needles,i.uv);
                    clip(branch.a-.33h);
                    base*=branch.rgb*half3(.9,.89,1.2);
                }
                else
                {
                    base*=SAMPLE_TEXTURE2D(_Bark,sampler_Bark,i.uv).rgb;
                    half3 relief=UnpackNormal(SAMPLE_TEXTURE2D(_BarkNormal,sampler_BarkNormal,i.uv));
                    half3 tangent=normalize(cross(half3(.001,1,.002),n));
                    n=normalize(n+.81*(tangent*relief.x+cross(n,tangent)*relief.y));
                }
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                half grazing=pow(1-saturate(dot(view,n)),4);
                half filterLight=lerp(saturate(dot(n,sun.direction)),.28+.52*abs(dot(n,sun.direction)),leaves);
                half3 lit=base*(SampleSH(n)+sun.color*sun.shadowAttenuation*filterLight*.38);
                lit+=sun.color*(.009h+.024h*leaves)*grazing*sun.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count=GetAdditionalLightsCount();
                for(uint index=0;index<count;index++)
                {
                    Light lamp=GetAdditionalLight(index,i.world,half4(1,1,1,1));
                    half diffuse=lerp(saturate(dot(n,lamp.direction)),.3+.26*abs(dot(n,lamp.direction)),leaves);
                    half sheen=pow(saturate(dot(n,SafeNormalize(lamp.direction+view))),18);
                    lit+=(base*diffuse*.42+.012h*sheen)*lamp.color*lamp.distanceAttenuation*lamp.shadowAttenuation;
                }
                #endif
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"}
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
