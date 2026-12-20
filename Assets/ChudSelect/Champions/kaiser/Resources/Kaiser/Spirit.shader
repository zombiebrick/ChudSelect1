Shader "ChudSelect/Spirit"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha One
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            struct V {float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
            V vert(float3 pos:POSITION, half4 color:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.color=color;
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 paint=Painted(float2(.23+.54*i.uv.x,.23+.54*i.uv.y),0);
                return half4(i.color.rgb*paint.rgb*1.75,i.color.a*paint.a);
            }
            ENDHLSL
        }
    }
}
