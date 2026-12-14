Shader "Last Light/Blackpine night sky"
{
    Properties
    {
        _Horizon("Horizon", Color) = (.105,.127,.132,1)
        _Zenith("Zenith", Color) = (.027,.039,.048,1)
        _MoonDirection("Moon direction", Vector) = (.3,.6,.5,0)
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Horizon,_Zenith,_MoonDirection;
            CBUFFER_END
            TEXTURE2D(_BlackpineNoise);SAMPLER(sampler_BlackpineNoise);
            float _WeatherSeconds;
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.direction=input.positionOS.xyz;
                return output;
            }
            float Cloud(float2 p){return SAMPLE_TEXTURE2D(_BlackpineNoise,sampler_BlackpineNoise,p).r;}
            half4 Frag(Varyings input):SV_Target
            {
                float3 d=normalize(input.direction),moon=normalize(_MoonDirection.xyz);
                float height=saturate(d.y);
                float alignment=saturate(dot(d,moon));
                float2 p=d.xz/(height+.16)*.125+_WeatherSeconds*float2(.00053,-.00017);
                float cover=Cloud(p)*.62+Cloud(p*2.75+.29)*.27+Cloud(p.yx*7.5)*.11;
                float skyMask=smoothstep(.06,.35,height);
                float cloud=smoothstep(.39,.68,cover)*skyMask;
                float3 color=lerp(_Horizon.rgb,_Zenith.rgb,pow(height,.69));
                float2 uv=float2(atan2(d.x,d.z),asin(clamp(d.y,-1,1)))*89;
                float hash=frac(sin(dot(floor(uv),float2(127.1,311.7)))*43758.5453);
                float star=(1-smoothstep(.01,.115,length(frac(uv)-.5)))*step(.987,hash);
                color+=star*hash*skyMask*(1-cloud)*float3(.12,.16,.21);
                float radius=length(d-moon);
                float disk=1-smoothstep(.026,.0285,radius);
                float crater=Cloud((d.xy-moon.xy)*3.2)*.67+Cloud(d.xy*16)*.33;
                float maria=.52+smoothstep(.31,.58,crater)*.35+.12*crater;
                float halo=pow(alignment,9)*.035+pow(alignment,63)*.081+pow(alignment,350)*.18;
                float rim=cloud*(1-cloud)*pow(alignment,12)*.14;
                color=lerp(color,color*.37+half3(.005,.009,.014),cloud);
                color+=float3(.49,.76,1)*(halo*(1-.77*cloud)+rim)*smoothstep(0,.13,height);
                color+=float3(.76,.91,1)*disk*maria*2.9*(1-.84*cloud);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
