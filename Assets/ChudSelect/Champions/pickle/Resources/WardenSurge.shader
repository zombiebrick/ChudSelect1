Shader "ChudSelect/WardenSurge"
{
    Properties
    {
        _Wood("Leafburst timber",2D)="gray"{}
        _Grain("Heartwood grain",3D)=""{}
        _Brushwork("Brushwork",2D)="white"{}
        _Enemy("Hostile",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            TEXTURE2D(_Wood); SAMPLER(sampler_Wood);
            TEXTURE3D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float _Enemy;
            CBUFFER_END
            struct Varyings
            {
                float4 p:SV_POSITION;
                float4 uv:TEXCOORD0;
                half4 tint:COLOR;
                float3 world:TEXCOORD1;
            };
            Varyings vert(float3 p:POSITION,float4 uv:TEXCOORD0,half4 tint:COLOR)
            {
                Varyings o;
                o.tint=tint;
                o.world=TransformObjectToWorld(p);
                o.p=TransformObjectToHClip(p);
                o.uv=uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 ink=i.tint;
                if(i.uv.z<0)
                {
                    // Same volume and fibre scales as HeartwoodBark. Use the rest
                    // coordinate so growth carries the texture out of the ground.
                    float3 p=float3(i.uv.x*4,i.uv.y*2,i.uv.w);
                    half grain=SAMPLE_TEXTURE3D(_Grain,sampler_Grain,p*float3(.32,.054,.32)).r-.5;
                    half fibre=SAMPLE_TEXTURE3D(_Grain,sampler_Grain,p*float3(1.53,.19,1.53)+grain*.041).r-.5;
                    half seam=1-smoothstep(.013,.097,abs(grain+.15*fibre+.067));
                    float3 face=cross(ddy(i.world),ddx(i.world));
                    half3 normal=face*rsqrt(max(1e-12,dot(face,face)));
                    half timber=SAMPLE_TEXTURE2D(_Wood,sampler_Wood,float2(i.uv.x,i.uv.y+.17*i.uv.w)).r;
                    half3 wood=ink.rgb*(.54+timber*1.14)*(1+.47*grain+.43*fibre-.55*seam);
                    half moss=smoothstep(.13,.38,grain+.4*fibre)*abs(normal.y);
                    ink.rgb=lerp(wood,wood.g*half3(.89,1.23,.38),moss);
                    ink.rgb*=.61+.63*abs(dot(normal,float3(.32,.86,.39)));
                    ink.rgb+=half3(1,.31,.034)*seam*seam*.49;
                }
                else ink*=Painted(i.uv.xy,i.uv.z);
                ink.gb*=lerp(1,.48,_Enemy);
                return ink;
            }
            ENDHLSL
        }
    }
}
