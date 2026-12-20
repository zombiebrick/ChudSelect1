Shader "ChudSelect/Aram/Thicket"
{
    Properties { _BaseMap ("Leaf spray",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Assets/ChudSelect/Champions/rat/Resources/DanielHarbour/Grove.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)

            float4 _Actor;

        CBUFFER_END
        struct Data {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; half3 col:COLOR;};
        Data Vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR)
        {
            Data o;
            float3 w=TransformObjectToWorld(p);
            w.xz+=float2(.16,.07)*uv.y*uv.y*gustField(w)*lerp(.27,1,smoothstep(.1,1.7,w.y));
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
                clip(coverFade(p,_Actor.xyz+float3(0,1,0))-.48);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                half thru=pow(saturate(dot(sun.direction,normalize(p-_WorldSpaceCameraPos))),3);
                // Pale shoot tips catch the broken light of the canopy. Cool, darker
                // bases tie the edge of every individual spray to the soil.
                half moss=smoothstep(0,7,-p.z);
                half tip=saturate(i.uv.y);
                half3 albedo=i.col*(.26+leaf.r*1.64)*(.48+.83*tip);
                half above=smoothstep(.1,1.37,p.y);
                half speckle=.56+.27*sin(dot(p,float3(2.41,.72,1.49)))+
                    .17*sin(dot(p,float3(-.41,1.86,2.28))+_Time.y*.49);
                half3 shade=half3(.31,.41,.54)+moss*half3(.056,.18,.11);
                half3 fill=shade+sun.color*(.41+.47*thru)*sun.shadowAttenuation;
                float lampZ=clamp(round(p.z/12)*12,0,96);
                float3 delta=float3(sign(p.x)*(11.71+7*saturate((30-lampZ)/18)),3.66,lampZ)-p;
                float d2=dot(delta,delta);
                fill+=float3(1,.39,.105)*(13*saturate(1-d2/48)/(1+d2));
                half3 lit=albedo*fill*lerp(.68,1,above);
                lit+=albedo*moss*half3(.9,.71,.23)*smoothstep(.45,.94,speckle)*tip*tip;
                lit+=moss*half3(.045,.118,.032)*thru*above*tip;
                return half4(horizon(p,lit,sun.direction),1);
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
