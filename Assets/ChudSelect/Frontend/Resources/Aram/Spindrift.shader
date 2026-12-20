Shader "ChudSelect/Aram/Spindrift"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _Noise ("Veil",2D)="gray"{} }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent"}
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            TEXTURE2D(_Noise);
            float _Clock;
            SAMPLER(sampler_Noise);
            struct Data {float4 clip:SV_POSITION;float3 uv:TEXCOORD0;float4 tint:COLOR;float3 world:TEXCOORD1;};
            Data vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 a:TEXCOORD1)
            {
                Data o;
                o.uv=uv;
                float age=max(.008,_Clock-a.x);
                float2 offset=0;
                float alpha=1;
                float3 color=float3(.65,1.2,1.36);
                if(uv.z<1.5)
                {
                    if(uv.z<.5)
                    {
                        p.x+=age*.4;
                        p.xz+=uv.xy*(.95+1.76*age)*a.w;
                        alpha=.84*saturate(1-age*.92);
                    }
                    else
                    {
                        p.xz+=float2(cos(a.y),sin(a.y))*(.09+age*a.z);
                        p.y+=age*(a.w-5.8*age);
                        offset=uv.xy*float2(.034,.066)*(.65+a.z*.39);
                        alpha=smoothstep(0,.09,p.y);
                    }
                    if(alpha<=0) {o.clip=0;o.tint=0;o.world=0;return o;}
                }
                else
                {
                    float t=_Time.y*(.22+a.y*.18)+a.x;
                    p.x+=sin(t)*2.3;
                    p.z+=cos(t*.73)*1.6;
                    bool city=p.z>0;
                    if(uv.z<2.5)
                    {
                        p.y+=.3*sin(t*1.7);
                        offset=uv.xy*(.013+.027*a.z);
                        color=city?float3(1.3,.52,.15):float3(.89,1,.55);
                        alpha=.35+.31*sin(t*4.5);
                    }
                    else
                    {
                        offset=uv.xy*float2(5+a.w*4,1.2+a.z*2.4);
                        color=city?float3(.62,.43,.35):float3(.38,.56,.65);
                        alpha=.16;
                    }
                }
                float3 v=TransformWorldToView(p);
                v.xy+=offset;
                o.world=p;
                o.clip=mul(UNITY_MATRIX_P,float4(v,1));
                o.tint=float4(color,alpha*smoothstep(1,5,-v.z)*(1-smoothstep(26,50,-v.z)));
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float2 uv=i.uv.xy*.5+.5;
                if(i.uv.z<.5)
                {
                    float2 p=i.world.xz;
                    float bank=2.92+.39*sin(.78*p.x)-abs(p.y+79-.46*sin(.45*p.x));
                    i.tint.a*=Painted(uv,7).a*smoothstep(.02,.28,bank)*(.76+.24*cos(32*p.x));
                }
                else if(i.uv.z>2.5)
                {
                    float2 p=i.uv.xy*float2(.3,.19)+i.world.xz*.052;
                    float n=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,p-float2(.028,.008)*_Time.y).g;
                    i.tint.a*=Painted(uv,10).a*saturate(n*3.6);
                }
                else i.tint.a*=Painted(uv,13).a;
                return i.tint;
            }
            ENDHLSL
        }
    }
}
