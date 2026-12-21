Shader "ChudSelect/Daniel/Sedge"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Grove.hlsl"
            #include "Assets/ChudSelect/Art/ArenaFinish.hlsl"
            float4 _Lamp;
            float4 _Walker;
            TEXTURE2D(_TitanCut); SAMPLER(sampler_TitanCut);
            float _TitanExcavation;
            float4 _TitanSight;
            struct Varying { float4 pos:SV_POSITION; half3 paint:COLOR;float3 world:TEXCOORD0; };
            Varying Vert(float3 root:POSITION, float2 uv:TEXCOORD0, float2 eventData:TEXCOORD1, half4 paint:COLOR)
            {
                float3 p=TransformObjectToWorld(root);
                if(_TitanExcavation>.5)
                    p.y+=8*SAMPLE_TEXTURE2D_LOD(_TitanCut,sampler_TitanCut,p.xz/144.375+.5,0).a-2;
                float3 right=normalize(UNITY_MATRIX_I_V._m00_m10_m20);
                float3 front=cross(right,float3(0,1,0));
                float age=_Time.y-eventData.x;
                float growth=1-.91*smoothstep(.025,.135,age)*(1-smoothstep(5,8,age));
                float3 away=p-_Walker.xyz;
                float bend=(1-smoothstep(.05,1.34,length(away)))*growth;
                float wave=.24*gustField(p)+.055*sin(_Time.y*4+eventData.y*9+p.z);
                float h=uv.y*growth;
                if(_TitanExcavation>.5)
                    h*=.64*smoothstep(.05,1.21,titanPavingEdge(p.xz));
                p+=right*(uv.x*(.28+.72*growth)+wave*h)+front*eventData.y;
                p.y+=h*(1-.68*bend);
                p.xz+=away.xz*rsqrt(dot(away.xz,away.xz)+.03)*bend*h*1.1;
                Varying o;
                o.pos=TransformWorldToHClip(p);
                o.world=p;
                o.paint=paint.rgb*(.52+.48*growth+wave);
                return o;
            }
            half4 Frag(Varying i):SV_Target { 
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half forward=pow(saturate(dot(sun.direction,normalize(i.world-_WorldSpaceCameraPos))),3);
                half3 shade=half3(.25,.35,.49)+sun.shadowAttenuation*sun.color*(.48+.31*forward);
                if(_TitanExcavation>.5){
                    // Only fade a foreground bank above the player's footing in Titan Hunt.
                    if(_TitanSight.w>.5 && i.world.y>_TitanSight.y-.94){
                        float3 ray=_TitanSight.xyz-_WorldSpaceCameraPos;
                        float along=dot(i.world-_WorldSpaceCameraPos,ray)/max(.001,dot(ray,ray));
                        if(along>0 && along<.985){
                            float r=length(i.world-(_WorldSpaceCameraPos+ray*along));
                            float fade=smoothstep(1.07,1.72,r/max(.68,along));
                            clip(fade-.001-frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584)))));
                        }
                    }
                    clip(.21-SAMPLE_TEXTURE2D(_TitanCut,sampler_TitanCut,i.world.xz/144.375+.5).r);
                    shade*=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                }
                shade+=lantern(i.world,half3(0,1,0),_Lamp.xyz);
                return half4(horizon(i.world,arenaLeaf(i.paint)*shade,sun.direction),1);
             }
            ENDHLSL
        }
    }
}
