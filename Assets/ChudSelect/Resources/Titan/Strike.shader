Shader "ChudSelect/Titan strike"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            float4 _Strike; // mode, radius or half-width, progress, roll cue
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.p=uv;
                return o;
            }
            float stroke(float x,float width)
            {
                float aa=clamp(fwidth(x),.014,.16);
                return 1-smoothstep(width-aa,width+aa,abs(x));
            }
            half4 Frag(V i):SV_Target
            {
                float2 p=i.p;
                float r=length(p);
                float extent=_Strike.y;
                float t=_Strike.z;
                half3 amber=half3(1.8,.72,.08);
                half3 red=half3(1.62,.105,.025);
                if(_Strike.x>1.5)
                {
                    // The dangerous crest has a luminous centre and a tail
                    // on the side it has already crossed.
                    float d=r-extent;
                    float tail=saturate(1-abs(d)*1.8)*step(0,d*(_Strike.x<2.5?1:-1));
                    float core=stroke(d,.109);
                    return half4(lerp(amber,half3(1.42,.83,.23),core),.24*tail+.88*core);
                }
                bool lane=_Strike.x>.5;
                float d=lane?min(extent-abs(p.y),p.x+2):extent-r;
                float rim=stroke(d,.066);
                float fill=smoothstep(-.03,.16,d);
                float inset=stroke(d-.26,.035);
                // A closing fuse for the hammer. Rake teeth travel in the
                // actual strike direction, including mirrored second claws.
                float countdown=stroke(r-extent*(1-t),.069);
                float teeth=abs(frac((p.x+abs(p.y)*.58-t*6)*.333)-.5);
                float mark=lane?stroke(teeth,.04):countdown;
                float stripe=stroke(abs(p.y)-.38,.052)*stroke(p.x,.53);
                float glyph=fill*max(mark,lane?0:stripe);
                float flash=_Strike.w;
                half3 ink=lerp(red,amber,flash);
                half3 col=lerp(ink,half3(1.68,1.04,.47),saturate(.40*rim+.35*glyph+.16*flash));
                return half4(col,saturate(.89*rim+.53*inset+(.095+.105*t)*fill+.51*glyph));
            }
            ENDHLSL
        }
    }
}
