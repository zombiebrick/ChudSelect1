Shader "ChudSelect/StageMist"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 p:POSITION, float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=2*uv-1;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half alpha=Painted(i.uv*.5+.5,13).a;
                return half4(.87,.54,.22,alpha*.41);
            }
            ENDHLSL
        }
    }
}
