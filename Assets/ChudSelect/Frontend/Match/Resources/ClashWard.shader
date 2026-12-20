Shader "ChudSelect/ClashWard"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _Beat("Beat",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Beat;
            CBUFFER_END
            struct Output { float4 clip:SV_POSITION; float2 xy:TEXCOORD0; };
            Output vert(float4 p:POSITION)
            {
                Output o;
                o.clip=TransformObjectToHClip(p.xyz);
                o.xy=p.xy*2;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half4 seal=Painted(i.xy*.5+.5,1);
                half4 hit=Painted(i.xy*.5+.5,13);
                half flare=saturate(1-abs(_Beat-.16)*6)*hit.a;
                return half4(lerp(half3(.32,.83,1.28),half3(2.2,1.72,.76),flare),saturate(seal.a+flare));
            }
            ENDHLSL
        }
    }
}
