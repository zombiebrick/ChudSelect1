Shader "ChudSelect/StillgroveWard"
{
    Properties { _Veil("Veil",2D)="white"{} _Autumn("Autumn",2D)="white"{}  _Age("Time",Float)=0 _Fade("Opacity",Float)=1 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Veil);SAMPLER(sampler_Veil);
            TEXTURE2D(_Autumn);SAMPLER(sampler_Autumn);
            CBUFFER_START(UnityPerMaterial)
                float _Age, _Fade;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; };
            V vert(float3 p:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.n=normalize(p);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.n);
                float rim=1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                float t=_Age;
                float2 map=float2(atan2(n.z,n.x)*.159155,n.y*.5+.5);
                float wind=SAMPLE_TEXTURE2D(_Veil,sampler_Veil,map*float2(6,2)+float2(.12,-.21)*t).r;
                float frond=SAMPLE_TEXTURE2D(_Autumn,sampler_Autumn,frac(map*float2(9,3)+float2(.38*t,-.08*t))).a;
                float wave=frac(.5*n.y+.5-t*2);
                float ring=1-smoothstep(.003,.034,abs(wave-.5));
                float phi=atan2(n.z,n.x)*9+t;
                float arch=abs(cos(phi))*.47;
                float veins=1-smoothstep(.003,.023,abs(abs(n.y+.18)-arch));
                float leaf=saturate(.5+.5*cos(phi*2+3.14*n.y));
                float pulse=.5+.5*cos(t*12.566);
                float edge=pow(rim,2.8);
                veins*=.12+wind*.55;
                float light=veins*.44+ring*.45+edge*.72+frond*.32;
                float3 tint=lerp(float3(.055,.29,.19),float3(.32,.66,.29),leaf);
                tint=lerp(tint,float3(1.48,1.14,.46),saturate(light+.18*pulse));
                return half4(tint,saturate(.016+(.21+.24*pulse+wind*.35)*edge+.15*veins+.13*ring+frond*(.025+.31*rim)+.09*wind)*_Fade);
            }
            ENDHLSL
        }
    }
}