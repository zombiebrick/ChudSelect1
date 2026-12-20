Shader "ChudSelect/Coat"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Paint ("Vertex paint", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        float _Paint;
        float4 _EmberLight;
        float4 _CoatWind;
        CBUFFER_END
        struct Input { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 paint:COLOR; };
        float3 CoatPosition(Input i)
        {
            float3 world = TransformObjectToWorld(i.p.xyz);
            // The Blender groom pins roots at alpha 1. Short fibers bend less.
            float tip = 1.0 - i.paint.a;
            float3 flow = _CoatWind.xyz;
            float phase = dot(world,float3(5.2,10.4,3.1)) + _CoatWind.w * 13;
            float ripple = sin(phase)*.65 + sin(phase*1.91 + world.y*9)*.35;
            float3 crosswind = float3(-flow.z,0,flow.x);
            float3 bend = flow*(.031+.009*ripple) + crosswind*(.014*ripple);
            bend.y += (.004+.010*ripple)*saturate(dot(flow,flow));
            return world + bend*tip;
        }
        half4 EmptyFragment():SV_Target { return 0; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; half3 paint:COLOR; float fog:TEXCOORD3; };
            Varyings Vert(Input i)
            {
                Varyings o;
                o.world = CoatPosition(i);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv;
                o.paint = lerp(half3(1,1,1), i.paint.rgb, _Paint);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 n = normalize(i.normal);
                Light sun = HeroMainLight(i.world);
                AmbientOcclusionFactor ao = HeroOcclusion(i.pos);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb * i.paint * _BaseColor.rgb;
                half3 diffuse = SampleSH(n) * ao.indirectAmbientOcclusion +
                    sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation * ao.directAmbientOcclusion;
                half rim = pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world))), 3);
                float3 ray=_EmberLight.xyz-i.world;
                float d2=dot(ray,ray);
                half glow=_EmberLight.w*saturate(dot(n,ray*rsqrt(.001+d2))+.32)/(.09+3*d2);
                half3 lit=albedo * diffuse + rim * half3(.052,.063,.068);
                lit+=glow*half3(1,.225,.038)*(albedo+.038);
                return half4(MixFog(lit+TitanBounce(i.world,rim), i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex CoatNormals
            #pragma fragment HeroNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            HeroNormalOutput CoatNormals(Input i)
            {
                HeroNormalOutput o;
                o.positionCS = TransformWorldToHClip(CoatPosition(i));
                o.normalWS = TransformObjectToWorldNormal(i.n);
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex CoatDepth
            #pragma fragment EmptyFragment
            float4 CoatDepth(Input i):SV_POSITION { return TransformWorldToHClip(CoatPosition(i)); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex CoatShadow
            #pragma fragment EmptyFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            float4 CoatShadow(Input i):SV_POSITION
            {
                float3 p = CoatPosition(i);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 dir = normalize(_LightPosition-p);
                #else
                    float3 dir = _LightDirection;
                #endif
                float4 clipPos = TransformWorldToHClip(ApplyShadowBias(p,TransformObjectToWorldNormal(i.n),dir));
                #if UNITY_REVERSED_Z
                    clipPos.z = min(clipPos.z,clipPos.w*UNITY_NEAR_CLIP_VALUE);
                #else
                    clipPos.z = max(clipPos.z,clipPos.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                return clipPos;
            }
            ENDHLSL
        }
    }
}
