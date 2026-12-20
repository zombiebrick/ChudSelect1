Shader "ChudSelect/Daniel/Brine"
{
    Properties
    {
        [HideInInspector] _Hunt ("Hunt", Float) = 0
        _Patina ("Salt and wear", 2D) = "gray" {}
        _Kind ("Stone, tide, metal, leather", Float) = 0
        [HideInInspector] _Pavers ("Court", 2D) = "gray" {}
        _Moor ("Paving and moss", 2D) = "gray" {}
        _Relief ("Ground relief", 2D) = "gray" {}
        _Tint ("Finish", Color) = (1,1,1,1)
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma editor_sync_compilation
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Grove.hlsl"
            TEXTURE2D(_Pavers);
            TEXTURE2D(_TitanCut); SAMPLER(sampler_TitanCut);
            float _TitanExcavation;
            float4 _TitanSight;
            TEXTURE2D(_Moor);
            TEXTURE2D(_Relief);
            TEXTURE2D(_Patina);
            SAMPLER(sampler_Patina);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _Fire;
                float4 _Lamp;
                float4 _Actor;
                float4 _Target;
                float _Kind;
                float _Hunt;
            CBUFFER_END
            struct Data {
                float4 clipPos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 local:TEXCOORD1;
                float2 uv:TEXCOORD3;
                half3 normal:TEXCOORD2;
                half3 paint:COLOR;
            };
            Data Vert(float3 p:POSITION, float3 n:NORMAL, half4 c:COLOR,float2 uv:TEXCOORD0)
            {
                Data o;
                o.local=p;
                o.uv=uv;
                o.world=TransformObjectToWorld(p);
                o.clipPos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                o.paint=c.rgb;
                return o;
            }
            half4 Salt(float2 uv)
            {
                half4 s=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                    s.rgb=LinearToSRGB(s.rgb);
                #endif
                return s;
            }
            half4 Frag(Data i):SV_Target
            {
                float3 p=i.world;
                half3 N=normalize(i.normal);
                half3 V=GetWorldSpaceNormalizeViewDir(p);
                float dist=distance(p,_WorldSpaceCameraPos);
                float2 tile=p.xz*.21;
                if(abs(N.y)<.55) tile=float2(p.x+p.z*.73,p.y)*.17;
                if(_Kind>1.5 && _Kind<3.5) tile=float2(i.local.x+i.local.y*.37,i.local.z+i.local.y*.72)*2.6;
                half4 grain=Salt(tile);
                half4 pits=Salt(tile*3.7+.47);
                half3 baseCol=(_Kind>1.5 && _Kind<3.5)?_Tint.rgb:SRGBToLinear(i.paint);
                if(_Kind>3.5 && _Kind<4.5)
                {
                    // Relief is authored as uncompressed RGB components in top-down UV space.
                    baseCol=SAMPLE_TEXTURE2D(_Moor,sampler_Patina,i.uv).rgb;
                    if(_Hunt>.5)
                    {
                        // The abbey way meets a cross street between the bells.
                        // Two thinner tracks lead back to the southern keeps.
                        float2 weather=Salt(p.xz*.028).bg-.5;
                        float crossStreet=abs(p.z-13+weather.y*2)+max(0,abs(p.x+5)-18);
                        float approach=abs(p.x)-3.25;
                        float2 south=float2(abs(p.x),p.z+5);
                        float2 route=float2(18,-9);
                        float track=length(south-route*saturate(dot(south,route)/dot(route,route)));
                        float fork=smoothstep(1,20,p.z);
                        float climb=abs(abs(p.x)-11+5*fork+sign(p.x)*fork*(1-fork)*5);
                        climb+=max(0,abs(p.z-11)-9);
                        float edge=min(climb-1.15,min(approach,min(crossStreet-1.85,track-1.23)));
                        float erosion=weather.x*3.6+(grain.b-.5)*1.55+(pits.g-.5)*.72;
                        float road=1-smoothstep(-.7,1.15,edge+erosion);
                        float2 paving=p.xz*.188+weather*.065;
                        float2 block=1-abs(frac(paving*.5)*2-1);
                        half3 stone=SAMPLE_TEXTURE2D(_Pavers,sampler_Patina,block).rgb;
                        float2 shifted=1-abs(frac(paving.yx*.57+.31)*2-1);
                        half3 worn=SAMPLE_TEXTURE2D(_Pavers,sampler_Patina,shifted).rgb;
                        stone=lerp(stone,worn,smoothstep(-.07,.07,weather.y+.38*(grain.g-.5)));
                        // Let moss fill the low joints first. Stray slabs remain
                        // in the grass beyond the broken edges of the street.
                        float joint=smoothstep(.025,.12,stone.g);
                        float slabs=smoothstep(.19,.36,joint*.28-erosion*.28);
                        float exposed=lerp(slabs,.9+.1*joint,road);
                        half3 turf=lerp(half3(.047,.063,.019),half3(.205,.124,.037),
                            smoothstep(-.22,.24,weather.y+grain.r-.5));
                        baseCol=lerp(lerp(baseCol,turf,.65),stone*half3(1.42,1.19,1),exposed);
                        grain.r*=.15+.85*exposed*joint;
                        if(_TitanExcavation>.5)
                        {
                            // Only fade a foreground bank above the player's footing in Titan Hunt.
                            if(_TitanSight.w>.5 && p.y>_TitanSight.y-.94){
                                float3 ray=_TitanSight.xyz-_WorldSpaceCameraPos;
                                float along=dot(p-_WorldSpaceCameraPos,ray)/max(.001,dot(ray,ray));
                                if(along>0 && along<.985){
                                    float r=length(p-(_WorldSpaceCameraPos+ray*along));
                                    float fade=smoothstep(1.07,1.72,r/max(.68,along));
                                    clip(fade-.001-frac(52.982*frac(dot(i.clipPos.xy,float2(.06711,.00584)))));
                                }
                            }
                            float3 cut=SAMPLE_TEXTURE2D(_TitanCut,sampler_TitanCut,p.xz/144.375+.5).rgb;
                            float damage=smoothstep(.18,.39,cut.r+.15*(pits.g-.5));
                            float2 radial=cut.gb*2-1+float2(.0001,0);
                            float angle=atan2(radial.y,radial.x);
                            float fracture=angle*9+cut.r*7+(grain.g-.5)*2.4+(pits.b-.5)*.7;
                            float seam=abs(sin(fracture));
                            float aa=clamp(fwidth(seam),.025,.35);
                            float crack=(1-smoothstep(.045,.1+aa,seam))*smoothstep(.04,.32,cut.r);
                            half3 soil=lerp(half3(.017,.009,.008),half3(.163,.079,.036),
                                saturate(.48+(grain.b-.5)*2.8+(pits.r-.5)*2.5));
                            baseCol=lerp(baseCol,soil,damage)*(1-.84*crack);
                            baseCol+=half3(.15,.054,.009)*crack*damage*saturate(4*(pits.g-.51));
                            grain.r*=1-.88*damage;
                        }
                    }
                    float3 bump=LinearToSRGB(SAMPLE_TEXTURE2D(_Relief,sampler_Patina,i.uv).rgb)*2-1;
                    float3 U=normalize(ddx(p)*ddy(i.uv.y)-ddy(p)*ddx(i.uv.y));
                    float3 B=normalize(ddy(p)*ddx(i.uv.x)-ddx(p)*ddy(i.uv.x));
                    float hand=sign(ddx(i.uv.x)*ddy(i.uv.y)-ddy(i.uv.x)*ddx(i.uv.y));
                    N=normalize(N+.62*hand*(U*bump.x+B*bump.y));
                    float2 da=p.xz-_Actor.xz, db=p.xz-_Target.xz;
                    baseCol*=1-.52*exp(-dot(da,da)*2.2)*saturate(1-_Actor.y);
                    baseCol*=1-.67*exp(-dot(db,db)*1.43);
                }
                if(_Kind>4.5 && _Kind<6.5)
                {
                    float fade=coverFade(p,_Actor.xyz+float3(0,1,0));
                    if(_Hunt>.5) clip(min(distance(p,_WorldSpaceCameraPos)-5.7,fade-.78));
                    else clip(fade-frac(52.982*frac(dot(i.clipPos.xy,float2(.06711,.00584)))));
                }
                if(_Kind>5.5 && _Kind<6.5)
                    return half4(half3(4.4,1.42,.27)*(1+.12*sin(_Time.y*5.7+p.x)),1);
                half wear=saturate(.52+(grain.g-.5)*2+(pits.r-.5)*.85);
                half3 c=baseCol*lerp(.54,1.36,wear)*(1-.24*grain.a);
                c=lerp(c,half3(.055,.107,.093),smoothstep(.62,.85,grain.b)*.45);
                half spec=.025;
                if(_Kind>.5 && _Kind<1.5)
                {
                    half swell=Salt(p.xz*.079+_Time.y*float2(.013,.027)).g;
                    half foam=Salt(p.zx*.14+float2(.018,-.021)*_Time.y).b;
                    float rim=length(p.xz)-22;
                    float wash=1-smoothstep(.12,1.75,rim+1.8*(swell-.51));
                    c=lerp(half3(.009,.042,.057),half3(.04,.24,.22),saturate(swell+.4*foam-.22));
                    c+=half3(.52,.73,.7)*saturate(wash+smoothstep(.71,.85,foam*.65+swell*.35));
                    N=normalize(float3((foam-.5)*.65,1,(swell-.5)*.63));
                    spec=.38;
                }
                if(_Kind>1.5 && _Kind<2.5)
                {
                    half scrape=Salt(tile*float2(1.8,.14)).b;
                    c+=smoothstep(.56,.79,scrape)*half3(.33,.29,.21);
                    c=lerp(c,half3(.165,.054,.023),smoothstep(.57,.83,grain.g)*.83);
                    c+=pow(saturate(1-dot(N,V)),3)*half3(.24,.35,.39);
                    spec=.92;
                }
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 sc=ComputeScreenPos(TransformWorldToHClip(p));
                #else
                    float4 sc=TransformWorldToShadowCoord(p);
                #endif
                Light key=GetMainLight(sc);
                half facing=saturate(dot(N,key.direction));
                half shadow=key.shadowAttenuation;
                half3 ambient=lerp(half3(.083,.097,.133),half3(.31,.425,.60),saturate(N.y*.6+.4));
                if(_Hunt>.5){
                    AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clipPos));
                    shadow*=ao.directAmbientOcclusion;
                    ambient*=ao.indirectAmbientOcclusion;
                }
                half shine=pow(saturate(dot(N,normalize(V+key.direction))),48);
                half3 lit=c*ambient+key.color*shadow*(c*(.12+.66*facing)+spec*shine*wear);
                if(_Hunt>.5 && _Kind>3.5 && _Kind<4.5)
                {
                    half glint=pow(saturate(dot(N,normalize(V+key.direction))),13);
                    lit+=half3(1,.43,.12)*shadow*glint*(.08+.62*wear)*saturate(grain.r*2);
                }
                float3 ember=_Fire.xyz-p;
                lit+=half3(1,.23,.045)*_Fire.w*saturate(dot(N,ember))*.38/(.18+dot(ember,ember)*2);
                if(_Kind>3.5 && _Kind<6.5)
                {
                    lit+=lantern(p,N,_Lamp.xyz)*(c+.033);
                    if(_Kind<4.5) lit*=lerp(.77,1.04,smoothstep(.2,.68,Salt(p.xz*.046+_Time.y*.0015).g));
                }
                half3 distant=horizon(p,lit,key.direction);
                // Fortress walls and rock skirts share the same warm haze
                // as the ward above the harbour during the Titan descent.
                if(_Hunt>.5 && (_Kind<=3.5 || _Kind>=4.5)){
                    float aerial=smoothstep(9,48,_WorldSpaceCameraPos.y);
                    half3 limestone=lit*half3(1.12,.9,.74)+half3(.026,.014,.011);
                    distant=lerp(distant,lerp(limestone,half3(.31,.185,.159),.47),aerial);
                }
                if(_Hunt>.5 && _Kind>3.5 && _Kind<4.5){
                    float altitude=smoothstep(8,66,_WorldSpaceCameraPos.y);
                    half slope=smoothstep(.25,1.4,p.y);
                    distant=lerp(distant,lit*half3(1.24,.97,.73)+half3(.028,.015,.013),slope*.88);
                    // Warm the shaded cobbles viewed from ramparts. Avoid the
                    // blue harbour horizon reading as water beneath the player.
                    float rampart=smoothstep(3,8,_WorldSpaceCameraPos.y);
                    distant=lerp(distant,lit*half3(1.25,.93,.64)+half3(.066,.031,.018),rampart*.72);
                    distant=lerp(distant,lit*half3(1.7,1.1,.71)+half3(.16,.085,.056),altitude);
                }
                return half4(distant,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
