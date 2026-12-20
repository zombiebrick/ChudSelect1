Shader "ChudSelect/Kacper/Enamel"
{
    Properties { _MainTex ("Projection", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Input { float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 p:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; float3 c:COLOR; float2 uv:TEXCOORD2; };
            Output Vert(Input v)
            {
                Output o;
                float3 world=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(world);
                o.normal=TransformObjectToWorldNormal(v.n);
                o.world=world;
                o.uv=v.uv;
                o.c=v.c.rgb;
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                Light sun=HeroMainLight(i.world);
                AmbientOcclusionFactor ao=HeroOcclusion(i.p);
                float3 n=normalize(i.normal);
                float3 baseColor=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb*i.c;
                float3 fill=max(SampleSH(n),float3(.34,.31,.33))*ao.indirectAmbientOcclusion;
                float rim=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world))),4);
                float3 direct=sun.color*saturate(.2+.8*dot(n,sun.direction))*sun.shadowAttenuation*ao.directAmbientOcclusion;
                return half4(TitanBounce(i.world,rim)+baseColor*(fill+direct)+rim*float3(.035,.06,.085),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex HeroNormalsVertex
            #pragma fragment HeroNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off
            ColorMask R
            HLSLPROGRAM
            #pragma vertex HeroDepthVertex
            #pragma fragment HeroDepthFragment
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
