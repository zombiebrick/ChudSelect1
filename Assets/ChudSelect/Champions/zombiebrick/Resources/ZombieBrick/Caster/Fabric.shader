Shader "ChudSelect/BrickCaster"
{
    Properties
    {
        _Face("Portrait", 2D)="white"{}
        _Knit("Beanie", 2D)="white"{}
        _Tee("Screen print", 2D)="white"{}
        _Chains("Denim print", 2D)="white"{}
        _Lace("Sneakers", 2D)="white"{}
        [HideInInspector] _Sakura("Costume", Vector)=(0,0,0,0)
        [HideInInspector] _Lids("Lids",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"

            TEXTURE2D(_Face); SAMPLER(sampler_Face);
            TEXTURE2D(_Knit); SAMPLER(sampler_Knit);
            TEXTURE2D(_Tee); SAMPLER(sampler_Tee);
            TEXTURE2D(_Chains); SAMPLER(sampler_Chains);
            TEXTURE2D(_Lace); SAMPLER(sampler_Lace);
            float4 _Lids, _Sakura;

            struct Varyings
            {
                float4 clip:SV_POSITION;
                float4 uv:TEXCOORD0;
                half4 fabric:TEXCOORD1;
                float3 positionWS:TEXCOORD2;
                half3 normalWS:TEXCOORD3;
                half fog:TEXCOORD4;
                float elevation:TEXCOORD5;
            };
            Varyings Vert(float3 p:POSITION,float3 n:NORMAL,float4 uv:TEXCOORD0,float4 fabric:TEXCOORD1)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.positionWS);
                o.uv=uv;
                o.fabric=fabric;
                o.elevation=p.y;
                o.normalWS=TransformObjectToWorldNormal(n);
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                InputData l=(InputData)0;
                l.positionWS=i.positionWS;
                l.positionCS=i.clip;
                l.normalWS=NormalizeNormalPerPixel(i.normalWS);
                l.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);
                l.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                l.shadowCoord=TransformWorldToShadowCoord(i.positionWS);
                l.shadowMask=half4(1,1,1,1);
                l.bakedGI=SampleSH(l.normalWS);
                half rim=Pow4(1-saturate(dot(l.normalWS,l.viewDirectionWS)));
                float2 uv=i.uv.xy;
                float id=floor(i.uv.z+.5);
                half3 base=i.fabric.rgb;
                float2 border=abs(uv-.5);
                float edge=max(border.x,border.y);
                float strand=uv.x*46+sin(uv.y*16+uv.x*35)*.45;
                half silk=sin(strand*6.283)*saturate(1-fwidth(strand)*2);
                half lift=.13h;
                if(id==1)
                {
                    // Registration in Face.png. Preserve the glasses and brows
                    // while rolling the upper lid down over the pupil.
                    float nearEye=step(.5,uv.x);
                    float lid=lerp(_Lids.x,_Lids.y,nearEye);
                    float2 eye=(uv-float2(lerp(.292,.686,nearEye),.797))/float2(.097,.057);
                    eye.y-=.09*eye.x*lerp(-1,1,nearEye);
                    uv.y-=.026*_Lids.z*smoothstep(.03,.126,abs(uv.x-.48))*(1-smoothstep(.13,.185,abs(uv.x-.48)))*(1-smoothstep(.02,.098,abs(uv.y-.324)));
                    half3 photo=SAMPLE_TEXTURE2D(_Face,sampler_Face,uv).rgb;
                    if(lid>0 && dot(eye,eye)<1.22)
                    {
                        float mask=(1-smoothstep(.59,1.09,length(eye)))*lid;
                        half3 eyelid=SAMPLE_TEXTURE2D_LOD(_Face,sampler_Face,float2(uv.x,.725),1).rgb;
                        float lash=1-smoothstep(.055,.155,abs(eye.y-.24+.44*eye.x*eye.x));
                        photo=lerp(photo,lerp(eyelid,half3(.032,.01,.006),lash),mask);
                    }
                    base=lerp(base,photo,smoothstep(.0,1.,i.uv.w));
                    lift=.28h;
                }
                else if(id==2)
                {
                    base=lerp(base,SAMPLE_TEXTURE2D(_Knit,sampler_Knit,uv).rgb,saturate(i.uv.w));
                    lift=.2h;
                }
                else if(id==3)
                {
                    base*=1+.17*silk+.32*rim;
                    lift=.19h;
                }
                else if(id==4)
                {
                    half value=Luminance(SAMPLE_TEXTURE2D(_Tee,sampler_Tee,float2(1-uv.x,uv.y)).rgb);
                    base=lerp(half3(.01,.009,.017),base,max(saturate((value-.06)/.21),saturate((edge-.35)/.148)));
                }
                else if(id==5 || id==6)
                {
                    half value=id==5?Luminance(SAMPLE_TEXTURE2D(_Chains,sampler_Chains,uv).rgb):
                        Luminance(SAMPLE_TEXTURE2D(_Lace,sampler_Lace,uv).rgb);
                    half3 printInk=id==5?half3(.4,.45,.56):half3(.83,.81,.76);
                    base=lerp(base,printInk,saturate((value-.035)/.385)*saturate((.498-edge)/.048));
                }
                else if(id==7)lift=.18h;
                // Sweep the dyed hem upwards. Preserve face, hair and bare skin.
                half3 glow=0;
                if(_Sakura.x>0 && id!=1 && id!=3 && id!=7)
                {
                    half ink=saturate(Luminance(base));
                    half tone=saturate((ink-.025h)*1.4h);
                    half3 dark=i.fabric.r>.24h?half3(.15,.005,.055):half3(.52,.014,.19);
                    half3 light=i.fabric.r>.24h?half3(1,.21,.49):half3(1,.68,.89);
                    half3 pink=lerp(dark,light,sqrt(tone));
                    float sweep=_Sakura.y-i.elevation;
                    half dye=_Sakura.x*smoothstep(-.07,.07,sweep);
                    base=lerp(base,pink,dye);
                    glow=dye*(pink*.24h+half3(1,.28,.7)*rim*(.74h+1.7h*_Sakura.z));
                    glow+=_Sakura.x*half3(2.4,1.3,1.95)*saturate(1-abs(sweep)*9);
                }
                SurfaceData s=(SurfaceData)0;
                s.albedo=base;
                s.smoothness=1-i.fabric.w;
                s.occlusion=1;
                s.alpha=1;
                s.emission=glow+base*lift+TitanBounce(l.positionWS,rim);
                return half4(MixFog(UniversalFragmentPBR(l,s).rgb,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex HeroNormalsVertex
            #pragma fragment HeroNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
