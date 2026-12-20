Shader "ChudSelect/Through the lancets"
{
    Properties { _Conditions("Fire",2D)="white"{} _Brushwork("Brushwork",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            TEXTURE2D(_Conditions); SAMPLER(sampler_Conditions);
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float k:TEXCOORD1; };
            V Vert(float3 p:POSITION,float3 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv.xy;
                o.k=uv.z;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                if(i.k<0)
                {
                    float flicker=.92+.08*sin(_Time.y*6.8+i.k);
                    half4 candle=SAMPLE_TEXTURE2D(_Conditions,sampler_Conditions,
                        (float2(2,3)+float2(i.uv.x,i.uv.y/flicker))*.25);
                    return half4(candle.rgb*candle.a*3.15*flicker*step(i.uv.y,flicker),0);
                }
                half shaft=Painted(float2(i.uv.y,i.uv.x),11).a;
                return half4(half3(.21,.146,.085)*shaft,0);
            }
            ENDHLSL
        }
    }
}
