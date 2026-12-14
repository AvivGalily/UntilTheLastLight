Shader "Last Light/Rain worn surfaces"
{
    Properties
    {
        _MainTex("Albedo",2D)="white" {}
        [Normal] _Relief("Relief",2D)="bump" {}
        _Mottle("Secondary surface",2D)="white" {}
        _Finish("Surface",Float)=1
        _Hot("Firelight",Float)=0
        _Power("Luminance",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Carapace"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Finish, _Power, _Hot;
            CBUFFER_END
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            TEXTURE2D(_Relief);SAMPLER(sampler_Relief);
            TEXTURE2D(_Mottle);SAMPLER(sampler_Mottle);
            TEXTURE2D(_BlackpineNoise);SAMPLER(sampler_BlackpineNoise);
            struct App {float4 p:POSITION;float3 normal:NORMAL;half4 dye:COLOR;float2 relief:TEXCOORD0;};
            struct Out
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 p:TEXCOORD1;
                half3 localN:TEXCOORD2;
                half4 dye:COLOR;
                float3 detail:TEXCOORD3;
            };
            Out Vertex(App a)
            {
                Out i;
                i.p=a.p.xyz;i.world=TransformObjectToWorld(i.p);
                i.clip=TransformWorldToHClip(i.world);
                i.localN=a.normal;i.dye=a.dye;
                i.detail=float3(a.relief,ComputeFogFactor(i.clip.z));
                return i;
            }
            half3 pigment(float3 p,half3 w)
            {
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.zy).rgb*w.x+
                       SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.xz).rgb*w.y+
                       SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.xy).rgb*w.z;
            }
            half3 weather(float3 p,half3 w)
            {
                return SAMPLE_TEXTURE2D(_Mottle,sampler_Mottle,p.zy).rgb*w.x+
                       SAMPLE_TEXTURE2D(_Mottle,sampler_Mottle,p.xz).rgb*w.y+
                       SAMPLE_TEXTURE2D(_Mottle,sampler_Mottle,p.xy).rgb*w.z;
            }
            half3 gradient(float3 p,half3 w)
            {
                half2 a=UnpackNormal(SAMPLE_TEXTURE2D(_Relief,sampler_Relief,p.zy)).xy;
                half2 b=UnpackNormal(SAMPLE_TEXTURE2D(_Relief,sampler_Relief,p.xz)).xy;
                half2 c=UnpackNormal(SAMPLE_TEXTURE2D(_Relief,sampler_Relief,p.xy)).xy;
                return half3(0,a.y,a.x)*w.x+half3(b.x,0,b.y)*w.y+half3(c.xy,0)*w.z;
            }
            half3 shade(Light l,half3 n,half3 v,half3 tint,half3 gloss,half smoothness)
            {
                half lambert=saturate(dot(l.direction,n));
                half h=saturate(dot(n,SafeNormalize(l.direction+v)));
                half spec=pow(h,smoothness);
                return l.color*l.distanceAttenuation*l.shadowAttenuation*lambert*(tint+spec*gloss);
            }
            half4 Fragment(Out i):SV_Target
            {
                half3 n=SafeNormalize(i.localN);
                half3 w=n*n;w*=w;w/=max(.001h,w.x+w.y+w.z);
                float3 p=i.p*lerp(1.83,.67,saturate(_Finish));
                float2 scatter=p.xy+p.z*float2(.57,-.36);
                half3 var=SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,scatter*.36).rgb;
                half3 skin=pigment(p,w);
                half3 layer=weather(p*1.87+.33,w);
                half3 grain=gradient(p,w);
                half3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half ao=saturate(1-i.detail.x);
                half3 tint,gloss;
                half smoothness;
                half3 emission=0;
                half3 color=i.dye.rgb;
                if(_Finish>1.5)
                {
                    tint=(skin*.88+layer*.56+.027)*color;
                    gloss=half3(.048,.048,.062);
                    smoothness=26;
                    grain*=.73;
                }
                else if(_Finish>.5)
                {
                    half ridge=saturate(layer.g*5);
                    half cell=dot(skin,half3(.32,.52,.16));
                    half cut=1-smoothstep(.006,.033,abs(var.r+cell*.43+layer.r*.24-.545));
                    half mottled=smoothstep(.18,.54,cell+var.g*.24);
                    half tissue=saturate((color.r-color.g*2.5)*8);
                    half ivory=saturate((color.r-.29)*4)*(1-tissue);
                    half3 plate=lerp(half3(.43,.61,.7),half3(1.41,1.11,.78),mottled);
                    plate*=.45+skin*2.43+ridge*.31;
                    tint=color*lerp(plate,half3(1.32,.73,.56),tissue);
                    tint=lerp(tint,color*(.69+skin*1.32),ivory);
                    tint=lerp(tint,tint*half3(.85,.17,.12),cut*.86*(1-ivory));
                    half wet=saturate(.25+.47*tissue+.34*mottled+.27*ridge);
                    gloss=lerp(half3(.051,.061,.062),half3(.3,.251,.194),wet);
                    smoothness=lerp(28,123,wet);
                    grain*=.62;
                    grain+=.051*(var.bgr-.5);
                    emission=color*i.dye.a*_Power;
                    emission+=half3(1,.058,.007)*_Hot*(.046+cut*.38+(.56-.52*ao));
                }
                else
                {
                    // Rust collects beneath chipped paint, leaving the corners polished.
                    half edge=smoothstep(.24,.93,i.detail.y);
                    half abrasion=saturate(edge*(.22+skin.g+.46*var.r)+.48*smoothstep(.45,.75,skin.g));
                    half oxide=smoothstep(.023,.13,layer.r-layer.g)*(.25+.75*var.g);
                    half scratch=smoothstep(.63,.81,SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,
                        float2((p.x+p.y)*19.2,p.z*.63+p.x*.24)).g);
                    tint=color*(.47+skin*1.46);
                    tint=lerp(tint,half3(.122,.049,.019),oxide*.71);
                    tint=lerp(tint,half3(.294,.298,.28),saturate(.46*abrasion+.27*scratch));
                    gloss=half3(.204,.235,.256)*(.52+.56*edge+.36*skin.g-.37*oxide);
                    smoothness=43+54*abrasion;
                    grain*=.34;
                }
                n=TransformObjectToWorldNormal(SafeNormalize(n+grain-n*dot(grain,n)));
                half rim=pow(1-saturate(dot(n,v)),3);
                half sky=saturate(.46+.53*n.y);
                half3 lit=tint*(SampleSH(n)+half3(.127,.154,.184)*(.68+sky));
                lit+=saturate(_Finish)*tint*(.21+.12*sky)*half3(1,.91,.87);
                lit+=(.14+rim*.81)*gloss*half3(.43,.62,.83)*sky;
                Light moon=GetMainLight(TransformWorldToShadowCoord(i.world));
                lit+=shade(moon,n,v,tint,gloss,smoothness);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count=GetAdditionalLightsCount();
                for(uint j=0;j<count;j++)
                    lit+=shade(GetAdditionalLight(j,i.world,half4(1,1,1,1)),n,v,tint,gloss,smoothness);
                #endif
                return half4(MixFog(lit*ao+emission,i.detail.z),1);
            }
            ENDHLSL
        }
        UsePass "Last Light/Black iron/ShadowCaster"
    }
}
