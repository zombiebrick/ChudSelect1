Shader "ChudSelect/RootstockLeaf"
{
    Properties { _Grain ("Rind", 3D)="" {} }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE3D(_Grain);
            SAMPLER(sampler_Grain);
            float4 _Sap;
            half grain(float3 p){ return SAMPLE_TEXTURE3D(_Grain,sampler_Grain,p).r-.5h; }
            
            struct Input { float3 rest:TEXCOORD1; float3 p:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float3 rest:TEXCOORD3; float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half3 c:COLOR; half2 uv:TEXCOORD2; };
            Output vert(Input v)
            {
                Output o;
                o.rest=v.rest;
                o.w=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c.rgb;
                o.uv=v.uv;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half3 n=normalize(i.n);
                Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 eye=GetWorldSpaceNormalizeViewDir(i.w);
                if(dot(n,eye)<0)n=-n;
                half ndl=dot(n,l.direction);
                half green=saturate((i.c.g-i.c.r)*5);
                half wrap=saturate(.25h+.75h*ndl);
                half3 lit=max(SampleSH(n),half3(.18,.23,.2))+l.color*wrap*l.shadowAttenuation;
                half back=pow(saturate(dot(-l.direction,eye)),3)*saturate(-ndl);
                half gloss=pow(saturate(dot(n,SafeNormalize(l.direction+eye))),38);
                float3 p=i.rest;
                half moss=grain(p*.34);
                half fleck=grain(p*1.73);
                half streak=grain(p*float3(1.4,1.4,.19)+moss*.052);
                half striation=streak*.77+fleck*.42+moss*.52;
                half3 pigment=i.c*clamp(.96+striation,.33,1.78);
                half3 transmission=green*back*half3(.06,.39,.24);
                half rim=pow(1-saturate(dot(n,eye)),3);
                half sheen=(rim*.22+gloss*.33)*green;
                if (i.uv.x>1.4)
                {
                    // Deep lichen islands between pale worn facets. UV.y falls to zero on the edge.
                    half cover=smoothstep(.38,.56,moss+.27*fleck+.17*streak+.58*i.uv.y);
                    half3 lichen=lerp(half3(.014,.047,.009),half3(.239,.325,.051),saturate(.42+moss+fleck));
                    lichen*=.77+.35*smoothstep(-.23,.24,streak+fleck);
                    half3 basalt=i.c*half3(.78,.87,1.04)*clamp(1+fleck+streak*.52,.48,1.59);
                    half fissure=1-smoothstep(.004,.027,abs(moss+fleck*.09));
                    basalt*=1-.53*fissure;
                    half bevel=1-smoothstep(.035,.23,i.uv.y+.095*fleck);
                    basalt+=bevel*half3(.16,.19,.20)*(.63+streak);
                    basalt+=half3(.021,.068,.006)*fissure*smoothstep(.3,.86,i.uv.y);
                    float wave=frac(.39*p.z-.81*_Time.y+.05*moss);
                    half flow=pow(saturate(1-abs(wave-.5)*2),5);
                    half3 sap=lerp(half3(3.7,.68,.074),half3(1.68,2.66,.54),_Sap.y)
                        *_Sap.x*(.13+1.45*fissure+.56*flow+1.16*bevel+.28*rim);
                    return half4(sap+lerp(basalt,lichen,cover)*(lit+.09)+(.07*rim+.11*gloss)*(1-cover),1);
                }
                half3 glow=i.uv.y*(1.15h+.22h*sin(_Time.y*2.2-p.z*3.1)+streak*.55)*half3(.13,1,.65);
                return half4(pigment*(lit+.13)+glow+transmission+half3(.48,1,.78)*sheen,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
