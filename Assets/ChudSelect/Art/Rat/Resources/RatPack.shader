Shader "ChudSelect/HudPacket"
{
    Properties
    {
        _MainTex ("Print",2D)="white"{}
        _FilterTip ("Cork", Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _FilterTip;
            CBUFFER_END
            struct Vertex
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };
            Varyings Vert(Vertex v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.pos);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n=normalize(i.normal);
                half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                half3 cork=lerp(half3(.75,.31,.052),half3(1,.93,.74),smoothstep(.65,.86,n.y));
                c=lerp(c,cork,_FilterTip);
                float key=saturate(dot(n,normalize(float3(.37,.53,.88))));
                float rim=pow(saturate(1-abs(n.z)),3);
                return half4(c*(.44+.84*key)+rim*half3(.095,.065,.045),1);
            }
            ENDHLSL
        }
    }
}
