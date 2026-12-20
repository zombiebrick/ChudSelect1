Shader "ChudSelect/Regalia"
{
    Properties { _Forge("Brushed metal",2D)="white" {} _Tint("Tint",Color)=(1,1,1,1) _Fire("Ascension",Range(0,1))=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint;
        float _Fire;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            TEXTURE2D(_Forge);
            SAMPLER(sampler_Forge);
            struct V {float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; half3 paint:COLOR; float2 uv:TEXCOORD2;};
            V vert(float3 pos:POSITION,float3 normal:NORMAL,half4 color:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.normal=TransformObjectToWorldNormal(normal);
                o.world=TransformObjectToWorld(pos);
                o.paint=color.rgb;
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                Light key=HeroMainLight(i.world);
                AmbientOcclusionFactor ao=HeroOcclusion(i.pos);
                half visibility=key.shadowAttenuation*ao.directAmbientOcclusion;
                float3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.world);
                float rim=pow(1-saturate(abs(dot(n,v))),3);
                float gloss=pow(saturate(dot(n,SafeNormalize(key.direction+v))),34)*visibility;
                half grain=SAMPLE_TEXTURE2D(_Forge,sampler_Forge,i.uv).r;
                float3 baseColor=grain*i.paint*((.32+SampleSH(n))*ao.indirectAmbientOcclusion+
                    saturate(dot(n,key.direction))*key.color*visibility);
                float3 metal=baseColor+gloss*grain*(.29+i.paint*.4)+rim*.12;
                return half4(metal*_Tint.rgb+_Fire*float3(1.4,.27,.028)*rim+_Tint.rgb*_Tint.a,1);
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

