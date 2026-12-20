Shader "ChudSelect/Daniel/Gust"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _CoatWind ("Air",Vector)=(0,0,0,0)
        [HideInInspector] _EmberLight ("Light",Vector)=(0,0,0,0)
        _Paint ("Vertex paint", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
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
            // Advect gusts across the flank even when the locomotion input is zero.
            float t=_Time.y;
            float phase=dot(world,float3(12.4,18.5,-8.2))-t*5.8;
            float gust=sin(t*2.51-world.x*8.3)+.42*sin(phase);
            float flutter=sin(phase*2.12+world.z*12+t*2.3);
            float3 air=clamp(_CoatWind.xyz,-1.35,1.35);
            float3 bend=air*.006;
            bend.x+=.007*gust+.005*flutter;
            bend.y+=.001+.003*sin(phase+.6)+.002*flutter;
            bend.z+=.006*cos(phase*.71)+.004*flutter;
            bend*=min(1,.021*rsqrt(.00001+dot(bend,bend)));
            return world+bend*tip;
        }
        half4 EmptyFragment():SV_Target { return 0; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; half3 paint:COLOR; float fog:TEXCOORD3; half freeEnd:TEXCOORD4; };
            Varyings Vert(Input i)
            {
                Varyings o;
                o.world = CoatPosition(i);
                o.freeEnd=1-i.paint.a;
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
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb * i.paint * _BaseColor.rgb;
                half3 diffuse = SampleSH(n) + sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation;
                half rim = pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world))), 3);
                float3 ray=_EmberLight.xyz-i.world;
                float d2=dot(ray,ray);
                half glow=_EmberLight.w*saturate(dot(n,ray*rsqrt(.001+d2))+.32)/(.09+3*d2);
                half3 lit=albedo * diffuse + rim * half3(.052,.063,.068);
                half back=pow(saturate(dot(-sun.direction,GetWorldSpaceNormalizeViewDir(i.world))),3);
                lit+=sun.color*sun.shadowAttenuation*(albedo+.08)*i.freeEnd*(.19+.64*back+.48*rim);
                lit+=glow*half3(1,.225,.038)*(albedo+.038);
                return half4(MixFog(lit, i.fog), 1);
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
