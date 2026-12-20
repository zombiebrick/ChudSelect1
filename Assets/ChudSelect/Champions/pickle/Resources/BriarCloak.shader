Shader "ChudSelect/BriarCloak"
{
    Properties { _Grain("Weave",3D)="" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE3D(_Grain);
            SAMPLER(sampler_Grain);
            struct In {float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0;};
            struct Out {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half fog:TEXCOORD3;};
            Out vert(In v)
            {
                Out o;
                o.w=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 frag(Out i):SV_Target
            {
                float2 uv=i.uv;
                half3 view=SafeNormalize(GetWorldSpaceViewDir(i.w));
                half3 n=normalize(i.n);
                if(dot(view,n)<0)n=-n;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
                half grain=SAMPLE_TEXTURE3D(_Grain,sampler_Grain,float3(uv*float2(2.8,2.1),.1)).r-.5;
                half stain=SAMPLE_TEXTURE3D(_Grain,sampler_Grain,float3(uv*.22,.8)).r-.5;
                float border=min(min(uv.x,1-uv.x),1-uv.y);
                float aa=max(fwidth(border),.001);
                half edge=1-smoothstep(.007,.007+aa,abs(border-.023));
                half stitch=1-smoothstep(.002,.002+aa,abs(border-.047));
                float x=abs(uv.x-.5);
                float stem=abs(x-.012*sin(uv.y*14));
                float sprig=abs(frac(uv.y*8+2.6*x)-.5);
                half fern=(1-smoothstep(.017,.061+fwidth(sprig),sprig))*(1-smoothstep(.04,.17,x));
                fern=max(fern,1-smoothstep(.002,.008+aa,stem))*(1-smoothstep(.60,.78,uv.y));
                half3 dye=lerp(half3(.016,.086,.047),half3(.060,.156,.056),saturate(uv.y*.8+.29+stain));
                dye*=.73+.27*smoothstep(.02,.4,uv.y);
                dye=lerp(dye,half3(.27,.184,.052),saturate(edge*.84+stitch*.79+fern*.48));
                if(uv.x>1.5)
                {
                    half rib=1-smoothstep(.04,.16,abs(uv.x-3));
                    dye=lerp(half3(.067,.133,.024),half3(.29,.246,.041),uv.y)+half3(.11,.074,.021)*rib;
                }
                half3 sky=max(SampleSH(n),half3(.26,.29,.33));
                half3 direct=sun.color*sun.shadowAttenuation*(.14+.79*saturate(dot(n,sun.direction)));
                half grazing=1-saturate(dot(view,n));
                half3 color=dye*(sky+direct+.24)*(1+.51*grain+.31*stain);
                color+=half3(.11,.14,.089)*grazing*grazing;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
