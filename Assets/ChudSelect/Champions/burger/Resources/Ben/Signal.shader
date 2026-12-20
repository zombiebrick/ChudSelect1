Shader "ChudSelect/Ben/Signal"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 p:SV_POSITION; half4 c:COLOR; };
            V vert(float3 p:POSITION, half4 c:COLOR)
            {
                V v;
                v.p=TransformObjectToHClip(p);
                v.c=c;
                return v;
            }
            half4 frag(V v):SV_Target { return v.c; }
            ENDHLSL
        }
    }
}
