Shader "ChudSelect/LeafburstDry"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _BaseMap("Grain",2D)="gray"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            struct V { float4 pos:SV_POSITION;half4 tint:COLOR;float2 uv:TEXCOORD0;half fog:TEXCOORD1; };
            V vert(float3 p:POSITION,half4 c:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.tint=c;o.uv=uv;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv;
                half grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).r;
                half4 blade=Painted(float2(.32+.46*uv.x,uv.y),14);
                half alpha=blade.a;
                half fibre=blade.r;
                Light sun=GetMainLight();
                half3 light=SampleSH(half3(0,1,0))*.71+.23+.61*sun.color;
                half3 amber=i.tint.rgb*light*(.61+.56*grain+.34*fibre+.12*step(.5,uv.x));
                return half4(MixFog(amber,i.fog),i.tint.a*alpha);
            }
            ENDHLSL
        }
    }
}
