Shader "ChudSelect/Aram/ChuddleJade"
{
    Properties { _Face ("Original Chuddle", 2D)="white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Face);
            SAMPLER(sampler_Face);
            struct Input
            {
                float3 position:POSITION;
                float3 normal:NORMAL;
                half4 paint:COLOR;
                float3 projection:TEXCOORD0;
            };
            struct Data
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float3 projection:TEXCOORD2;
                half4 paint:COLOR;
                half fog:TEXCOORD3;
            };
            Data Vert(Input v)
            {
                Data o;
                o.world=TransformObjectToWorld(v.position);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.projection=v.projection;
                o.paint=half4(pow(abs(v.paint.rgb),2.2),saturate((1-v.paint.a)*1.1435));
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                half3 n=normalize(i.normal);
                half3 v=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half facing=saturate(dot(n,v));
                half key=saturate(.2+.8*dot(n,sun.direction));
                half3 fill=max(SampleSH(n),half3(.34,.31,.33));
                half3 direct=sun.color*key*lerp(.36,1.,sun.shadowAttenuation);
                half3 shade=fill+direct;
                half3 shell=i.paint.rgb;
                // Broad enamel highlights stay legible on a distant, moving wave.
                // Increase the highlight width as normal variation per pixel grows.
                half variation=saturate(length(fwidth(n))*.8);
                half3 h=SafeNormalize(v+sun.direction);
                half shine=pow(saturate(dot(n,h)),lerp(28,7,variation));
                half fresnel=pow(1-facing,3);
                half3 jade=shell*(shade+half3(.058,.09,.088))+fresnel*half3(.043,.092,.081)
                    +shine*(1-.82*variation)*direct*half3(.067,.115,.085);
                half ink=1-smoothstep(.025,.18+variation*.06,facing);
                jade*=1-ink*.56;
                // The source photo already contains ink, modelling and highlights.
                // Restrict local contrast to avoid doubling shadows on the glasses.
                half3 portrait=SAMPLE_TEXTURE2D(_Face,sampler_Face,clamp(i.projection.xy,.002,.998)).rgb;
                half amount=smoothstep(.02,.98,i.projection.z);
                // The high canopy can put the whole wave in shade. Hold the
                // glasses and jaw above black without lifting their ink outlines.
                half3 face=portrait*(.32+lerp(half3(.85,.89,.91),shade,.25));
                face+=.035*sqrt(saturate(portrait));
                half3 lit=lerp(jade,face,amount);
                lit+=i.paint.a*(1-amount)*shell*1.76;
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
