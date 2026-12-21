Shader "ChudSelect/Brick Caster"
{
    Properties
    {
        _BaseMap("Kiln relief",2D)="gray"{}
        [HDR] _Tint("Paint and glow",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
        CBUFFER_END
        struct Input
        {
            float4 position:POSITION;
            half3 normal:NORMAL;
            half4 colour:COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Output
        {
            float4 clip:SV_POSITION;
            float3 world:TEXCOORD0;
            half3 normal:TEXCOORD1;
            half4 colour:COLOR;
            half fog:TEXCOORD2;
            float3 uv:TEXCOORD3;
            half heat:TEXCOORD4;
        };
        Output Vert(Input v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Output o;
            o.world=TransformObjectToWorld(v.position.xyz);
            o.clip=TransformWorldToHClip(o.world);
            o.normal=TransformObjectToWorldNormal(v.normal);
            o.colour=v.colour;
            o.heat=0;
            // The six-sided field brick is cold at its resting size. Once it
            // swells into the sphere, its bevel catches the kiln light.
            if(v.colour.a>.4 && v.colour.a<.6)
            {
                o.heat=saturate((length(TransformObjectToWorldDir(float3(0,1,0),false))-1.335)*16);
                o.colour.a=0;
            }
            if(v.colour.a>.15 && v.colour.a<.25)
            {
                o.colour.rgb=half3(.129,.075,.068);
                o.colour.a=0;
            }
            o.fog=ComputeFogFactor(o.clip.z);
            o.uv=v.position.xyz;
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags{"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            half4 Frag(Output i):SV_Target
            {
                float2 uv=frac((i.uv.xy+i.uv.z*float2(.39,.75))*2+.5);
                half detail=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).b;
                half3 n=normalize(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                half edge=pow(1-saturate(dot(n,view)),3);
                AmbientOcclusionFactor ao=HeroOcclusion(i.clip);
                Light sun=HeroMainLight(i.world);
                half3 direct=sun.color*(sun.shadowAttenuation*saturate(dot(n,sun.direction)))*ao.directAmbientOcclusion;
                half3 ambient=max(0,SampleSH(n))*ao.indirectAmbientOcclusion;
                half3 base=i.colour.rgb*_Tint.rgb;
                half3 result=base*(.28+ambient+direct*.52)*(.72+.4*detail);
                result+=base*(i.colour.a*4.6+.2+edge*.82)*_Tint.a+TitanBounce(i.world,edge);
                if(i.heat>0)
                {
                    float3 p=abs(i.uv)/float3(.114,.038,.054);
                    float seam=max(min(p.x,p.y),min(max(p.x,p.y),p.z));
                    float fire=smoothstep(.88,1,seam)*(.36+.64*detail);
                    result+=half3(1,.277,.036)*i.heat*(fire*1.65+.04);
                }
                return half4(MixFog(result,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Normals(Output i):SV_Target {return HeroEncodeNormal(i.normal);}
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
