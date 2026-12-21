Shader "ChudSelect/Daniel/Bough"
{
    Properties { [HideInInspector] _Hunt ("Hunt", Float) = 0
        _BaseMap ("Leaf spray",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Grove.hlsl"
        #include "Assets/ChudSelect/Art/ArenaFinish.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _Lamp;
            float4 _Actor;
            float _Fir;
            float _Hunt;
        CBUFFER_END
        struct Data {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; half3 col:COLOR;};
        Data Vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR)
        {
            Data o;
            float3 w=TransformObjectToWorld(p);
            w.xz+=float2(.23,.09)*uv.y*uv.y*gustField(w)*(1-.74*_Fir);
            o.world=w;
            o.pos=TransformWorldToHClip(w);
            o.uv=uv;
            o.col=SRGBToLinear(c.rgb);
            return o;
        }
        half4 sampleLeaf(Data i)
        {
            half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
            clip(tex.a-lerp(.34,.09,smoothstep(12,55,distance(_WorldSpaceCameraPos,i.world))));
            return tex;
        }
        half4 Depth(Data i):SV_Target {sampleLeaf(i);return 0;}
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Data i):SV_Target
            {
                half4 leaf=sampleLeaf(i);
                float3 p=i.world;
                if(_Hunt>.5) clip(distance(p,_WorldSpaceCameraPos)-3.6);
                clip(coverFade(p,_Actor.xyz+float3(0,1,0))-.48);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                half thru=pow(saturate(dot(sun.direction,normalize(p-_WorldSpaceCameraPos))),3);
                half3 albedo=arenaLeaf(i.col)*(.21+leaf.r*1.42)*(.56+.57*i.uv.y);
                half3 fill=half3(.31,.39,.51)+sun.color*(.48+.49*thru)*sun.shadowAttenuation;
                half3 lit=albedo*(fill+lantern(p,half3(0,1,0),_Lamp.xyz));
                half3 tinted=horizon(p,lit,sun.direction);
                if(_Hunt>.5) tinted=lerp(lit*half3(2.05,.59,.32),tinted,.32);
                return half4(tinted,1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="ShadowCaster"}
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="DepthOnly"}
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            ENDHLSL
        }
    }
}
