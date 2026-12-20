Shader "ChudSelect/Reliquary"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float band:TEXCOORD1; };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.p=p;
                o.band=uv.x;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 p=i.p.xz;
                float r=length(p);
                float a=atan2(p.x,p.y);
                float t=_Time.y;
                float u=cos(a*3+.12*sin(t*1.21));
                float wax=.94+.035*sin(7*t+a*2)+.023*cos(t*12);
                float grain=frac(sin(dot(i.p,float3(98.17,71.2,130.8)))*731.39);
                float w=abs(sin(a*5));
                float spec=pow(saturate(.5+.5*sin(a*3+t*.24)),10);
                float3 brass=lerp(float3(.109,.039,.008),float3(.98,.605,.23),.29+.27*u+.42*spec+.1*grain)*wax;
                float3 light=float3(.93,.54,.18);
                float3 ink=float3(.024,.006,.004);
                float3 col=ink;
                if(i.band<.5)
                {
                    // Red porphyry, inlaid compass roses and a diffuse contact shadow.
                    float3 stone=lerp(float3(.19,.014,.028),ink,r*.49)*(.84+.21*grain);
                    float ring=1-smoothstep(.002,.009,abs(r-.97));
                    float ray=1-smoothstep(.05,.08,w);
                    float ticks=1-smoothstep(.1,.21,abs(sin(a*50)));
                    float scallop=1-smoothstep(.006,.015,abs(r-.878-.068*abs(cos(a*12))));
                    float marks=saturate(ring+scallop+ray*smoothstep(.63,.97,r)+ticks*smoothstep(1.01,1.07,r));
                    col=lerp(stone,brass*.76,marks);
                    col+=light*(.19*exp(-abs(r-1.115)*29)+.17*exp(-abs(r-.765)*92));
                    col*=.23+.77*smoothstep(.15,.98,length((p+float2(.06,.07))*float2(1,1.57)));
                }
                else if(i.band<1.5) col=brass;
                else if(i.band<2.5) col=light*(.44+.28*u)*wax+spec*.21;
                else if(i.band<3.5)
                {
                    // Engraved pointed arcade, alternating gilt crosses and garnets.
                    float x=abs(frac(.5+a*24/6.283185)-.5);
                    float y=saturate((i.p.y+.16)/.134);
                    float arc=abs(y-.94+.42*pow(x*2,1.4));
                    float edging=1-smoothstep(.026,.064,min(arc,.5-x));
                    float crossbar=max(x-.19,abs(y-.53)-.052);
                    float upright=max(x-.046,abs(y-.449)-.268);
                    float crossMask=1-smoothstep(.0,.028,min(crossbar,upright));
                    float gem=1-smoothstep(.14,.18,x+abs(y-.41)*.67);
                    float detail=cos(a*12)>0?crossMask:gem*.74;
                    col=lerp(float3(.073,.003,.011)*(.6+grain*.24),brass,saturate(edging+detail));
                    col+=light*.55*detail;
                }
                else col=ink*(1.2+.45*u);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
