Shader "ChudSelect/Impact"
{
    Properties { _Phase ("Progress",Float)=0 _Sweep ("Arc",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Phase, _Sweep;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv*2-1;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float t=_Phase;
                float r=length(i.uv);
                float a=atan2(i.uv.x,i.uv.y);
                float edge=.12+.84*(1-(1-t)*(1-t));
                float d=edge-r;
                float flashes=pow(saturate(.5+.5*sin(31*a+sin(19*a)*3+4*r)),8);
                float core=exp(-abs(d)*97)+.42*exp(-abs(d-.094)*142);
                float haze=exp(-abs(d)*12)*(.76+.18*sin(d*107)+flashes*.7);
                float fade=1-smoothstep(.42,1.,t);
                float sector=1;
                if(_Sweep>.5)
                {
                    float lead=lerp(-1.62,1.7,saturate(t*1.9));
                    sector=(1-smoothstep(1.23,1.53,abs(a)))*smoothstep(-.05,.16,lead-a);
                }
                half3 tint=lerp(half3(1,.14,.012),half3(.74,.29,1),_Sweep);
                return half4(tint*haze+half3(1,.8,.36)*core*2,fade*sector);
            }
            ENDHLSL
        }
    }
}
