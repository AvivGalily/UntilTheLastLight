Shader "Last Light/Crawler skin"
{
    Properties
    {
        _BaseMap("Skin",2D)="white"{}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _BumpMap("Skin pores",2D)="bump"{}
        _BumpScale("Normal strength",Range(0,2))=.75
        _AnatomyMap("Rest-pose human skin atlas",2D)="white"{}
        _UseSkinAtlas("Use anatomical UV2 atlas",Range(0,1))=0
        _WorldSkin("Static human skin projection",Range(0,1))=0
        _CadaverDecay("Cadaver discoloration",Range(0,1))=0
        _CinderDecay("Necrotic veins and mottled tissue",Range(0,1))=0
        _Hide("Creature material profile",Float)=0
        _EyeReturn("Eye reflection",Range(0,1))=0
        _Weathering("Skin grain",Range(0,1))=0
        _VeinDepth("Raised capillaries",Range(0,1))=0
        _CharAmount("Burned tissue",Range(0,1))=0
        _BurnAway("Ash dissolution",Range(0,1))=0
        _FogFade("Concealment in distant mist",Range(0,1))=0
        _SkinTileScale("Human skin repeats per metre",Float)=3.2
        _MetallicGlossMap("Skin mask",2D)="white"{}
        _OcclusionMap("Occlusion",2D)="white"{}
        _OcclusionStrength("Occlusion strength",Range(0,1))=.55
        _Smoothness("Smoothness",Range(0,1))=1
        _SkinSpecular("Dielectric reflectance",Range(.01,.08))=.04
        _Subsurface("Warm skin light diffusion",Range(0,.5))=0
        _HighlightRolloff("Close flashlight highlight rolloff",Range(0,3))=1.4
        _IlluminanceRolloff("Human surface close-light response",Range(0,3))=0
        _Cutoff("Cutoff",Range(0,1))=.5
        _AlphaClip("Hair cutout",Float)=0
        _BloodAmount("Blood and bruising",Range(0,1))=0
        _Lacerations("Visible cuts",Range(0,1))=0
        _Wound0("Wound centre / radius",Vector)=(0,0,0,.2)
        _Wound1("Secondary wound / radius",Vector)=(0,0,0,.1)
    }
    SubShader
    {
        Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Hide;
        float4 _BaseMap_ST;half4 _BaseColor;
        half _BumpScale,_OcclusionStrength,_Smoothness,_HighlightRolloff,_Cutoff;
        half _UseSkinAtlas,_SkinSpecular,_Subsurface;
        half _WorldSkin,_SkinTileScale,_CadaverDecay,_CinderDecay,_CharAmount,_BurnAway,_FogFade;
        half _IlluminanceRolloff,_VeinDepth,_EyeReturn,_Weathering;
        half _BloodAmount,_Lacerations,_AlphaClip;float4 _Wound0,_Wound1;
        CBUFFER_END
        TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
        TEXTURE2D(_AnatomyMap);SAMPLER(sampler_AnatomyMap);
        TEXTURE2D(_MetallicGlossMap);SAMPLER(sampler_MetallicGlossMap);
        TEXTURE2D(_OcclusionMap);SAMPLER(sampler_OcclusionMap);
        // Pigment and relief live in the undeformed mesh, so stretching a
        // shoulder or opening the jaw never moves a pattern across its skin.
        TEXTURE2D(_BlackpineNoise); SAMPLER(sampler_BlackpineNoise);
        float2 Grain(float3 p)
        {
            float2 a=p.xy+float2(.61,-.87)*p.z,b=p.yz+float2(-.84,.39)*p.x;
            return SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,a).rg*.53+
                   SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,b).gr*.47;
        }
        float Cove(float3 p,float3 radii){return 1-smoothstep(.54,1.06,length(p/radii));}
        void Hide(float4 rest,half4 tint,inout half3 pigment,inout half wet,inout float height)
        {
            float3 p=rest.xyz;
            float x=abs(p.x);
            float3 mirror=float3(x,p.yz);
            float2 stain=Grain(p*1.18),patchNoise=Grain(p*6.81),pore=Grain(p*28.3);
            float aoLoss=1-saturate(rest.w);
            float freckle=smoothstep(.61,.74,patchNoise.g*.7+pore.x*.3);
            float spot=stain.x*.6+patchNoise.y*.4;
            float leached=smoothstep(.39,.68,spot);
            float raw=1-smoothstep(.23,.48,stain.g+.25*(patchNoise.r-.5));
            float grain=pore.x*.7+patchNoise.x*.3-.5;
            float micro=(1-smoothstep(.002,.009,length(fwidth(p))));
            height=.0009*grain*micro+.0017*(patchNoise.y-.5)-.00046*freckle;
            if(_Hide<2.5)
            {
                bool walker=_Hide<1.5;
                float socket=walker?Cove(mirror-float3(.108,1.69,.824),float3(.126,.123,.16)):
                                     Cove(mirror-float3(.084,.839,.324),float3(.105,.083,.117));
                float rawMouth=walker?Cove(mirror-float3(.105,1.42,.941),float3(.137,.285,.116)):
                                       Cove(mirror-float3(.071,.62,.398),float3(.105,.132,.146));
                float joint=walker?smoothstep(.28,.64,x):smoothstep(.16,.45,x);
                float fold=p.y*(walker?163:224)+p.z*37+stain.r*7+patchNoise.x*1.7;
                float tendon=sin(fold)*.5+.5;
                float trench=smoothstep(.83,.97,tendon)*(.19+.81*joint)*leached;
                float bruising=saturate(socket*.88+rawMouth*.75+raw*.44+aoLoss*.74);
                half luminance=dot(pigment,half3(.34,.59,.07));
                pigment=lerp(pigment,luminance*half3(.76,.87,.91),.28+.36*leached);
                pigment*=lerp(half3(.58,.41,.43),half3(1.13,1.08,.93),leached);
                pigment*=lerp(half3(1,1,1),half3(.42,.105,.177),bruising);
                pigment*=lerp(half3(1,1,1),half3(.10,.075,.088),socket*.84);
                pigment*=1-.29*trench-.42*freckle;
                float scab=(1-smoothstep(.005,.063,abs(stain.y+patchNoise.y*.14-.44)))*raw;
                pigment=lerp(pigment,half3(.071,.007,.005),scab*.8);
                height+=.0025*scab-.0027*trench+.0018*spot;
                wet=lerp(.31,.63,saturate(patchNoise.x*.53+rawMouth*.64+raw*.57));
            }
            else if(_Hide<3.5)
            {
                // Two-tone guard hairs, pale chin and charcoal dorsal saddle.
                float saddle=smoothstep(.54,.89,p.y+.22*(stain.x-.5))*(1-smoothstep(.21,.5,p.z));
                pigment*=lerp(half3(.88,.89,.92),half3(.33,.41,.49),saddle);
                pigment*=lerp(half3(.49,.39,.34),half3(1.2,1.22,1.23),leached);
                wet=.20+.085*patchNoise.x;
            }
            else if(_Hide<4.5)
            {
                // Amphibian dorsal bands, pale ventral folds and raised scutes.
                float ventral=Cove(mirror-float3(0,1.21,.205),float3(.237,.73,.203));
                float cheek=Cove(mirror-float3(.157,1.944,.054),float3(.111,.162,.172));
                float eye=Cove(mirror-float3(.115,2.02,.115),float3(.06,.055,.08));
                float2 lattice=float2(x+p.z*.51,p.y+p.z*.67)*float2(53,81)+stain.xy*.57;
                lattice.x+=.5*floor(lattice.y);
                float2 cell=frac(lattice)-.5;
                float scale=(1-smoothstep(.29,.58,length(cell)))*(1-smoothstep(.22,.93,length(fwidth(p.yx))*53));
                float stripes=smoothstep(.53,.9,.5+.5*sin(p.y*37+x*13+p.z*11+stain.y*6));
                float mottled=saturate(.18+spot+.34*(stain.g-.5)-.31*stripes+.085*scale);
                half3 cool=lerp(half3(.005,.009,.022),half3(.075,.26,.23),mottled*mottled);
                pigment=lerp(pigment,cool,.76);
                pigment=lerp(pigment,half3(.27,.27,.158)*(.6+patchNoise.g*.56),ventral*.79);
                pigment=lerp(pigment,half3(.178,.023,.031),cheek*.76);
                pigment*=1-.9*eye-.38*freckle;
                wet=.48+.146*scale+grain*.22;
                height+=.0029*scale+.0021*leached-.0011*freckle;
            }
            else if(_Hide<5.5)
            {
                // Interior tissue absorbs direct light, especially behind teeth.
                pigment=half3(.014,.0007,.0021)*(.42+patchNoise.y);
                wet=.19;height*=.38;
            }
            else if(_Hide<6.5)
            {
                pigment=lerp(pigment,half3(.58,.483,.293),.56)*lerp(.3,1,leached);
                pigment=lerp(pigment,half3(.075,.018,.009),smoothstep(.18,.52,aoLoss));
                wet=.41+patchNoise.y*.14;height*=.29;
            }
            else if(_Hide<7.5)
            {
                pigment=lerp(pigment,half3(.53,.429,.33)*(.3+leached*.86),.79);
                pigment*=1-freckle*.53;
                wet=.26+patchNoise.y*.085;
            }
            else
            {
                pigment=tint.rgb*lerp(.24,1.22,leached)*(1-freckle*.46);
                wet=tint.a*(.8+pore.g*.34);
                height*=.44;
            }
            pigment*=lerp(.19,1,saturate(rest.w*1.18));
        }
        float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float Noise(float2 p)
        {
            float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
        }
        float Ash(float2 uv){return Noise(uv*57)*.65+Noise(uv*137)*.35;}
        void ClipSurface(float2 uv)
        {
            if(_AlphaClip>.5)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).a-_Cutoff);
            if(_BurnAway>0)clip(Ash(uv)-_BurnAway);
            if(_FogFade>0)clip(Ash(uv)-_FogFade);
        }
        struct DepthInput{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct DepthOutput{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half3 normalWS:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
        DepthOutput DepthVert(DepthInput i)
        {
            DepthOutput o=(DepthOutput)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);
            o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.normalWS=TransformObjectToWorldNormal(i.normalOS);return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #define _SPECULAR_SETUP 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;float2 atlasUV:TEXCOORD1;float4 rest:TEXCOORD2;half4 dye:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;float4 shadow:TEXCOORD4;half fog:TEXCOORD5;float2 atlasUV:TEXCOORD6;float4 rest:TEXCOORD7;half4 dye:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            Varyings Vert(Attributes input)
            {
                Varyings o=(Varyings)0;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,o);
                VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);VertexNormalInputs n=GetVertexNormalInputs(input.normalOS,input.tangentOS);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;
                o.tangentWS=half4(n.tangentWS,input.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(input.uv,_BaseMap);
                o.rest=input.rest;o.dye=input.dye;o.atlasUV=input.atlasUV;o.shadow=GetShadowCoord(p);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half3 SkinDiffusion(Light light,InputData d,half3 albedo,half thickness)
            {
                // A bounded approximation of epidermal diffusion. Use the same
                // distance/shadow attenuation as PBR: never glow in darkness or
                // send flashlight light through an opaque wall.
                half ndl=dot(d.normalWS,light.direction);
                half wrap=max(0,saturate((ndl+.35h)/1.35h)-saturate(ndl));
                half forward=pow(saturate(dot(-light.direction,d.viewDirectionWS)),4)*thickness*.12h;
                return albedo*half3(1,.32h,.22h)*light.color*(wrap+forward)*_Subsurface
                    *light.distanceAttenuation*light.shadowAttenuation;
            }
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                ClipSurface(i.uv);float ash=Ash(i.uv);
                half3 normalTS=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
                half3 bitangent=i.tangentWS.w*cross(i.normalWS,i.tangentWS.xyz);
                InputData d=(InputData)0;d.positionWS=i.positionWS;
                d.normalWS=NormalizeNormalPerPixel(TransformTangentToWorld(normalTS,half3x3(i.tangentWS.xyz,bitangent,i.normalWS)));
                d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);d.shadowCoord=i.shadow;
                d.bakedGI=SampleSH(d.normalWS);d.shadowMask=half4(1,1,1,1);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                half4 mask=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,i.uv);
                SurfaceData s=(SurfaceData)0;
                half3 tileColor=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 atlasColor=SAMPLE_TEXTURE2D(_AnatomyMap,sampler_AnatomyMap,i.atlasUV).rgb;
                s.albedo=lerp(tileColor,atlasColor,_UseSkinAtlas)*_BaseColor.rgb;s.alpha=1;
                if(_WorldSkin>.5)
                {
                    half3 weights=pow(abs(normalize(i.normalWS)),4);weights/=max(.001h,weights.x+weights.y+weights.z);
                    float3 p=i.positionWS*_SkinTileScale;
                    half3 skinX=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.zy).rgb;
                    half3 skinY=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xz).rgb;
                    half3 skinZ=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xy).rgb;
                    s.albedo=(skinX*weights.x+skinY*weights.y+skinZ*weights.z)*_BaseColor.rgb;
                }
                s.specular=_SkinSpecular.xxx;s.metallic=0;s.smoothness=mask.a*_Smoothness;
                if(_Hide>.5)
                {
                    float h=0;
                    Hide(i.rest,i.dye,s.albedo,s.smoothness,h);
                    float3 dx=ddx(i.positionWS),dy=ddy(i.positionWS);
                    float3 a=cross(dy,d.normalWS),b=cross(d.normalWS,dx);
                    float det=dot(dx,a);
                    float3 slope=(ddx(h)*a+ddy(h)*b)*sign(det)/max(abs(det),1e-9);
                    d.normalWS=normalize(d.normalWS-slope*min(1,.49/max(.001,length(slope))));
                    if(_Hide>4.5&&_Hide<5.5)s.specular=.003;
                    if(_Hide>7.5)s.specular=lerp(.002,.028,saturate(i.dye.a*1.45));
                }
                if(_Weathering>0)
                {
                    half freckles=Noise(i.uv*160);
                    half grime=Noise(i.uv*25)*.59+freckles*.41;
                    s.albedo*=lerp(half3(1,1,1),half3(.54,.45,.36),_Weathering*smoothstep(.52,.79,grime));
                    s.smoothness=lerp(s.smoothness,.22+.26*freckles,_Weathering*.62);
                }
                if(_CadaverDecay>0)
                {
                    // Anatomical UVs hold the discoloration on animated skin.
                    float patch=.5+.5*sin(i.uv.x*61+sin(i.uv.y*47)*2)*sin(i.uv.y*53+i.uv.x*13);
                    float vein=1-smoothstep(.018,.09,abs(sin(i.uv.x*173+sin(i.uv.y*67)*2)));
                    float grey=dot(s.albedo,float3(.299,.587,.114));
                    half3 pallor=grey*half3(.68,.75,.72);
                    s.albedo=lerp(s.albedo,pallor,_CadaverDecay*.85);
                    s.albedo*=1-_CadaverDecay*(patch*.12+vein*.055);
                    s.albedo=lerp(s.albedo,s.albedo*half3(.78,.62,.74),_CadaverDecay*patch*.18);
                }
                if(_BloodAmount>0)
                {
                    float3 p=i.positionWS-_Wound0.xyz;
                    float grains=.5+.5*sin(p.x*211+sin(p.y*71)*4)*sin(p.z*193+p.y*101);
                    float organic=sin(p.x*47+sin(p.z*32))*sin(p.z*39+p.y*24)*.13+sin(p.y*91+p.x*60)*.06;
                    float wound=min(length(p)/max(.01,_Wound0.w),length(i.positionWS-_Wound1.xyz)/max(.01,_Wound1.w));
                    half bruise=(1-smoothstep(.65,1.7,wound+organic))*.6*_BloodAmount;
                    half stain=(1-smoothstep(.28,1.02,wound+organic))*_BloodAmount;
                    s.albedo=lerp(s.albedo,s.albedo*half3(.48,.25,.32),bruise);
                    s.albedo=lerp(s.albedo,lerp(half3(.025,.0015,.002),half3(.085,.003,.005),grains)*(.8+.2*abs(sin(p.x*71))),stain);
                    s.smoothness=lerp(s.smoothness,.58+.10*grains,stain);s.specular=lerp(s.specular,.035,stain);
                    float3 q0=p/max(.01,_Wound0.w),q1=(i.positionWS-_Wound1.xyz)/max(.01,_Wound1.w);
                    float3 q=length(q0)<length(q1)?q0:q1;
                    half slit=1-smoothstep(.018,.060,abs(q.y+q.x*.42+sin(q.x*17)*.025));
                    half edge=(1-smoothstep(.16,.78,abs(q.x)))*(1-smoothstep(.50,1.10,length(q)));
                    half cut=slit*edge*_Lacerations*_BloodAmount;
                    s.albedo=lerp(s.albedo,half3(.11,.0018,.006),cut);s.smoothness=lerp(s.smoothness,.62,cut);
                }
                if(_CinderDecay>0)
                {
                    float mottling=Noise(i.uv*37)*.65+Noise(i.uv*89)*.35;
                    float vein=1-smoothstep(.025,.12,abs(sin(i.uv.x*97+Noise(i.uv*19)*9+i.uv.y*21)));
                    float bruise=smoothstep(.45,.78,mottling);
                    s.albedo=lerp(s.albedo,s.albedo*half3(.53,.34,.46),bruise*_CinderDecay*.68);
                    s.albedo=lerp(s.albedo,s.albedo*half3(.42,.46,.58),vein*_CinderDecay*.35);
                    s.smoothness=lerp(s.smoothness,.38,bruise*_CinderDecay);
                }
                // A warped pair of ridges on the original skin UVs. Derivative
                // filtering suppresses flicker once capillaries are subpixel.
                if(_VeinDepth>0)
                {
                    float2 p=i.uv*float2(17,11);
                    float2 drift=float2(Noise(p*.72),Noise(p*.93+19.6));
                    p+=drift*1.36+ash*.095;
                    float field=Noise(p)-.49;
                    float feeder=Noise(p*2.31+drift)-.52;
                    float aa=min(.25,fwidth(field)*.7);
                    float width=lerp(.023,.064,drift.x);
                    float branch=(1-smoothstep(.03,.19,abs(field)))*.67;
                    float vessel=1-smoothstep(.005,width+aa,abs(field));
                    vessel=max(vessel,branch*(1-smoothstep(.003,.04+aa,abs(feeder))));
                    float blush=(1-smoothstep(.02,.18,abs(field)))*drift.y;
                    float strength=_VeinDepth*(1-smoothstep(.03,.32,aa))*smoothstep(.1,.55,drift.x);
                    s.albedo*=lerp(half3(1,1,1),half3(.78,.31,.35),strength*blush);
                    s.albedo*=lerp(half3(1,1,1),half3(.32,.108,.19),strength*vessel);
                    s.smoothness=lerp(s.smoothness,.71h,strength*vessel);
                    // Raise the vessel along the real surface, independent of UV seams.
                    float3 dx=ddx(i.positionWS),dy=ddy(i.positionWS);
                    float3 u=cross(dy,d.normalWS),v=cross(d.normalWS,dx);
                    float det=dot(dx,u);
                    float relief=(blush+vessel)*strength*.00083;
                    float3 slope=(ddx(relief)*u+ddy(relief)*v)*sign(det)/max(abs(det),1e-8);
                    d.normalWS=normalize(d.normalWS-slope*min(1,.33/max(.001,length(slope))));
                }
                s.albedo=lerp(s.albedo,half3(.011,.007,.006)*(ash*.65+.35),_CharAmount);
                s.smoothness=lerp(s.smoothness,.08,_CharAmount);
                s.normalTS=normalTS;s.occlusion=lerp(1,SAMPLE_TEXTURE2D(_OcclusionMap,sampler_OcclusionMap,i.uv).g,_OcclusionStrength);
                half4 color=UniversalFragmentPBR(d,s);
                #if defined(_ADDITIONAL_LIGHTS)
                if(_EyeReturn>0)
                {
                    // Retroreflection is strongest when the light is near the
                    // camera and visible to this pixel. Darkness has no glow.
                    uint eyeLights=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(eyeLights)
                        Light beam=GetAdditionalLight(lightIndex,d.positionWS,d.shadowMask);
                        half angle=pow(saturate(dot(d.viewDirectionWS,beam.direction)),48);
                        half cornea=pow(saturate(dot(d.viewDirectionWS,d.normalWS)),7);
                        half gain=saturate(beam.distanceAttenuation*max(beam.color.r,beam.color.b)*1.8h);
                        color.rgb+=half3(1,.59,.18)*_EyeReturn*angle*cornea*gain*beam.shadowAttenuation;
                    LIGHT_LOOP_END
                }
                #endif
                if(_IlluminanceRolloff>0)
                {
                    Light main=GetMainLight(d.shadowCoord,d.positionWS,d.shadowMask);
                    half irradiance=max(main.color.r,max(main.color.g,main.color.b))*main.distanceAttenuation*main.shadowAttenuation;
                    #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light source=GetAdditionalLight(lightIndex,d.positionWS,d.shadowMask);
                        irradiance+=max(source.color.r,max(source.color.g,source.color.b))*source.distanceAttenuation*source.shadowAttenuation;
                    LIGHT_LOOP_END
                    #endif
                    // Compress incident light, not the albedo pattern. Dark hair,
                    // closed eye creases and pigment retain their relative tones.
                    color.rgb/=1+max(0,irradiance-.8h)*_IlluminanceRolloff;
                }
                if(_Subsurface>0)
                {
                    color.rgb+=SkinDiffusion(GetMainLight(d.shadowCoord,d.positionWS,d.shadowMask),d,s.albedo,mask.b);
                    #if defined(_ADDITIONAL_LIGHTS)
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        color.rgb+=SkinDiffusion(GetAdditionalLight(lightIndex,d.positionWS,d.shadowMask),d,s.albedo,mask.b);
                    LIGHT_LOOP_END
                    #endif
                }
                // Preserve skin hue/detail under a close spotlight before the scene's ACES grade.
                half peak=max(color.r,max(color.g,color.b));color.rgb/=1+max(0,peak-.45h)*_HighlightRolloff;
                if(_BurnAway>0)color.rgb+=half3(1.7,.24,.015)*(1-smoothstep(0,.055,ash-_BurnAway))*(1-_BurnAway);
                color.rgb=MixFog(color.rgb,i.fog);return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            half DepthFrag(DepthOutput i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);ClipSurface(i.uv);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags{"LightMode"="DepthNormals"} ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment NormalFrag
            #pragma multi_compile_instancing
            half4 NormalFrag(DepthOutput i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);ClipSurface(i.uv);return half4(normalize(i.normalWS),0);}
            ENDHLSL
        }
    }
}
