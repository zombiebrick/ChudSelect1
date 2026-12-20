Shader "ChudSelect/Kacper/Ink"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Data {float4 p:SV_POSITION; half4 tint:COLOR;};
            Data Vert(float4 p:POSITION,half4 tint:COLOR)
            {
                Data o;
                o.p=TransformObjectToHClip(p.xyz);
                o.tint=tint;
                return o;
            }
            half4 Frag(Data i):SV_Target {return i.tint;}
            ENDHLSL
        }
    }
}
