Shader "ChudSelect/Regalia"
{
    Properties { _Tint("Tint",Color)=(1,1,1,1) _Fire("Ascension",Range(0,1))=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Fire;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; half3 paint:COLOR;};
            V vert(float3 pos:POSITION,float3 normal:NORMAL,half4 color:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceViewDir(TransformObjectToWorld(pos));
                o.paint=color.rgb;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                Light key=GetMainLight();
                float3 n=normalize(i.normal),v=normalize(i.view);
                float rim=pow(1-saturate(abs(dot(n,v))),3);
                float gloss=pow(saturate(dot(n,normalize(key.direction+v))),34);
                float3 baseColor=i.paint*(.32+SampleSH(n)+saturate(dot(n,key.direction))*key.color);
                float3 metal=baseColor+gloss*(.29+i.paint*.4)+rim*.12;
                return half4(metal*_Tint.rgb+_Fire*float3(1.4,.27,.028)*rim+_Tint.rgb*_Tint.a,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
