Shader "ChudSelect/UltraMetal"
{
    Properties { _Label ("Can label",2D)="white" {} _Portrait ("Portrait light",Float)=0 _Pulse ("Contact",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
            TEXTURE2D(_Label);
            SAMPLER(sampler_Label);
            CBUFFER_START(UnityPerMaterial)
                float _Portrait;
                float _Pulse;
            CBUFFER_END
            struct V {float4 clip:SV_POSITION;float3 n:TEXCOORD0;float3 world:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;};
            V vert(float3 pos:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                V o;
                o.clip=TransformObjectToHClip(pos);
                o.n=TransformObjectToWorldNormal(normal);
                o.world=TransformObjectToWorld(pos);
                o.uv=uv;o.color=color;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 n=normalize(i.n),view=GetWorldSpaceNormalizeViewDir(i.world);
                half3 wrap=SAMPLE_TEXTURE2D(_Label,sampler_Label,i.uv).rgb;
                if(_Portrait>.5)
                {
                    // A fixed softbox keeps the print visible in the inset, even
                    // when the main camera is under a roof or in deep shadow.
                    half3 lamp=normalize(half3(-.46,.78,.69));
                    half rim=pow(1-saturate(dot(n,view)),3);
                    half spec=pow(saturate(dot(n,SafeNormalize(view+lamp))),52);
                    half3 pigment=i.uv.y>.001?saturate(1.25*wrap-.225):i.color.rgb;
                    half3 studio=half3(.43,.48,.56)+.81*saturate(dot(lamp,n));
                    return half4(pigment*studio+(.55*spec+.25*rim)*i.color.a,1);
                }
                half3 baseColor=i.uv.y>.001?wrap:i.color.rgb;
                Light key=HeroMainLight(i.world);
                half ndl=saturate(dot(key.direction,n));
                half shine=pow(saturate(dot(n,SafeNormalize(view+key.direction))),65);
                half rim=pow(1-saturate(dot(n,view)),3);
                AmbientOcclusionFactor ao=HeroOcclusion(i.clip);
                half3 light=(.42+SampleSH(n))*ao.indirectAmbientOcclusion+.74*key.color*ndl*key.shadowAttenuation*ao.directAmbientOcclusion;
                half3 glint=half3(.56,.84,1)*_Pulse*(.16+rim*1.65+shine);
                return half4(TitanBounce(i.world,rim)+baseColor*light+(.57*shine+.23*rim)*i.color.a+glint,1);
            }
            ENDHLSL
        }
        UsePass "ChudSelect/Regalia/DepthNormals"
        UsePass "ChudSelect/Regalia/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
