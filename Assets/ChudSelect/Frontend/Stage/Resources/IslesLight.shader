Shader "ChudSelect/Sunspire"
{
    Properties
    {
        _Autumn ("Autumn", 2D) = "white" {}
        _Fir ("Fir", 2D) = "white" {}
        _Patina ("Patina", 2D) = "gray" {}
        _Relief ("Relief", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            sampler2D _Autumn, _Fir, _Patina, _Relief;
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float k:TEXCOORD1; float2 uv:TEXCOORD2; };
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float skyNoise(float2 p)
            {
                float2 g=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(g),hash(g+float2(1,0)),f.x),lerp(hash(g+float2(0,1)),hash(g+1),f.x),f.y);
            }
            float fbm(float2 p)
            {
                const float2x2 turn=float2x2(1.8,1.12,-1.12,1.8);
                float f=skyNoise(p)*.55;
                p=mul(turn,p)+12;
                f+=skyNoise(p)*.26;
                p=mul(turn,p)+13;
                f+=skyNoise(p)*.13;
                return f+.06*skyNoise(mul(turn,p));
            }
            V Vert(float3 p:POSITION,float3 uv:TEXCOORD0)
            {
                V o;
                float t=_Time.y;
                o.k=uv.x;
                o.uv=uv.yz;
                if(uv.x>19.5)
                    p.x+=uv.z*.066*sin(t*1.9+p.x*.85+p.z*2);
                if(abs(uv.x-19)>.1)
                {
                    if(abs(uv.x-5)<.1)
                    {
                        p.z+=.115*sin(p.x*5+p.y*2+t*6);
                        p.y+=.075*sin(p.x*5+t*5);
                    }
                    if(uv.x>10.5 && uv.x<13.5) p.x+=.032*sin(p.z*3+t*2.1+p.y*2.4);
                    if(abs(uv.x-18)<.1)
                    {
                        p.y+=.58*sin(1.35*t+p.z*.51)+.13*cos(p.x*9.52+t*8);
                        p.x+=sin(t*.25+p.z*.012)*8;
                        p.z+=cos(t*.25)*5;
                    }
                    if(abs(uv.x-15)<.1) p.z+=.035*sin(12*p.x+p.y*4+5*t);
                    if(abs(uv.x-16)<.1) p.y+=.051*cos(17*p.x+t*7);
                    float seed=p.z>37?.18*p.x:(p.x>0?0:2.9);
                    p.y+=.16*sin(t*.57+seed);
                }
                o.pos=TransformObjectToHClip(p);
                o.p=p;
                return o;
            }

            float3 cloudBank(float3 bg,float2 p,float y,float scale,float drift,float3 shade,float3 sun)
            {
                // Overlapping cloud tops with wind-sheared edges and light on their shoulders.
                float2 pt=(p-float2(drift,y))*scale;
                float2 n=pt*float2(3.4,3.7);
                float turbulence=fbm(n);
                float surface=pt.y-.53*skyNoise(float2(pt.x*1.85,4.7))-.21*skyNoise(float2(pt.x*4,4.8));
                float dist=surface-.33*turbulence;
                float fluff=smoothstep(-.86,.3,dist+.53*turbulence-.23);
                float3 shadeMix=lerp(shade,sun,fluff)+.18*sun*exp(-15*abs(dist));
                return lerp(bg,shadeMix,1-smoothstep(-.036,.051,dist));
            }

            float3 heavens(float3 p)
            {
                float2 ray=(p.xy-float2(0,3))/(p.z+8);
                float t=_Time.y;
                float2 solar=float2(-.248,.174);
                float2 d=ray-solar;
                float a=length(d);
                float3 azure=lerp(float3(.74,.414,.257),float3(.036,.104,.241),smoothstep(-.07,.4,ray.y));
                float2 sky=ray*float2(4.1,9)+float2(t*.009,3.86);
                float layer=fbm(sky+fbm(sky*1.7)*.57);
                float edge=fbm(sky+float2(0,.093)+fbm(sky*1.7)*.57);
                float3 broken=lerp(float3(.127,.126,.2),float3(.95,.552,.329),saturate(.62+(edge-layer)*8-layer*.7));
                azure=lerp(azure,broken,smoothstep(.41,.64,layer));
                float3 sun=float3(1,.48,.158);
                azure+=sun*(.014/(.002+a*a)+.37*exp(-a*4));
                azure+=float3(6,4,2)*(1-smoothstep(.017,.019,a));
                float shaft=fbm(float2(atan2(d.y,d.x)*13,2+t*.052));
                azure+=sun*shaft*shaft*exp(-a*3)*.95;
                float3 fire=float3(1.39,.826,.479);
                float3 field=cloudBank(azure,ray,-.147,4.7,t*.002,float3(.251,.25,.344),fire);
                field=cloudBank(field,ray,-.286,4.1,t*.005+7,float3(.123,.153,.249),fire);
                field=cloudBank(field,ray,-.491,3.1,t*.011+2,float3(.061,.083,.176),float3(.703,.506,.454));
                return field;
            }

            half4 Frag(V i):SV_Target
            {
                float3 p=i.p;
                int k=(int)round(i.k);
                if(k==19) return half4(heavens(p),1);
                float3 n=normalize(cross(ddy(p),ddx(p)));
                float3 eye=GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(p));
                if(dot(n,eye)<0)n=-n;
                float t=_Time.y;
                float2 st=float2(p.x+p.z*.71,p.y);
                float2 projected=abs(n.y)>.67?p.xz:float2(abs(n.x)>abs(n.z)?p.z:p.x,p.y);
                float4 wear=tex2D(_Patina,projected*.203);
                float brush=fbm(st*2.27)*.62+wear.r*.38;
                if(k==10 || k==11 || k==0 || k==1 || k==9)
                {
                    float2 bump=tex2D(_Relief,projected*.094).rg-.5;
                    n=normalize(n+float3(bump.x,bump.y,bump.x*.49)*(k==10?1.48:.45));
                }
                float3 sunDir=normalize(float3(-.82,.49,.71));
                float light=saturate(dot(n,sunDir));
                float rim=pow(1-saturate(dot(n,eye)),3);
                float3 fill=lerp(float3(.078,.064,.11),float3(.293,.329,.474),saturate(.53+.45*n.y));
                float3 lit=fill+float3(1.78,.854,.343)*(light+.156*rim);
                float3 col=float3(.737,.574,.45);
                if(k==1) col=float3(.955,.878,.683);
                if(k==2) col=float3(.98,.52,.085);
                if(k==3) col=float3(.046,.032,.061);
                if(k==5) col=float3(.774,.016,.027);
                if(k==8) col=float3(.176,.137,.243);
                if(k==9 || k==17)
                {
                    col=k==9?float3(.037,.128,.294):float3(.61,.085,.034);
                    col*=.58+.58*frac(p.y*4);
                }
                if(k==0 || k==1)
                {
                    float2 block=projected*float2(2.9,6.8);
                    block.x+=floor(block.y)*.5;
                    float2 gap=abs(frac(block)-.5);
                    col*=(.44+.56*hash(floor(block))+.37*wear.g)*(1-.57*smoothstep(.408,.49,max(gap.y,gap.x)));
                    col*=1-.45*saturate(wear.a+brush-.6);
                }
                if(k==10)
                {
                    float strata=frac(p.y*1.51+brush*.57);
                    col=lerp(float3(.039,.039,.072),float3(.37,.215,.14),brush)*(.43+.67*strata+.3*wear.b);
                    col=lerp(col,float3(.149,.162,.042),smoothstep(.4,.93,n.y+brush*.68));
                }
                if(k==11)
                {
                    col=lerp(float3(.055,.076,.025),float3(.348,.252,.083),brush);
                    lit=float3(.62,.53,.43)*(.38+wear.g+.64*brush);
                }
                if(k==15 || k==16)
                    clip(smoothstep(-9,-4,p.y+brush*1.65)-hash(floor(i.pos.xy))-.001);
                if(k==12) col=float3(.023,.157,.118);
                if(k==13) col=lerp(float3(.67,.095,.019),float3(1.02,.58,.09),brush);
                if(k==18) col=float3(.023,.04,.094);
                col*=lit*(.79+.37*brush);
                col+=float3(1,.55,.22)*rim*light*.247;
                if(k>=20)
                {
                    float4 leaves=k==20?tex2D(_Autumn,i.uv):tex2D(_Fir,i.uv);
                    clip(leaves.a-.13);
                    float lightLeaf=(.22+leaves.r*1.65)*(.48+.72*i.uv.y);
                    col=lerp(float3(.188,.028,.008),float3(1.62,.546,.062),saturate(.28+.73*brush+.21*n.y));
                    if(k==21)col=lerp(float3(.019,.049,.053),float3(.25,.236,.073),brush);
                    col*=lightLeaf*(.55+.84*light);
                }
                if(k==2) col+=float3(.37,.143,.029);
                if(k==4) col=float3(2.6,.869,.157);
                if(k==14) col=float3(.119,.648,.718);
                if(k==15)
                {
                    float2 uv=float2(p.x*9,(p.y+t*5.31)*.79);
                    float flow=skyNoise(uv)+skyNoise(uv*float2(3.41,1.35))*.32;
                    flow+=.22*sin(1.22*p.y+6*t+4*p.x)*sin(12*p.x+t*1.73);
                    col=lerp(float3(.057,.193,.24),float3(.85,.859,.799),smoothstep(.26,1.07,flow));
                    col+=float3(.49,.334,.203)*smoothstep(-2,1,p.y);
                }
                if(k==16) col=float3(1.18,1.393,1.535);
                float mist=(1-smoothstep(-12,-2,p.y+brush*1.31));
                float dist=smoothstep(6,71,p.z);
                float3 air=lerp(float3(.348,.289,.315),float3(.625,.465,.409),mist);
                col=lerp(col,air,saturate(mist*.95+dist*.81));
                float2 ray=(p.xy-float2(0,3))/(p.z+10.3)-float2(-.248,.174);
                col+=float3(1,.409,.127)*.005/(.009+dot(ray,ray));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
