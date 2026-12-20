Shader "ChudSelect/Daniel/Court Motes"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _Family ("Leaf, coal, firefly", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-4" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Family;
            CBUFFER_END
            struct Data
            {
                float4 p:SV_POSITION;
                float2 uv:TEXCOORD0;
                half4 paint:COLOR;
                float phase:TEXCOORD1;
            };
            Data Vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 paint:COLOR)
            {
                float3 world=TransformObjectToWorld(p);
                Data o;
                o.p=TransformWorldToHClip(world);
                o.uv=2*uv-1;
                o.phase=_Time.y*(2.8+paint.g*2.7)+paint.g*151;
                o.paint=paint;
                o.paint.a*=smoothstep(.95,2.85,distance(world,_WorldSpaceCameraPos))
                    *smoothstep(.014,.23,world.y);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                half pulse=.65+.35*sin(i.phase);
                half4 art=Painted(i.uv*.5+.5,_Family<.5?14:13);
                half a=i.paint.a*art.a;
                if(_Family<.5)return half4(i.paint.rgb*art.rgb*a,a);
                return half4(i.paint.rgb*art.rgb*pulse*a*1.8,0);
            }
            ENDHLSL
        }
    }
}
