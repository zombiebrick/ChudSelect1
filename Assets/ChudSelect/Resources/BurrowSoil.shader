Shader "ChudSelect/Burrow soil"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; float3 world:TEXCOORD0; half fog:TEXCOORD1; };
            Varyings Vert(float3 position:POSITION, half4 color:COLOR)
            {
                Varyings o;
                o.world=TransformObjectToWorld(position);
                o.clip=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.clip.z);
                o.color=color;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                half light=.64h+.48h*saturate(dot(n,half3(.45h,.82h,-.35h)));
                half3 soil=i.color.rgb*lerp(light,1.2h,i.color.a);
                #ifdef UNITY_COLORSPACE_GAMMA
                    soil=LinearToSRGB(soil);
                #endif
                return half4(MixFog(soil,i.fog),1);
            }
            ENDHLSL
        }
    }
}

