Shader "ChudSelect/Regalia"
{
    Properties { _Forge("Brushed metal",2D)="white" {} _Tint("Tint",Color)=(1,1,1,1) _Fire("Ascension",Range(0,1))=0 _Portrait("Gallery light",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint, _Bell;
        float4x4 _HeadSpace;
        float _Fire, _Portrait;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            TEXTURE2D(_Forge);
            SAMPLER(sampler_Forge);
            struct V {float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; half3 paint:COLOR; half alloy:TEXCOORD3; half stone:TEXCOORD4; float2 uv:TEXCOORD2;};
            V vert(float3 pos:POSITION,float3 normal:NORMAL,half4 color:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.normal=TransformObjectToWorldNormal(normal);
                o.world=TransformObjectToWorld(pos);
                o.paint=color.rgb;
                o.alloy=smoothstep(.48,.85,color.a);
                // Royal's Helm group shares a .47 finish across face, hair and beard.
                // Keep the separately painted gold Gaze inlay.
                o.stone=(abs(color.a-.47)<.012 && color.r<.85)?1:0;
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.world);
                float rim=pow(1-saturate(abs(dot(n,v))),3);
                float3 lightDirection,illumination;
                float visibility;
                if(_Portrait>.5)
                {
                    lightDirection=normalize(float3(.69,.92,.91));
                    float edge=saturate(dot(n,normalize(float3(-.97,.38,-.54))));
                    illumination=float3(.25,.30,.42)+float3(1.23,1.05,.85)*saturate(.15+.85*dot(n,lightDirection))
                        +float3(.34,.21,.29)*edge;
                    visibility=1;
                }
                else
                {
                    Light key=HeroMainLight(i.world);
                    AmbientOcclusionFactor ao=HeroOcclusion(i.pos);
                    visibility=key.shadowAttenuation*ao.directAmbientOcclusion;
                    lightDirection=key.direction;
                    illumination=(.32+SampleSH(n))*ao.indirectAmbientOcclusion+
                        saturate(dot(n,key.direction))*key.color*visibility;
                }
                float gloss=pow(saturate(dot(n,SafeNormalize(lightDirection+v))),34)*visibility;
                half grain=SAMPLE_TEXTURE2D(_Forge,sampler_Forge,i.uv).r;
                float3 baseColor=lerp(.68+.32*grain,grain,i.alloy)*i.paint*illumination;
                float3 metal=baseColor+gloss*grain*lerp(.028,.34+i.paint*.46,i.alloy)+rim*lerp(.034,.12,i.alloy);
                if(i.stone>.5)
                {
                    // Keep the vein field continuous across the plate UV seams.
                    float3 p=mul(_HeadSpace,float4(i.world,1)).xyz;
                    float2 plane=float2(p.x+.47*p.z,p.y-.72*p.z);
                    float weather=SAMPLE_TEXTURE2D(_Forge,sampler_Forge,plane*1.08+.29).r;
                    float speckle=SAMPLE_TEXTURE2D(_Forge,sampler_Forge,plane.yx*3.7).r;
                    float3 dx=ddx(i.world),dy=ddy(i.world);
                    float curvature=(dot(ddx(n),dx)+dot(ddy(n),dy))/max(.000001,dot(dx,dx)+dot(dy,dy));
                    float detail=1-smoothstep(.004,.033,max(length(dx),length(dy)));
                    float cavity=saturate(-curvature*.012);
                    float edge=saturate(curvature*.009);
                    float exposure=lerp(.72,.91,saturate(_Portrait));
                    float stain=saturate(.54*(1-smoothstep(.43,.84,weather))+.46*cavity*detail+.21*(1-n.y)-.19*edge);
                    float vein=abs(sin(dot(p,float3(19,11,28))+1.4*sin(13*p.x+11*p.y)+.48*weather));
                    float3 stone=lerp(float3(.585,.561,.507),float3(.212,.195,.158),stain);
                    stone*=exposure*lerp(.70,1.0,smoothstep(.01,.17,vein));
                    stone*=.67+.27*weather+.16*speckle;
                    stone*=lerp(1,.47+.53*smoothstep(.24,.56,speckle),detail);
                    metal=stone*illumination+gloss*.062+rim*float3(.044,.048,.053);
                }
                float falloff=1-smoothstep(.58,1.17,distance(_Bell.xyz,i.world));
                metal+=float3(1,.33,.044)*_Bell.w*falloff*(.14+rim*2.4+.38*gloss);
                return half4(metal*_Tint.rgb+_Fire*float3(1.4,.27,.028)*rim+_Tint.rgb*_Tint.a,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex HeroNormalsVertex
            #pragma fragment HeroNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off
            ColorMask R
            HLSLPROGRAM
            #pragma vertex HeroDepthVertex
            #pragma fragment HeroDepthFragment
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}

