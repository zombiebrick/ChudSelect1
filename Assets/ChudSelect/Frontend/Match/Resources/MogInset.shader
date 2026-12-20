Shader "ChudSelect/MogInset"
{
    Properties
    {
        _MainTex("Portrait",2D)="black"{}
        _Fade("Opacity",Float)=1
        _Beat("Beat",Float)=0
        _Parish("Rose window",2D)="black"{}
        _Rails("Eight inlays",2D)="black"{}
        _Brushwork("Brushwork",2D)="black"{}
        _Drop("Active, level, pulse, seconds",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float rail:TEXCOORD1;};
            sampler2D _MainTex,_Rails,_Parish;
            float _Fade,_Beat;
            float4 _Drop;
            V vert(float3 v:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                float aspect=_ScreenParams.y/_ScreenParams.x;
                float2 size=float2(aspect,1)*.82;
                float2 p=float2(.97-.056*aspect*_Drop.x,.79)-(1-uv)*size;
                if(abs(v.z)>.5)
                {
                    // Outer rails are separate quads, culled during E.
                    float full=smoothstep(.90,1,_Drop.y);
                    float release=smoothstep(5.25,5.66,_Drop.w);
                    float swell=full*(1-release);
                    float width=.08+ .084*swell;
                    p=float2(v.z*(1-(.073+.026*swell-width*(uv.x-.5))*aspect),1.28*(uv.y-.5))*_Drop.x;
                }
                o.pos=float4(p.x,p.y*_ProjectionParams.x,0,1);
                o.uv=uv;
                o.rail=abs(v.z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float level=_Drop.y;
                float kick=_Drop.z;
                if(i.rail>.5)
                {
                    float2 rail=float2(.5*i.uv.x,i.uv.y);
                    half4 unlit=tex2D(_Rails,rail);
                    half4 lit=tex2D(_Rails,rail+float2(.5,0));
                    float edge=.1+.8*level;
                    float on=smoothstep(.0,.01,level)*(1-smoothstep(edge-.009,edge+.009,i.uv.y));
                    on=lerp(on,1,smoothstep(.985,1,level));
                    half4 crest=lerp(unlit*half4(.48,.53,.58,1),lit*half4(1,1.35,1.52,1),on);
                    float flare=saturate(1-abs(i.uv.y-edge)*17)*kick;
                    crest.rgb+=half3(.32,.71,1)*flare;
                    float discharge=1-smoothstep(.02,.27,abs(i.uv.y-(1.18-2.78*(_Drop.w-5.2))));
                    crest.rgb+=half3(1.5,1.14,.48)*discharge;
                    crest.a*=_Fade*.96*(1-smoothstep(5.53,5.82,_Drop.w));
                    return crest;
                }
                half4 hero=tex2D(_MainTex,i.uv);
                float2 p=(i.uv-.5)*2;
                float d=length(p);
                float glow=saturate(1-d);
                float cut=smoothstep(0,.22,1-max(abs(p.x),abs(p.y)));
                float3 tint=lerp(float3(.09,.52,.78),float3(.84,.45,.15),_Beat);
                float streak=exp(-abs(p.y+.65-.05*p.x)*15)*saturate(1-p.x*p.x);
                float3 col=lerp(tint,hero.rgb,hero.a)*(1-.65*streak*step(.5,hero.a)*step(.2,p.y+.65));
                if(_Drop.x<.5)return half4(col,_Fade*cut*max(.91*hero.a,.38*glow));

                // Use the Blender rose window and the game's hand-painted impact plate.
                float s,c;
                sincos(.28*_Drop.w+.21*level,s,c);
                float2 spoke=mul(float2x2(c,-s,s,c),p-float2(0,.085))/(1+.09*kick);
                half4 rose=tex2D(_Parish,clamp(.25+.245*spoke,.003,.497));
                rose.a*=1-smoothstep(.95,1.01,length(spoke));
                half4 rays=Painted(.5+.48*spoke,9);
                half3 bg=lerp(half3(.013,.056,.12),rose.rgb,rose.a*.8);
                bg+=rays.a*rays.rgb*half3(.28,.68,1.0)*(.26+.8*kick);
                col=lerp(bg,hero.rgb*(1+kick*.30),hero.a);
                float alpha=max(max(hero.a,.83*rose.a),max(.57*glow,kick*rays.a));
                return half4(col,_Fade*cut*alpha);
            }
            ENDHLSL
        }
    }
}
