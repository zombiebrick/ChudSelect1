Shader "Hidden/ChudSelect/ReplayClay"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float3 normalVS : TEXCOORD0; float3 positionVS : TEXCOORD1; };
            Varyings vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(positionOS);
                o.positionVS=TransformWorldToView(TransformObjectToWorld(positionOS));
                o.normalVS=mul((float3x3)UNITY_MATRIX_V,TransformObjectToWorldNormal(normalOS,false));
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 n=i.normalVS;
                if(dot(n,n)<1e-8)n=cross(ddx(i.positionVS),ddy(i.positionVS));
                n=SafeNormalize(n);
                float3 v=SafeNormalize(-i.positionVS);
                if(dot(n,v)<0)n=-n;
                float3 l=normalize(float3(-.56,.73,.42));
                float key=saturate(dot(n,l)*.84+.16);
                float rim=pow(1-saturate(dot(n,v)),3);
                float spec=pow(saturate(dot(n,normalize(l+v))),28);
                float3 color=float3(.08,.11,.15)+key*float3(.7,.66,.56)+rim*float3(.24,.43,.58)+spec*.22;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
