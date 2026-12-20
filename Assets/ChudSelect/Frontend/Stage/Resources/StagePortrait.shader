Shader "ChudSelect/StagePortrait"
{
    Properties
    {
        _BaseMap("Image",2D)="white"{}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _Paint("Paint",Float)=1
        _Metal("Metal",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Paint, _Metal;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; float3 eye:TEXCOORD2; half3 hue:COLOR; };
            V Vert(float3 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0, half4 paint:COLOR)
            {
                V o;
                float3 world=TransformObjectToWorld(p);
                o.eye=GetWorldSpaceNormalizeViewDir(world);
                o.pos=TransformWorldToHClip(world);
                o.uv=uv;
                o.n=TransformObjectToWorldNormal(n);
                o.hue=lerp(half3(1,1,1),paint.rgb,_Paint)*_BaseColor.rgb;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 albedo=i.hue*SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                float3 n=normalize(i.n);
                float3 v=normalize(i.eye);
                float3 key=normalize(float3(.69,.92,.91));
                float3 side=normalize(float3(-.97,.38,-.54));
                half rim=pow(1-saturate(abs(dot(n,v))),2.8);
                half spec=pow(saturate(dot(n,normalize(key+v))),44.0);
                half edge=saturate(dot(n,side));
                half3 tint=half3(.23,.28,.4)+half3(1.23,1.05,.85)*saturate(.15+.85*dot(n,key));
                tint+=half3(.34,.21,.29)*edge+half3(.23,.079,.022)*saturate(-n.y);
                half3 light=albedo*tint+spec*(.044+_Metal*.39);
                light+=rim*(half3(.68,.36,.16)*edge+half3(.82,.48,.21)*saturate(n.x+n.y*.65));
                return half4(light,1);
            }
            ENDHLSL
        }
    }
}
