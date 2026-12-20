Shader "ChudSelect/Hall of Five"
{
    Properties { _Mirror("Marble",2D)="black"{} }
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
            TEXTURE2D(_Mirror); SAMPLER(sampler_Mirror);
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float k:TEXCOORD1; };
            float hash(float2 p)
            {
                float3 x=frac(p.xyx*float3(.1031,.1030,.0973));
                x+=dot(x,x.yzx+33.33);
                return frac((x.x+x.y)*x.z);
            }
            float grain(float2 p)
            {
                float2 q=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
            }
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                if(abs(uv.x-5)<.1 || abs(uv.x-2)<.1 && abs(abs(p.x)-4.34)<.93 && p.y>1.5)
                    p.z+=.061*sin(_Time.y*1.9+p.x*3+p.y*1.8)*saturate(1-p.y*.12);
                o.pos=TransformObjectToHClip(p);
                o.p=p;
                o.k=uv.x;
                return o;
            }
            // Cross fleury on the velvet standards, echoed in the apse.
            float crossFleury(float2 p)
            {
                p.y-=.12;
                float x=abs(p.x), y=abs(p.y);
                float bar=max(x-.397,y-.055);
                float stem=max(x-.053,abs(p.y+.142)-.667);
                float buds=min(abs(x-.358)+y,min(abs(p.y-.454),abs(p.y+.735))+x)-.122;
                float jewel=x+y-.181;
                return min(min(stem,bar),min(buds,jewel));
            }
            float3 lattice(float3 p)
            {
                bool rose=abs(p.z-18.54)<.01;
                float2 uv=rose?p.xy-float2(0,10.8):float2(p.x+p.z,p.y);
                float radius=length(uv);
                float angle=atan2(uv.y,uv.x);
                if(rose) uv=float2(radius*3.2,angle*6.3661977);
                else uv=float2(uv.x+uv.y*.49,uv.x-uv.y*.49)*2.3;
                float2 cell=abs(frac(uv)-.5);
                float a=hash(floor(uv));
                float lead=smoothstep(.42,.5,max(cell.x,cell.y));
                float3 cold=lerp(float3(.025,.019,.126),float3(.39,.69,1.31),a*a);
                float3 warm=float3(2.9,1.07,.16)*(.27+a);
                float3 col=lerp(cold,warm,(rose && (radius<.84 || abs(radius-3.35)<.2) || a>.958)?1:0);
                if(rose) { col+=float3(1.94,1.15,.57)*exp(-radius*.77); col=lerp(col,float3(4.5,2.9,.8),1-smoothstep(0,.01,crossFleury(float2(p.x,p.y-10.8)))); }
                return col*(1-lead*.86)*(rose?1.36:.65);
            }
            float3 marble(float3 p,float2 uv)
            {
                float2 xz=p.xz;
                float tile=hash(floor(xz));
                float2 d=abs(frac(xz)-.5);
                float seam=smoothstep(.475,.495,max(d.x,d.y));
                float vein=grain(xz*5+grain(xz*2));
                float2 sampleUV=float2(uv.x,1-uv.y)+float2(.003*tile,.023*vein-.01);
                float3 reflection=0;
                [unroll] for(int i=-2;i<=2;i++)
                    reflection+=SAMPLE_TEXTURE2D(_Mirror,sampler_Mirror,sampleUV+float2(i*.001,i*.008)).rgb*.2;
                float band=abs(p.x);
                float inlay=(1-smoothstep(.009,.019,min(abs(band-1.99),abs(band-1.88))));
                float3 base=float3(.011,.028,.043)*(.46+vein+tile*.38)+float3(.54,.239,.039)*inlay;
                float runner=1-smoothstep(1.52,1.54,band);
                float3 velvet=float3(.117,.009,.015)*(.72+vein*.45);
                velvet+=float3(.68,.36,.094)*(1-smoothstep(.01,.017,min(abs(band-1.39),abs(band-1.32))));
                float knot=abs(abs(frac(p.z*2)-.5)+abs(band-1.17)*3-.38);
                velvet+=float3(.35,.18,.062)*(1-smoothstep(.02,.07,knot));
                return lerp((base+min(reflection,3)*(.2+tile*.21))*(1-.55*seam),velvet+.049*reflection,runner);
            }
            half4 Frag(V i):SV_Target
            {
                float3 p=i.p;
                float3 N=normalize(cross(ddy(p),ddx(p)));
                float3 eye=GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(p));
                if(dot(N,eye)<0) N=-N;
                float2 screen=GetNormalizedScreenSpaceUV(i.pos);
                float2 uv=float2(p.x+p.z,p.y+.39*p.z);
                float patina=grain(uv*13)*.21+grain(uv*2)*.33+grain(uv*47)*.13+.61;
                float3 window=normalize(float3(-p.x,10.8-p.y,18.54-p.z));
                float back=saturate(.19+dot(window,N));
                float side=saturate(dot(N,normalize(float3(sign(p.x),.66,.43))));
                float edge=pow(1-saturate(dot(N,eye)),2);
                float3 light=float3(.066,.058,.093)+float3(.329,.328,.485)*(back+.65*side+.43*edge);
                float2 lamp=float2(abs(p.x)-2.84,frac((p.z+1.5)*.2)*5-2.5);
                float flame=.94+.12*sin(_Time.y*8+p.z)+.08*sin(_Time.y*13+p.x);
                float warm=1.3/(.21+dot(lamp,lamp)+(p.y-2)*(p.y-2));
                warm+=1.11/(.22+lamp.x*lamp.x+p.y*p.y);
                light+=float3(1,.33,.077)*min(warm,2.3)*flame*(.44+.45*abs(N.x));
                int k=(int)round(i.k);
                float3 col=float3(.093,.156,.178);
                if(k==1) col=float3(.26,.34,.34);
                if(k==2)
                {
                    // Remove the former metal star plate from the banner, retaining its border.
                    if(abs(abs(p.x)-4.34)<.644 && abs(p.y-5.51)<.89 && min(abs(p.z-4.7),abs(p.z-14.7))<.47) discard;
                    col=float3(.71,.373,.118);
                    light+=.12+pow(saturate(dot(N,normalize(eye+float3(-.5,.7,-.48)))),23)*2;
                }
                if(k==3) col=float3(.019,.036,.05);
                if(k==5)
                {
                    float2 st=float2(abs(p.x)-4.34,p.y-5.52);
                    float d=crossFleury(st*float2(.83,.62));
                    float circle=abs(length(st-float2(0,.195))-.52);
                    float braid=abs(abs(st.x)-.686+.018*cos(st.y*33));
                    float thread=min(abs(d-.047),min(circle,braid));
                    float gilding=max(1-smoothstep(.008,.019,thread),1-smoothstep(-.006,.006,d));
                    col=lerp(float3(.48,.008,.021),float3(1,.63,.166),gilding);
                    light+=gilding*.58;
                    light+=float3(.25,.03,.02);
                }
                if(k==6) col=float3(1,.76,.49);
                col*=light*patina*.83;
                if(k==4) col=lattice(p);
                if(k==7) col=float3(12,3.2,.54)*flame*(.72+.28*sin(p.y*13+p.x+_Time.y*5));
                if(k==8) col=marble(p,screen)+float3(.59,.14,.03)*warm*.23;
                float distanceFog=saturate((length(p-float3(0,2,-7))-5)*.023);
                float haze=exp(-abs(p.x)*.24)*exp(-abs(p.y-4)*.24);
                col=lerp(col,float3(.039,.037,.085)+float3(.26,.164,.105)*haze,distanceFog*.66);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
