Shader "ChudSelect/GroveShieldLight"
{
    Properties { _Map("Pattern",2D)="white"{} _Tint("Glow",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" }
        Pass
        {
            Blend SrcAlpha One
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Map);SAMPLER(sampler_Map);
            half4 _Tint;
            struct D {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half fade:COLOR;};
            D vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                D o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.fade=color.a;return o;
            }
            half4 frag(D i):SV_Target
            {
                half4 t=SAMPLE_TEXTURE2D(_Map,sampler_Map,i.uv);
                return half4(_Tint.rgb,_Tint.a*t.a*max(t.r,max(t.g,t.b))*i.fade*saturate(1-4*dot(i.uv-.5,i.uv-.5)));
            }
            ENDHLSL
        }
    }
}