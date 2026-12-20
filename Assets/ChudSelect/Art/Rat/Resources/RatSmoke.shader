Shader "ChudSelect/Smoke"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Varyings Vert(float3 position:POSITION, half4 color:COLOR, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.color = color;
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half falloff = saturate(1 - dot(i.uv, i.uv));
                return half4(i.color.rgb, i.color.a * falloff * falloff);
            }
            ENDHLSL
        }
    }
}
