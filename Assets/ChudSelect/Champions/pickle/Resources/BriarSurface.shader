Shader "ChudSelect/Briar"
{
    Properties {
        _MainTex ("Face", 2D)="white" {}
        _Grain ("Rind", 3D)="" {}
        _Portrait ("Portrait", Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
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
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE3D(_Grain);
            SAMPLER(sampler_Grain);
            half grain(float3 p){ return SAMPLE_TEXTURE3D(_Grain,sampler_Grain,p).r-.5h; }
            float _Portrait;
            float4 _Expression,_Look,_Sap,_SapOrigin;
            float2 ExpressionUV(float2 uv)
            {
                float x=uv.x-.47;
                float spin=abs(x)-.251;
                float upper=1-smoothstep(.1,.24,abs(spin));
                float brow=upper*(1-smoothstep(.042,.139,abs(uv.y-.85)));
                float lid=upper*(1-smoothstep(.019,.086,abs(uv.y-.726)));
                float2 q=uv;
                q.y+=brow*(_Expression.x*(.045-.32*spin)+.017*sin(_Look.w*2.4+x*7));
                q.x-=lid*.026*_Look.y;
                q.y+=lid*((uv.y-.726)*(_Look.x*8+.91*_Expression.x)+_Look.z*.017);
                float cheek=(1-smoothstep(.02,.18,abs(spin)))*(1-smoothstep(.02,.18,abs(uv.y-.415)));
                q.y-=cheek*(_Expression.w*.06+_Expression.z*.042);
                q.x-=cheek*.013*sign(x)*_Expression.w;
                float lip=1-smoothstep(.115,.184,abs(x));
                float lipCentre=.212-.028*x+_Expression.z*x*x*1.85;
                float h=uv.y-lipCentre;
                float mask=lip*(1-smoothstep(.01,.17,abs(h)));
                float split=smoothstep(-.003,.003,h);
                q.y+=mask*(.21-lipCentre+lerp(-.057,.05,split)*(1-_Expression.y));
                q.x-=mask*x*.13*_Expression.z;
                // Stretch the photographed lips around the emerging runners.
                // Leave the upper lip close to the nose and drop the lower jaw.
                float open=smoothstep(.13,.98,_Sap.z);
                float mouth=1-smoothstep(.125,.218,abs(x));
                float jaw=mouth*(1-smoothstep(.074,.21,abs(uv.y-.203)));
                q.y=lerp(q.y,.211+(uv.y-.192)*.48,open*jaw);
                q.x=lerp(q.x,.47+x*.92,open*jaw);
                return saturate(q);
            }
            struct Input { float2 sword:TEXCOORD2; float3 rest:TEXCOORD1; float3 p:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float sword:TEXCOORD4; float3 rest:TEXCOORD3; float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half3 c:COLOR; float2 uv:TEXCOORD2; };
            Output vert(Input v)
            {
                Output o;
                o.sword=v.sword.x;o.rest=v.rest;
                float flex=saturate(v.uv.x-6);
                float pulse=sin(_Time.y*4.3+dot(v.rest,float3(7.7,4.3,3.5)));
                v.p+=v.n*(flex*flex*pulse*.018);
                o.w=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c.rgb;
                o.uv=v.uv;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half3 n=normalize(i.n);
                Light l=HeroMainLight(i.w);
                half3 view=GetWorldSpaceNormalizeViewDir(i.w);
                if(dot(n,view)<0)n=-n;
                float2 uv=_Portrait>.5?ExpressionUV(i.uv):i.uv;
                float3 p=i.rest;
                // The UV island stops on a jagged triangle boundary. Both
                // submeshes use the same bind-space skin at the temples and scalp.
                half head=smoothstep(1.615,1.715,p.y)*(1-smoothstep(.174,.222,abs(p.x)));
                half3 scalp=lerp(half3(.106,.175,.039),half3(.057,.107,.024),smoothstep(1.94,2.098,p.y));
                half3 base=lerp(i.c,scalp,head);
                half portraitWeight=0;
                if(_Portrait>.5)
                {
                    float2 border=min(i.uv,1-i.uv);
                    portraitWeight=smoothstep(.018,.153,min(border.x,border.y))
                        *smoothstep(.135,.202,p.z)*smoothstep(1.699,1.742,p.y)
                        *(1-smoothstep(1.958,2.004,p.y))*(1-smoothstep(.119,.154,abs(p.x)));
                    half3 photo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                    base=lerp(base,i.c*photo*half3(1.23,1.21,1.12),portraitWeight);
                }
                half crown=smoothstep(2.01,2.18,p.y);
                half patches=grain(p*.22);
                half fibres=grain(p*float3(1.26,.12,1.26)+.044*patches);
                half pores=grain(p*1.65);
                half textureWeight=lerp(1,.42,head)-.18*portraitWeight;
                half wear=(patches*.69+lerp(fibres,pores,crown)*.84+pores*.30)*textureWeight;
                half3 rind=base*clamp(1+wear,.38,1.85);
                half ring=abs(frac(p.y*5+p.x*2+patches*.75+fibres*.12)-.5);
                half furrow=1-smoothstep(.012,.052,ring);
                half moss=smoothstep(.18,.38,patches+.27*pores+.08*n.y);
                rind*=1-(1-head)*(.2*furrow+.16*smoothstep(.13,.32,-fibres));
                rind=lerp(rind,half3(.086,.164,.034)*(1+pores),moss*.59*(1-head));
                rind*=lerp(half3(.67,.82,.94),half3(1.18,1.03,.83),saturate(.48+wear));
                half ndl=saturate(.34+.66*dot(l.direction,n));
                AmbientOcclusionFactor ao=HeroOcclusion(i.p);
                half3 diffuse=max(SampleSH(n),half3(.19,.24,.27))*ao.indirectAmbientOcclusion
                    +l.color*ndl*l.shadowAttenuation*ao.directAmbientOcclusion;
                half fresnel=1-saturate(dot(view,n));
                half rim=fresnel*fresnel*saturate(.36+.64*n.y);
                half sky=saturate(dot(n,normalize(half3(-.45,.76,-.48))));
                half3 ambient=half3(.27,.36,.39)*sky*ao.indirectAmbientOcclusion;
                half3 highlight=half3(.16,.20,.17)*rim*(.58+.5*pores);
                float2 eye=float2(abs(uv.x-.47)-.251,uv.y-.727);
                float2 aperture=eye*float2(23,39);
                half glint=saturate(1-dot(aperture,aperture))*portraitWeight;
                half3 iris=half3(.55,.83,.38)*glint*glint*.32*(1-_Look.x);
                if(_Portrait>.5 && _Sap.z>0)
                {
                    // Native 512px portrait: iris centres (112,140), (369,140).
                    // The canthi fall slightly below the bright central ridge.
                    float2 socket=eye*float2(9.7,37);
                    socket.y+=.32*socket.x*socket.x;
                    float radius=dot(socket,socket);
                    float apertureMask=1-smoothstep(.64,1.12,radius);
                    float pupil=exp2(-dot(eye*float2(37,47),eye*float2(37,47)));
                    float halo=exp2(-.21*radius);
                    iris+=_Sap.z*portraitWeight*(half3(.12,1.05,.17)*halo+
                        half3(.38,3.7,.41)*apertureMask+half3(3.3,4.2,1.66)*pupil);
                    float2 lip=(i.uv-float2(.47,.192))*float2(6.96,12.2);
                    lip.y-=.24*lip.x*lip.x;
                    float inside=1-smoothstep(.66,1,dot(lip,lip));
                    float interior=inside*portraitWeight*smoothstep(.25,.95,_Sap.z);
                    rind=lerp(rind,half3(.016,.005,.003),interior);
                    highlight*=1-interior;
                }
                half3 sap=0;
                if(i.sword<.5 && _Sap.x>0)
                {
                    float3 delta=_SapOrigin.xyz-i.w;
                    float power=_Sap.x*(.12+.88*saturate(dot(n,SafeNormalize(delta))))/(1+6*dot(delta,delta));
                    diffuse+=lerp(half3(5.5,1.23,.22),half3(1.55,2.12,.43),_Sap.y)*power;
                }
                if(i.sword>.5 && _Sap.x>0)
                {
                    half wave=frac(.44*p.z-_Time.y*.84+.07*patches);
                    half thread=1-smoothstep(.003,.053,abs(fibres+.13*patches));
                    half flare=pow(saturate(1-abs(wave-.5)*2),6);
                    sap=lerp(half3(3.8,.79,.10),half3(1.32,2.48,.55),_Sap.y)
                        *_Sap.x*smoothstep(.21,.68,p.z)*(.14+fresnel*fresnel*.67+thread*.68+flare*.62);
                }
                if(i.uv.x>2.9 && i.uv.x<4.3)return half4(half3(1.85,.91,.19)*i.uv.y,1);
                if(abs(i.uv.x-4.75)<.01)
                {
                    half ridges=sin(44*p.x+27*p.z+4*patches+3*fibres);
                    half3 bark=i.c*(diffuse+ambient)*(.88+.17*ridges+.24*pores+.22*patches);
                    half pulse=1.25+.85*pow(saturate(sin(7*_Time.y)),6);
                    return half4(TitanBounce(i.w,fresnel*fresnel)+sap+bark+highlight+i.uv.y*half3(.48,1,.075)*pulse,1);
                }
                if(abs(i.uv.x-5.7)<.01)
                {
                    float2 yarn=p.xy*float2(255,191);
                    half weave=sin(yarn.x)*cos(yarn.y)*saturate(1-fwidth(yarn.x));
                    return half4(TitanBounce(i.w,fresnel*fresnel)+i.c*(diffuse+ambient)*(.94+.18*patches+.12*weave+.14*pores)+highlight*.29,1);
                }
                if(i.uv.x>=5.9)
                {
                    half blade=saturate(i.uv.x-6);
                    half across=i.uv.y;
                    half rib=1-smoothstep(.008,.064,across);
                    float fork=6*blade-across*(1.68-.48*blade)+.1*pores;
                    half veins=(1-smoothstep(.012,.078,abs(frac(fork)-.5)))*(1-across);
                    half3 green=lerp(base,rind,.51)*lerp(half3(.52,.69,.58),half3(1.16,1.22,.84),blade);
                    green*=lerp(.82,1.24,smoothstep(-.19,.22,patches+.22*pores));
                    green+=half3(.105,.127,.027)*(rib+.66*veins+.58*smoothstep(.88,1,across));
                    green=lerp(green,half3(.24,.132,.022),.42*smoothstep(.74,1,blade+.17*pores));
                    half3 light=diffuse+ambient+half3(.06,.19,.05)*saturate(-dot(l.direction,n));
                    return half4(TitanBounce(i.w,fresnel*fresnel)+green*light+highlight*.54,1);
                }
                if(i.uv.x>1.9)
                {
                    half metal=saturate(i.uv.y);
                    half3 h=SafeNormalize(view+l.direction);
                    half burnish=pow(saturate(dot(n,h)),24);
                    half scuff=saturate((fibres+pores-.29)*5);
                    half3 edge=half3(.56,.66,.76)*(.018+rim*.42+scuff*.068);
                    half3 glintColor=lerp(half3(.67,.83,.95),half3(1,.71,.39),saturate((base.r-base.b)*6));
                    half3 patina=lerp(base,base*half3(.42,.69,.58),moss*.84);
                    // The branch channels have low gloss and a warm vertex tint.
                    half bark=(1-smoothstep(.12,.39,metal))*saturate((base.r-base.b)*39);
                    half splits=smoothstep(.06,.23,-fibres-.27*pores);
                    patina*=1-bark*(.46*splits+.19*furrow);
                    patina+=bark*half3(.042,.036,.011)*smoothstep(.12,.33,fibres+patches*.53);
                    return half4(TitanBounce(i.w,fresnel*fresnel)+sap+patina*(diffuse+ambient)*(.89+.39*pores+.25*patches)+metal*(glintColor*burnish*.42+edge),1);
                }
                return half4(TitanBounce(i.w,fresnel*fresnel)+sap+rind*(diffuse+ambient+.24*portraitWeight)+highlight+iris,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex depthLeaf
            #pragma fragment HeroNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
            HeroNormalOutput depthLeaf(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float3 rest:TEXCOORD1)
            {
                float flex=saturate(uv.x-6);
                p+=n*(flex*flex*sin(_Time.y*4.3+dot(rest,float3(7.7,4.3,3.5)))*.018);
                return HeroNormalsVertex(p,n);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}



