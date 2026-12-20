Shader "ChudSelect/Heartwood Bark"
{
    Properties
    {
        _Grain ("Wood", 3D)="" {}
        _Heat ("Sap", Float)=1
        _Stone ("Amber fissures",Float)=0
        _Sprout ("Graft growth",Float)=100
        _Reclaim ("Return to roots",Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE3D(_Grain);
        SAMPLER(sampler_Grain);
        float _Heat, _Stone, _Reclaim, _Sprout;
        float noise3d(float3 p){return SAMPLE_TEXTURE3D(_Grain,sampler_Grain,p).r-.5;}
        // A spreading front of lichen crawls down the grain as the core
        // comes free. Bark remains opaque through shadow and depth passes.
        float3 mulch(float3 wood,float3 p,float3 n,float grain,float fibre,float patchy,float split)
        {
            if(_Reclaim<=0)return wood;
            float3 axis=(p-float3(0,2.9,.35))*float3(.31,.27,.21);
            float age=1.58*_Reclaim-length(axis)+.22*patchy+.11*grain+.068*fibre;
            float bruised=smoothstep(-.16,.11,age);
            float moss=smoothstep(.018,.39,age+.36*fibre+.23*patchy)*saturate(.58+n.y*.54);
            float spore=1-smoothstep(.0,.072,abs(age-.16));
            float3 rot=wood*float3(.51,.38,.32)+float3(.072,.048,.033)*(1-split);
            float3 green=lerp(float3(.042,.083,.029),float3(.22,.32,.078),saturate(.49+2*grain+patchy));
            return lerp(lerp(wood,rot,bruised),green,moss)+spore*float3(.39,.26,.064)*saturate(split+fibre);
        }
        struct CutVertex {float4 p:SV_POSITION; float3 rest:TEXCOORD0;float onset:TEXCOORD1;};
        half4 cutFragment(CutVertex i):SV_Target
        {
            clip(_Sprout-i.onset);
            
            return 0;
        }
        ENDHLSL
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
            struct Input {float2 path:TEXCOORD2;float3 rest:TEXCOORD1; float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR;};
            struct Varying {float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float3 rest:TEXCOORD2; float4 c:COLOR;float onset:TEXCOORD3;};
            Varying vert(Input v)
            {
                Varying o;
                o.w=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c;
                o.onset=v.path.x;o.rest=v.rest;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                clip(_Sprout-i.onset);
                float3 p=i.rest;
                float3 view=GetWorldSpaceNormalizeViewDir(i.w);
                float3 n=normalize(i.n);
                if(dot(view,n)<0)n=-n;
                Light sun=HeroMainLight(i.w);
                float patchy=noise3d(p*.093);
                float grain=noise3d(p*float3(.32,.054,.32)+patchy*.026);
                float fibre=noise3d(p*float3(1.53,.19,1.53)+grain*.041);
                float pores=noise3d(p*2.2);
                float split=1-smoothstep(.013,.097,abs(grain+.15*fibre+.067));
                float crest=smoothstep(.12,.39,grain+.47*fibre);
                float ridge=grain*.017+fibre*.005+pores*.002-split*.006;
                // Derive a relief normal directly from the deformed surface.
                float3 x=ddx(i.w),y=ddy(i.w);
                float3 u=cross(y,n),v=cross(n,x);
                float det=dot(x,u);
                n=normalize(n-clamp((u*ddx(ridge)+v*ddy(ridge))*sign(det)/max(abs(det),1e-8),-.52,.52));
                float3 wood=i.c.rgb*(1+.52*patchy+.38*fibre+.43*pores-.55*split);
                wood+=crest*float3(.043,.029,.014);
                float moss=smoothstep(.19,.41,patchy+.33*fibre+.18*pores)*saturate(n.y+.28);
                wood=mulch(lerp(wood,wood.g*float3(.89,1.23,.38),moss),p,n,grain,fibre,patchy,split);
                AmbientOcclusionFactor ao=HeroOcclusion(i.p);
                float3 light=(SampleSH(n)+float3(.14,.11,.095))*ao.indirectAmbientOcclusion+
                    sun.color*(.13+.87*saturate(dot(n,sun.direction)))*sun.shadowAttenuation*ao.directAmbientOcclusion;
                float rim=pow(1-saturate(dot(view,n)),3);
                float3 rgb=wood*light+rim*float3(.087,.097,.089);
                float3 d=(p-float3(0,2.98,.8))*float3(1.25,1,1.6);
                float halo=exp2(-dot(d,d)*5.7);
                float sap=i.c.a;
                // A hot fissure follows the same relief as the surface normal.
                sap=max(sap,_Stone*split*split*smoothstep(-.11,.2,patchy+fibre*.33)*.76);
                rgb+=float3(1,.235,.029)*_Heat*halo*(.29+.87*split);
                rgb+=lerp(float3(1.42,.196,.009),float3(3.7,1.53,.21),sap)*sap*_Heat*(1+.34*pores);
                
                return half4(rgb+TitanBounce(i.w,rim),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex castVertex
            #pragma fragment cutFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            CutVertex castVertex(Attributes v,float3 rest:TEXCOORD1,float2 path:TEXCOORD2)
            {
                CutVertex o;
                o.p=GetShadowPositionHClip(v);
                o.onset=path.x;o.rest=rest;
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex barkVertex
            #pragma fragment barkNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
            struct Skin {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 rest:TEXCOORD1;float onset:TEXCOORD2;};
            Skin barkVertex(float3 p:POSITION,float3 n:NORMAL,float3 rest:TEXCOORD1,float2 path:TEXCOORD2)
            {
                Skin o;
                o.p=TransformObjectToHClip(p);
                o.rest=rest;o.onset=path.x;o.n=TransformObjectToWorldNormal(n);
                return o;
            }
            half4 barkNormals(Skin i):SV_Target
            {
                clip(_Sprout-i.onset);
                
                return HeroEncodeNormal(normalize(i.n));
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex depthVertex
            #pragma fragment cutFragment
            CutVertex depthVertex(float3 p:POSITION,float3 rest:TEXCOORD1,float2 path:TEXCOORD2)
            {
                CutVertex o;
                o.p=TransformObjectToHClip(p);
                o.onset=path.x;o.rest=rest;
                return o;
            }
            ENDHLSL
        }
    }
}
