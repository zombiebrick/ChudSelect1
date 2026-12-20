Shader "ChudSelect/StatusSprites"
{
    Properties { _MainTex ("Glyph atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Interpolated { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            Interpolated Vert(float3 anchor:POSITION,float2 uv:TEXCOORD0,float2 offset:TEXCOORD1,half4 tint:COLOR)
            {
                Interpolated o;
                float3 eye=TransformWorldToView(TransformObjectToWorld(anchor));
                eye.xy+=offset;
                o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
                o.uv=uv;
                o.tint=tint;
                return o;
            }
            half4 Frag(Interpolated i):SV_Target
            {
                half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
                return half4(i.tint.rgb,i.tint.a*a);
            }
            ENDHLSL
        }
    }
}
