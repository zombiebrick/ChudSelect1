Shader "ChudSelect/FaultGround"
{
    Properties
    {
        _Age ("Seconds",Float)=0
        _Mode ("Bell / Ward / Tear",Float)=0
        _Forge ("Weathering",2D)="gray" {}
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" "RenderType"="Opaque"}
        HLSLINCLUDE
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
            TEXTURE2D(_Forge);
            SAMPLER(sampler_Forge);
            CBUFFER_START(UnityPerMaterial)
            float _Age,_Mode;
            CBUFFER_END
            float Front(float r)
            {
                return _Age+.035-r*(_Mode>1.5?.045:_Mode>.5?.083:.036);
            }
            struct V {float4 clip:SV_POSITION;float3 world:TEXCOORD0;float2 data:TEXCOORD1;float3 normal:TEXCOORD2;};
            V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
            {
                V o;
                float r=_Mode>1.5?max(0,p.z):length(p.xz);
                // Fissures arrive first. The lips lift behind them, then settle
                // into the terrain, with less displacement at the outer rim.
                float rise=saturate(Front(r)*7.5);
                float heal=smoothstep(20,30,_Age);
                float settle=.59+.41*(1-smoothstep(.35,1.18,_Age));
                float rim=_Mode>1.5?1:1-.84*smoothstep(2.15,4.35,r);
                float lift=rise*(1-heal)*rim*settle*(1+sin(3.14159*rise)*.60);
                p.y*=lift;
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n*float3(max(lift,.001),1,max(lift,.001)));
                o.data=float2(uv.x,r);
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            void Cut(V i)
            {
                float r=i.data.y;
                float grit=hash(floor(i.world.xz*38));
                clip(Front(r));
                float erosion=(_Mode>1.5?0:.42*smoothstep(3.35,4.65,r))+smoothstep(20,30,_Age);
                if(_Mode<1.5)clip(4.65-r);
                clip(1-erosion-grit);
            }
            half4 depth(V i):SV_Target { Cut(i); return 0; }
            half4 normals(V i):SV_Target { Cut(i); return HeroEncodeNormal(i.normal); }
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="UniversalForwardOnly"}
            Cull Off Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 frag(V i):SV_Target
            {
                Cut(i);
                float r=i.data.y;
                float grit=hash(floor(i.world.xz*38));
                Light sun=HeroMainLight(i.world);
                float3 n=normalize(i.normal);
                AmbientOcclusionFactor ao=HeroOcclusion(i.clip);
                // Project in arena space so the patina remains stationary while
                // the slabs rise. A darker seam and pale chipped edge survive cooling.
                float grain=SAMPLE_TEXTURE2D(_Forge,sampler_Forge,i.world.xz*.65).r;
                float seam=1-smoothstep(.035,.16,i.data.x);
                float mineral=.62+.38*saturate(i.data.x);
                bool ward=_Mode>.5 && _Mode<1.5;
                half3 basalt=lerp(half3(.061,.064,.079),half3(.29,.245,.19),smoothstep(.43,.91,grain));
                basalt*=mineral*(.79+.24*grit+.27*grain)*(1-.63*seam);
                BRDFData rock;
                half alpha=1;
                InitializeBRDFData(basalt,0,half3(.04,.04,.04),.21+.32*grain,alpha,rock);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float3 stone=LightingPhysicallyBased(rock,sun,n,view)*ao.directAmbientOcclusion+
                    (.17+SampleSH(n))*rock.diffuse*ao.indirectAmbientOcclusion;
                float front=Front(r);
                float pulse=1-smoothstep(.005,.105,front);
                float ember=seam*(.58+.52*grit)*exp(-1.55*max(front,0))*(1-smoothstep(2,3,_Age));
                float flash=exp(-16*_Age)*saturate(1.25-r);
                float heat=ember+pulse*(.15+.55*seam)+flash*.85;
                float3 glow=ward?float3(.085,.79,1.5):float3(1.56,.33,.039);
                return half4(stone+glow*(heat+.31*exp(-7*front)*mineral),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags {"LightMode"="DepthOnly"}
            Cull Off ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment depth
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags {"LightMode"="DepthNormals"}
            Cull Off 
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment normals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            Cull Off ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment depth
            ENDHLSL
        }
    }
}

