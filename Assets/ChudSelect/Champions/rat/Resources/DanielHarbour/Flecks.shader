Shader "ChudSelect/Daniel/Flecks"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _Leaf ("Leaf silhouette", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            ZWrite Off Cull Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Leaf;
            CBUFFER_END
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Varying Vert(float3 pos:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                Varying o;
                o.pos = TransformObjectToHClip(pos);
                o.uv = 2 * uv - 1;
                o.color = color;
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                half4 art=Painted(i.uv*.5+.5,_Leaf>.5?14:8);
                half a=art.a*i.color.a;
                return half4(art.rgb*i.color.rgb*a*(_Leaf>.5?1:3),_Leaf>.5?a:0);
            }
            ENDHLSL
        }
    }
}
