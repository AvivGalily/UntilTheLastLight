Shader "Last Light/Player cast silhouette"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowDepth
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection, _LightPosition;
            CBUFFER_START(UnityPerMaterial)
                float4x4 _LeftUpper, _LeftLower, _RightUpper, _RightLower;
                float4 _Carry, _Stride;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float4 bind:TEXCOORD2; };
            float4 ShadowVertex(Attributes v):SV_POSITION
            {
                float3 p=TransformObjectToWorld(v.positionOS.xyz);
                // Only bend the arm islands. Head, torso and legs retain the
                // original full-body walking, sprinting and crouching poses.
                float3 b=v.bind.xyz;
                float arm=v.bind.w*(b.x<0?_Carry.x:_Carry.y);
                if(arm>.001)
                {
                    float elbow=1-smoothstep(1.015,1.124,b.y);
                    float4 coords=float4(b,1);
                    // Close the outstretched fingers around the tracked grip.
                    coords.y+=max(.818-b.y,0)*.6;
                    float3 top=b.x<0?mul(_LeftUpper,coords).xyz:mul(_RightUpper,coords).xyz;
                    float3 fore=b.x<0?mul(_LeftLower,coords).xyz:mul(_RightLower,coords).xyz;
                    p=lerp(p,lerp(top,fore,elbow),arm);
                }
                float leg=(1-v.bind.w)*(1-smoothstep(.165,.849,b.y));
                float footSide=b.x<0?1:-1;
                p.xz+=leg*_Stride.xy*footSide;
                p.y+=leg*max(0,-_Stride.z*footSide);
                #ifdef _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 direction=normalize(_LightPosition-p);
                #else
                    float3 direction=_LightDirection;
                #endif
                // Shadow-only meshes cannot self-shadow. Normal bias makes
                // narrow props disappear or separate from the hand.
                float4 clipPos=TransformWorldToHClip(p+direction*_ShadowBias.x);
                return ApplyShadowClamping(clipPos);
            }
            half4 ShadowDepth():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
