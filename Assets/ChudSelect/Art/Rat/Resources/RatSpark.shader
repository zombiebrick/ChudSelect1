Shader "ChudSelect/SpellParticles"
{
    Properties { _Style ("Style",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vertexMain
            #pragma fragment pixelMain
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Style;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            V vertexMain(float3 pos:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=uv;
                o.color=color;
                return o;
            }
            half4 pixelMain(V i):SV_Target
            {
                float2 p=2*i.uv-1;
                float d=dot(p,p);
                half a=i.color.a;
                if(_Style>2.5)
                {
                    float e=abs(p.y);
                    float body=(1-smoothstep(.02,.97,e))*sin(3.14159*i.uv.x);
                    return half4((i.color.rgb*2+exp(-e*18)*3)*body*a,.12*body*a);
                }
                if(_Style>1.5)
                {
                    float cut=saturate(12*(.83-max(abs(p.x+.23*p.y),abs(p.y-.17*p.x))));
                    float shade=.6+.36*step(p.y,p.x*.5);
                    return half4(i.color.rgb*shade,1)*a*cut;
                }
                float soft=saturate(1-d);
                if(_Style>.5) return half4(i.color.rgb,1)*soft*soft*a;
                float core=exp(-14*d);
                return half4(i.color.rgb*(soft*soft*1.7+core*3)+core*.35,.12*soft)*a;
            }
            ENDHLSL
        }
    }
}
