Shader "ChudSelect/Mog Aurora"
{
    Properties { _Brushwork("Painted atlas",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+16" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            struct V { float4 clip:SV_POSITION; float4 uv:TEXCOORD0; half4 col:COLOR; };
            V vert(float3 pos:POSITION,float4 data:TEXCOORD0,float2 offset:TEXCOORD1,half4 color:COLOR)
            {
                V o;
                float3 eye=TransformWorldToView(TransformObjectToWorld(pos));
                eye.xy+=offset;
                o.clip=mul(UNITY_MATRIX_P,float4(eye,1));
                o.uv=data;
                o.col=color;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                // Packed Ordos and Epic Toon FX art: lance, star, glow, silk.
                half motif=i.uv.z<.5?2:i.uv.z<1.5?10:i.uv.z<2.5?13:0;
                half4 mark=Painted(i.uv.xy*.5+.5,motif);
                return half4(lerp(i.col.rgb,half3(.85,.98,1),.25)*mark.rgb*mark.a*i.col.a*.72,0);
            }
            ENDHLSL
        }
    }
}
