Shader "ChudSelect/Brick Chan Candy Lens"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _Cue;
            half4 Frag(Varyings v):SV_Target
            {
                float2 uv=v.texcoord,p=uv-.5;
                float r=length(p), t=_Cue.x, beat=_Cue.z;
                float rim=smoothstep(.105,.48,r);
                float amount=_Cue.y*rim;
                float bend=amount*_Cue.w;
                float a=atan2(p.y,p.x);
                float2 whirl=float2(-p.y,p.x);
                float2 lens=uv+bend*(whirl*(.14+.15*beat)*sin(18*r-4*t)
                         +p*(.11*cos(6*a+3*t)+.08*sin(28*r-t*6)-.12*beat));
                // Fold the actual scene into twelve moving mirror wedges.
                // Preserve the reticle and respect reduced motion.
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 q=p*float2(aspect,1);
                float edge=length(q*float2(1,.65));
                float phase=.47*t+.14*sin(t*2.2);
                float angle=atan2(q.y,q.x)+phase;
                float fold=abs(frac(angle*0.95492966+.5)-.5)*1.04719755;
                float mirror=fold+phase*.68+.3*sin(7*r-2*t)+.085*beat;
                float radius=.02+.43*abs(sin(5.1*length(q)-t*.76+.13*beat));
                float2 facets=.5+radius*float2(cos(mirror)/aspect,sin(mirror));
                float weight=smoothstep(.195,.355,edge)*_Cue.w*smoothstep(.38,.96,_Cue.y);
                lens=lerp(lerp(uv,lens,smoothstep(.135,.32,edge)),facets,weight);
                float2 split=p*bend*(.024+.065*beat);
                half3 c=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,lens).rgb;
                c.r=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,lens+split).r;
                c.b=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,lens-split).b;
                float3 candy=.5+.5*cos(6*a+21*r+t*3+float3(0,2.1,4.2));
                float gray=dot(c,float3(.21,.72,.07));
                float3 sharp=max(0,lerp(gray.xxx,c,2.45)*1.54-.045);
                sharp=floor(pow(sharp,.72)*11+.5)/11;
                float3 fry=sharp*float3(1.4,.78,1.26)+candy*(.14+.16*beat)+float3(.13,.01,.07);
                return half4(lerp(c,fry,amount*(.52+.36*_Cue.w)),1);
            }
            ENDHLSL
        }
    }
}
