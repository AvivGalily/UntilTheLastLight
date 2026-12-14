Shader "Last Light/Black iron"
{
    Properties { _Power("Luminance",Float)=0 _Finish("Finish",Float)=0 _Hot("Heat",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Power, _Finish, _Hot;
        CBUFFER_END
        struct App { float4 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
        struct Out { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 local:TEXCOORD1; half3 n:TEXCOORD2; half4 dye:COLOR; float fog:TEXCOORD3; };
        Out vert(App a)
        {
            Out o;
            o.p=TransformObjectToWorld(a.pos.xyz);
            o.clip=TransformWorldToHClip(o.p);
            o.n=TransformObjectToWorldNormal(a.normal);
            o.local=a.pos.xyz;o.dye=a.color;o.fog=ComputeFogFactor(o.clip.z);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Glaze"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog
            TEXTURE2D(_BlackpineNoise); SAMPLER(sampler_BlackpineNoise);
            float patina(float2 uv){return SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,uv).r;}
            half3 shade(Light l,half3 n,half3 v,half3 tint,half gloss)
            {
                half nl=saturate(dot(l.direction,n));
                half h=saturate(dot(n,SafeNormalize(l.direction+v)));
                return l.color*l.distanceAttenuation*l.shadowAttenuation*nl*(tint+gloss*pow(h,36));
            }
            half4 frag(Out i):SV_Target
            {
                if(_Finish<0)return half4(i.dye.rgb*_Power,1);
                half3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.p);
                float2 q=i.local.xy+i.local.z*float2(.611,.389);
                float a=patina(q*.68),b=patina(q*float2(2.1,.7)+.38);
                float d=patina(q*5.3+.14);
                half3 col=i.dye.rgb;
                if(_Finish>1.5)
                {
                    float2 uv=i.local.xy*.49+float2(i.local.z*.46,_Time.y*1.33);
                    float billow=patina(uv)+.63*patina(uv*2.31+.22);
                    float hot=saturate((billow-.45)*1.28+(.67+i.local.z)*.42);
                    half3 plume=lerp(half3(.52,.009,.001),half3(3.1,.32,.012),hot);
                    plume+=half3(2.3,1.16,.32)*smoothstep(.78,1,hot);
                    return half4(plume*(.45+.91*i.dye.a),1);
                }
                half rough=lerp(.043,.17,saturate(_Finish));
                half rim=pow(1-saturate(dot(n,v)),3);
                n=normalize(n+.16*float3(d-b,a-d,b-a));
                half3 base=col*(.48+.59*a+.52*b+.33*d);
                base=lerp(base,half3(.17,.052,.012),.36*smoothstep(.6,.83,b)*saturate(1-_Finish));
                half3 c=base*(SampleSH(n)+half3(.11,.135,.16))+rim*half3(.047,.069,.085);
                if(_Finish>.85)
                {
                    float3 f=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,q*1.13+.127).rgb;
                    float3 r=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,q*.254-.31).rgb;
                    float vein=1-smoothstep(.007,.049,abs(r.r+.27*f.g+.031*d-.68));
                    float plates=smoothstep(.32,.71,.56*r.g+.44*f.r);
                    base=lerp(base*.41,base*1.7,plates);
                    base=lerp(base,base*half3(1.38,.35,.27),.88*vein);
                    n=normalize(n+(.34*f.bgr+.16*r.gbr-.25)*.98);
                    rough*=.43+1.75*f.g;
                    c=base*(SampleSH(n)+half3(.18,.164,.145))+.036*rim;
                    c+=half3(.14,.042,.017)*rim*(.4+f.g)*saturate(dot(n,half3(.34,.36,.37)));
                }
                else if(_Finish>.51)
                {
                    c=base*(SampleSH(n)+half3(.21,.22,.24))+.019*rim;
                    base*=.52+.89*smoothstep(.22,.66,d);
                }
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
                c+=shade(sun,n,v,base,rough);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count=GetAdditionalLightsCount();
                for(uint j=0;j<count;j++)c+=shade(GetAdditionalLight(j,i.p,half4(1,1,1,1)),n,v,base,rough);
                #endif
                float glow=i.dye.a*_Power;
                if(_Finish<.5 && i.dye.a>.01)
                {
                    float flutes=pow(abs(sin(atan2(i.local.x,i.local.z)*28)),6);
                    float fresnel=1-saturate(dot(n,v));
                    float core=pow(saturate(1-abs(i.local.y)*5.2),2);
                    glow*=.42+.47*flutes+.87*core+.14*d;
                    c=c*.14+half3(.05,.09,.11)*fresnel+.17*flutes*rim;
                    col=lerp(col,half3(1,.89,.52),core*.75);
                }
                c+=col*glow;
                c+=_Hot*half3(1,.084,.017)*(.058+rim*.56);
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ColorMask 0 ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex depth
            #pragma fragment mask
            float3 _LightDirection,_LightPosition;
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 depth(App a):SV_POSITION
            {
                float3 p=TransformObjectToWorld(a.pos.xyz);
                #ifdef _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l=normalize(_LightPosition-p);
                #else
                float3 l=_LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,TransformObjectToWorldNormal(a.normal),l)));
            }
            half4 mask():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
