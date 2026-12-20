Shader "ChudSelect/Isles spray"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            struct V { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float fade:TEXCOORD1; };
            V Vert(float3 p:POSITION,float3 uv:TEXCOORD0)
            {
                V o;
                float t=_Time.y;
                float phase=frac(uv.z);
                float f=frac(t*.35+phase);
                if(uv.z<1)
                {
                    p.y-=10*f*f;
                    p.x+=f*sin(174*phase);
                    p.z-=2.77*f;
                    o.fade=saturate(f*8)*(1-smoothstep(.69,1,f));
                }
                else if(uv.z<2)
                {
                    p.y+=sin(32*phase+t*.74);
                    p.x+=sin(21*phase+t*.55);
                    o.fade=.19;
                }
                else
                {
                    p.y+=cos(13*phase+t*.64);
                    p.x+=2*sin(t*.29+phase*18);
                    o.fade=.47+.43*sin(39*phase+t*2.13);
                }
                o.uv=uv;
                o.pos=TransformObjectToHClip(p);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half alpha=Painted(i.uv.xy*.5+.5,i.uv.z>2?13:10).a;
                return half4(i.uv.z>2?float3(3.2,1.91,.51):float3(.886,1.044,1.24),i.fade*alpha);
            }
            ENDHLSL
        }
    }
}
