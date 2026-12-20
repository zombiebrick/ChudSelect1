Shader "ChudSelect/ClashVeil"
{
    Properties { _Height("Letterbox",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Height;
            CBUFFER_END
            struct Output {float4 clip:SV_POSITION;float y:TEXCOORD0;};
            Output vert(float4 p:POSITION)
            {
                Output o;
                o.clip=TransformObjectToHClip(p.xyz);
                o.y=p.y*2;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                clip(abs(i.y)-1+2*_Height);
                return half4(0,0,0,1);
            }
            ENDHLSL
        }
    }
}
