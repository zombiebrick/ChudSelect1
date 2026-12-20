Shader "ChudSelect/BriarSpring"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../../rat/Resources/DanielHarbour/Grove.hlsl"
            float4 _Lamp;
            struct Out { float4 pos:SV_POSITION; half3 tint:COLOR; float3 world:TEXCOORD0; half emissive:TEXCOORD1; };
            Out vert(float4 vertex:POSITION, half4 tint:COLOR, float2 uv:TEXCOORD0)
            {
                Out o;
                float3 p=TransformObjectToWorld(vertex.xyz);
                if(uv.x>=0)p.x+=.025*uv.y*gustField(p);
                o.pos=TransformWorldToHClip(p);
                o.world=p;
                o.emissive=uv.x>.8 ? 1 : 0;
                o.tint=tint.rgb*half3(.83,.61,.49)*(.42h+.65h*uv.y);
                if(uv.x< -3.5) o.tint=tint.rgb*(.42+.95*uv.y);
                else if(uv.x< -2.5) o.tint=tint.rgb*.85;
                else if(uv.x< -1.5) o.tint=half3(.037,.016,.009);
                else if(uv.x<0) o.tint=half3(.32,.13,.045)*(.32+uv.y);
                else if(uv.x>.8) o.tint=half3(2.4,1.63,.32);
                else if(uv.x>.2) o.tint*=1.29;
                return o;
            }
            half4 frag(Out i):SV_Target
            {
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 shade=half3(.25,.35,.49)+sun.shadowAttenuation*sun.color*.48;
                shade+=lantern(i.world,half3(0,1,0),_Lamp.xyz);
                return half4(horizon(i.world,lerp(i.tint*shade,i.tint,i.emissive),sun.direction),1);
            }
            ENDHLSL
        }
    }
}
