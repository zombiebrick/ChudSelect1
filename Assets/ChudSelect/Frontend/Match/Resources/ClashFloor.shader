Shader "ChudSelect/ClashFloor"
{
    Properties { _Footprint("Footprint",Vector)=(0,3,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Footprint;
            CBUFFER_END
            struct Output { float4 clip:SV_POSITION; float2 floorPos:TEXCOORD0; };
            Output vert(float4 p:POSITION)
            {
                Output o;
                o.clip=TransformObjectToHClip(p.xyz);
                o.floorPos=p.xy*16+float2(0,1.6);
                return o;
            }
            float shadow(float2 p) {return exp(-dot(p,p)*2.7);}
            half4 frag(Output i):SV_Target
            {
                float2 p=i.floorPos;
                float2 d=p-float2(0,1.6);
                float2 f=p-float2(0,_Footprint.x);
                float2 a=p-float2(0,_Footprint.y);
                float shade=saturate(shadow(f)+shadow(a));
                float pool=exp(-d.x*d.x*.32-d.y*d.y*.084);
                float grit=frac(52.982*frac(dot(floor(p*108),float2(.06711,.00584))));
                float age=max(0,_Footprint.z-.4);
                float wave=exp(-abs(length(d)-9*age)*13)*exp(-6*age)*step(.001,age);
                float3 tint=lerp(float3(.055,.122,.19),float3(.152,.086,.044),_Footprint.w);
                float3 surface=(tint*(.44+grit*.35)*pool+wave*tint*1.8)*(1-shade*.96);
                return half4(surface,saturate(pool*2));
            }
            ENDHLSL
        }
    }
}
