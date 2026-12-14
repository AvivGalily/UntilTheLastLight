Shader "Last Light/Light between the pines"
{
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-180" "RenderType"="Transparent"}
        Blend One One
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BlackpineNoise);SAMPLER(sampler_BlackpineNoise);
            float _WeatherSeconds,_FastForest;
            float3 _MistBeamDirection;
            float4 _MistBeamParams;
            struct Varyings { float4 position:SV_POSITION; };
            Varyings Vert(float3 v:POSITION)
            {
                Varyings o;o.position=float4(v.xy,0,1);return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.position);
                float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 origin=GetCameraPositionWS();
                float3 ray=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP)-origin;
                float len=length(ray);
                if(len<1.9||origin.y<0)return 0;
                ray/=max(len,.001);
                float dist=min(36,len-1.8);
                float jitter=frac(52.982*frac(dot(i.position.xy,float2(.06711056,.00583715))));
                float sun=0,floorMist=0;
                int steps=_FastForest>.5?2:5;
                [loop]
                for(int n=0;n<steps;n++)
                {
                    float t=1.8+dist*(n+jitter)/steps;
                    float3 world=origin+ray*t;
                    float2 coord=world.xz*.013+world.y*.006+_WeatherSeconds*float2(.0013,.00043);
                    float2 f=SAMPLE_TEXTURE2D_LOD(_BlackpineNoise,sampler_BlackpineNoise,coord,1).rg;
                    float height=world.y-.54+f.y-.5;
                    float low=saturate(1-abs(height)*.65);
                    float mist=(.22+.78*f.x)*saturate(1-world.y*.115);
                    float4 coordWS=TransformWorldToShadowCoord(world);
                    coordWS.w=1; // Orthographic directional shadow projection.
                    half shadow=MainLightRealtimeShadow(coordWS);
                    sun+=mist*shadow*(.87+.59*low);
                    floorMist+=low*low*mist*(.4+.6*shadow);
                }
                float axis=saturate(dot(ray,_MainLightPosition.xyz));
                float phase=.24+1.34*pow(axis,5)+2*pow(axis,39);
                float3 scattering=(sun*phase*float3(.009,.021,.03)+floorMist*float3(.022,.041,.048))*(dist/(steps*26.0));
                scattering*=saturate(_MainLightColor.b*5)*smoothstep(2,10,len);
                // Faint pool of suspended moisture in the flashlight cone.
                float cone=smoothstep(_MistBeamParams.y,_MistBeamParams.y+.052,dot(ray,_MistBeamDirection));
                float beam=origin.x<250?cone*_MistBeamParams.z*saturate(min(dist,_MistBeamParams.x)*.1)*smoothstep(2.2,6,len):0;
                return half4(scattering+half3(.0048,.00445,.00355)*beam,0);
            }
            ENDHLSL
        }
    }
}
