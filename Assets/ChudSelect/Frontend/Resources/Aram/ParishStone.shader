Shader "ChudSelect/Aram/Parish"
{
    Properties
    {
        _Glass ("Glass",2D)="gray"{}
        _Jar ("Jar",2D)="gray"{}
        _Binding ("Binding",2D)="gray"{}
        _Pages ("Pages",2D)="gray"{}
        _Brocade ("Brocade",2D)="gray"{}
        _Patina ("Worn stone",2D)="gray"{}
        _Moor ("Forest bed",2D)="gray"{}
        _Relief ("Ground relief",2D)="gray"{}
        _Kind ("Masonry, paving, brick, slate, sash, lantern", Float)=0
        [HideInInspector] _Cull ("Cull",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Cull Off
        Pass
        {
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/ChudSelect/Champions/rat/Resources/DanielHarbour/Grove.hlsl"
            #include "Assets/ChudSelect/Art/ArenaFinish.hlsl"
            TEXTURE2D(_Glass);
            TEXTURE2D(_Jar);
            TEXTURE2D(_Binding);
            TEXTURE2D(_Pages);
            TEXTURE2D(_Brocade);
            TEXTURE2D(_Patina);
            TEXTURE2D(_Moor);
            TEXTURE2D(_Relief);
            SAMPLER(sampler_Patina);
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
                float4 _Actor;
                float4 _Threat;
            CBUFFER_END
            struct Data
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 n:TEXCOORD1;
                half3 paint:COLOR;
                float3 tailoring:TEXCOORD2;
            };
            Data Vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR,float2 region:TEXCOORD0,float2 hide:TEXCOORD1)
            {
                Data o;
                o.world=TransformObjectToWorld(p);
                if(_Kind==9) o.world.xz+=float2(.068,.027)*saturate(o.world.y*1.35)*gustField(o.world);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.tailoring=float3(hide,region.x);
                o.paint=SRGBToLinear(c.rgb);
                return o;
            }
            float3 salt(float2 uv)
            {
                return LinearToSRGB(SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv).rgb);
            }
            float hashSet(float2 id)
            {
                float3 h=frac(id.xyx*float3(.11369,.13787,.09987));
                h+=dot(h,h.yzx+19.19);
                return frac((h.x+h.y)*h.z);
            }
            float verge(float z) {return 11+7*saturate((30-abs(z))/18);}
            half4 Frag(Data i):SV_Target
            {
                float3 p=i.world;
                half3 n=normalize(i.n);
                half3 v=GetWorldSpaceNormalizeViewDir(p);
                if(dot(n,v)<0)n=-n;
                float d=distance(p,_WorldSpaceCameraPos);
                float2 uv=abs(n.y)>.62?p.xz:float2(abs(n.x)>abs(n.z)?p.z:p.x,p.y);
                float3 grain=salt(uv*.17);
                float3 pits=salt(uv*.76);
                float streak=salt(uv*float2(.82,.075)).b;
                float3 tide=salt(p.xz*.054);
                float wear=saturate(.5+(grain.g-.5)*2.1+(pits.r-.5)*.92);
                float3 c=i.paint*lerp(.57,1.36,wear);
                float spec=.028;
                float3 glow=0;
                if(_Kind!=1 && _Kind!=10 && _Kind!=13 && !(_Kind==0 && abs(p.z)>99 && abs(p.x)<8))
                {
                    float fade=coverFade(p,_Actor.xyz+float3(0,1,0));
                    clip(fade-frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584)))));
                }
                if(_Kind==1)
                {
                    // Crooked courses of hand-set cobbles. Vary both ends of a stone
                    // using shared joints so adjacent sets never overlap.
                    float lip=verge(p.z)-abs(p.x);
                    bool kerb=p.z>0 && lip<.85 && lip>-.6;
                    float2 bed=kerb?float2(lip+.6,p.z):p.xz;
                    float2 size=kerb?float2(.725,.93):float2(.365,.246);
                    float2 q=bed/size;
                    float footprint=max(length(ddx(q)),length(ddy(q)));
                    float detail=1-smoothstep(.24,.98,footprint);
                    if(!kerb)
                    {
                        q+=.135*(grain.rb-.5)+.076*(pits.gr-.5);
                        q.y+=.25*sin(.86*p.x+.39*p.z)+.055*sin(3.16*p.x);
                        q.x+=floor(q.y)*.5+hashSet(float2(8,floor(q.y)))*.61;
                    }
                    float2 cell=floor(q);
                    float jitter=kerb?0:.32;
                    float left=jitter*hashSet(cell);
                    if(frac(q.x)<left)cell.x-=1;
                    left=jitter*hashSet(cell);
                    float right=1+jitter*hashSet(cell+float2(1,0));
                    float variation=hashSet(cell+float2(33,71));
                    float warm=hashSet(cell+float2(17,11));
                    float2 local=float2((q.x-cell.x-left)/(right-left),frac(q.y))-.5;
                    float2 extent=float2((right-left)*size.x,size.y);
                    float radius=kerb?.02:.047+.039*warm;
                    float2 bevel=abs(local)*extent-.5*extent+radius;
                    float edge=radius-length(max(bevel,0))-min(0,max(bevel.x,bevel.y));
                    float seam=1-smoothstep(.001,.026+.009*variation,edge);
                    float2 slope=normalize(max(.00001,bevel))*sign(local)*(1-smoothstep(.004,.06,edge));
                    float2 tilt=(float2(warm,variation)-.5)*.22+local*.35+slope*.84;
                    tilt=kerb?float2(-sign(p.x)*tilt.x,tilt.y)*.47:tilt;
                    float3 cobble=lerp(float3(.105,.106,.121),float3(.256,.19,.13),warm);
                    cobble*=lerp(.62,1.44,variation)*(1-.72*seam);
                    c=lerp(float3(.137,.126,.113),cobble,detail)*(.54+.82*wear);
                    if(kerb)c*=1.51;
                    float radiusPlaza=length(p.xz);
                    float needle=abs(sin(atan2(p.x,p.z+.0001)*8))*radiusPlaza;
                    float brass=min(abs(radiusPlaza-8.1),abs(radiusPlaza-8.54));
                    brass=min(brass,needle+max(0,abs(radiusPlaza-7.6)-.45));
                    float inlay=1-smoothstep(.026,.067,brass);
                    c=lerp(c,float3(.49,.27,.089)*(.34+wear),inlay*(1-seam*.45));
                    // The encroaching carpet ends at the compass. On the town side
                    // only damp joints, gutters and shaded corners have taken root.
                    float wild=smoothstep(-.6,1.7,-p.z+3.2*(grain.g-.5));
                    float damp=tide.b*.56+grain.g*.31+pits.g*.13;
                    float vergeWet=1-smoothstep(.0,4.8,lip);
                    float joint=lerp(.16,seam,detail);
                    float moss=smoothstep(.59,.77,damp+.26*joint+.21*vergeWet+.094*wild-
                        .10*(1-smoothstep(.0,4,abs(p.x))));
                    moss*=lerp(saturate(.15+.8*joint+.58*vergeWet),1,wild);
                    c=lerp(c,lerp(float3(.023,.043,.012),float3(.167,.226,.058),wear),moss);
                    c*=.71+.29*smoothstep(.0,2.2,lip);
                    tilt=tilt*detail*(1-.68*moss)+(grain.rg+pits.gb-1)*(.19+.32*moss);
                    n=normalize(float3(tilt.x,1,tilt.y));
                    spec=(.036+.22*smoothstep(.42,.65,tide.g)+.24*inlay)*(1-moss);
                    float2 moorUV=p.xz/38+.5;
                    float3 humus=SAMPLE_TEXTURE2D(_Moor,sampler_Patina,moorUV).rgb;
                    float2 bumps=LinearToSRGB(SAMPLE_TEXTURE2D(_Relief,sampler_Patina,moorUV).rgb).rg*2-1;
                    float wood=wild*saturate(.48*moss+(1-smoothstep(-4,4,lip))*.83+
                        smoothstep(8,56,-p.z)*smoothstep(.32,.68,damp)*.57);
                    c=lerp(c,humus*float3(.72,1,.61),wood);
                    n=normalize(n+wood*.65*float3(bumps.x,0,bumps.y));
                    c*=1-.50*exp(-dot(p.xz-_Actor.xz,p.xz-_Actor.xz)*2.2)*saturate(1-_Actor.y);
                    // A shallow ford crosses the moss road below the nature nexus.
                    float channel=p.z+79-.46*sin(.45*p.x);
                    float bank=2.92+.39*sin(.78*p.x)-abs(channel)+.28*(grain.r-.5);
                    if(bank>-.24)
                    {
                        float2 drift=float2(_Time.y*.42,0);
                        float3 wave=salt((p.xz-drift)*float2(.18,.56));
                        float3 chop=salt((p.zx+drift.yx*.65)*float2(.96,.34));
                        float2 ripple=wave.rg+chop.gb-1;
                        float curl=sin(16*channel+6*wave.g+_Time.y*2.7);
                        float froth=smoothstep(.56,.81,wave.r*.6+chop.g*.4+.09*curl);
                        float wash=1-smoothstep(0,.61,bank);
                        float3 river=lerp(float3(.014,.082,.089),float3(.038,.231,.22),saturate(.43+ripple.x*1.9));
                        river=lerp(river,c,.42*wash);
                        float wet=smoothstep(-.18,.06,bank);
                        c=lerp(c,river,wet);
                        glow+=wet*(.026+froth*(.12+wash*.64))*float3(.52,.89,.86);
                        n=normalize(lerp(n,float3(.31*ripple.x,1,.59*ripple.y+.064*curl),wet));
                        spec=lerp(spec,.71,wet);
                    }
                    // The enemy sentry's reach, visible only on approach.
                    float ring=abs(length(p.xz-_Threat.xy)-19);
                    glow+=_Threat.z*(1-smoothstep(.025,.095,ring))*float3(1.5,.19,.038);
                }
                if(_Kind==2 || _Kind==3 || _Kind==7)
                {
                    float2 units=_Kind==7?float2(.59,.305):(_Kind==2?float2(.31,.132):float2(.41,.29));
                    float2 q=uv/units;
                    q+=(grain.rg+pits.br-1)*.055;
                    q.x+=floor(q.y)*.5;
                    float variation=hashSet(floor(q));
                    float2 edgeDist=(.5-abs(frac(q)-.5))*units;
                    float edge=min(edgeDist.x,edgeDist.y);
                    float seam=1-smoothstep(.003,.015,edge);
                    float bevel=smoothstep(.007,.017,edge)*(1-smoothstep(.017,.027,edge));
                    float relief=(1-smoothstep(12,38,d))*(1-smoothstep(.21,.9,max(fwidth(q.x),fwidth(q.y))));
                    c*=1+(variation-.5)*.29+(.26*bevel-.71*seam)*relief;
                    float soot=smoothstep(.51,.71,streak*.57+grain.r*.43);
                    c*=1-.47*soot;
                    c+=float3(.049,.038,.032)*seam*relief;
                    c=lerp(c,float3(.048,.071,.029),.66*smoothstep(.59,.76,grain.b*.5+tide.g*.5));
                    // Broad tide marks and breached lime render break up uniform courses.
                    if(_Kind!=3)
                    {
                        float damp=smoothstep(.31,.68,.39*grain.b+.28*streak+.33*tide.r);
                        float lime=smoothstep(.55,.67,.39*tide.r+.19*pits.r+.42*grain.r);
                        float root=saturate(1.25-p.y*.35);
                        float ash=smoothstep(.48,.68,streak*.53+grain.g*.47);
                        c*=1-.52*ash;
                        c=lerp(c,float3(.29,.236,.169)*(.46+.37*wear),.45*lime*(1-seam));
                        c=lerp(c,float3(.034,.059,.016)*(.64+.63*wear),root*damp*.92);
                        c*=.72+.28*smoothstep(0,1.14,p.y);
                        n=normalize(n+float3(pits.r-.5,(bevel-seam)*.1,pits.b-.5)*.28*relief);
                    }
                }
                if(_Kind==8)
                {
                    float bark=salt(float2(uv.x*.87+pits.r*.027,p.y*.098)).g;
                    float cover=smoothstep(.32,.66,.47*grain.b+.26*tide.g+.27*bark);
                    float lichen=cover*saturate(1.33-.19*p.y+n.y*.78);
                    c=lerp(c*(.48+.85*bark),float3(.077,.137,.029)*(.33+wear),lichen);
                    n=normalize(n+float3((bark-.5)*.47,0,(streak-.5)*.3));
                }
                if(_Kind==9)
                {
                    float angleLight=saturate(.15+n.y*.85);
                    c*=float3(.91,1.07,.94)*(.61+.46*angleLight);
                    glow+=c*(.12+.31*smoothstep(0,.8,p.y));
                }
                if(_Kind==10)
                {
                    // Leather, rain-stained oak and tarnished brass on the counters.
                    float wood=salt(uv*float2(.11,1.87)+.031*grain.rg).g;
                    float green=smoothstep(.51,.74,streak*.46+tide.r*.39+pits.r*.15);
                    c*=.62+.51*wood;
                    c=lerp(c,float3(.046,.082,.039),.64*green*saturate(1.12-p.y*.47));
                    n=normalize(n+float3(pits.r-.5,grain.b-.5,wood-.5)*.16);
                    if(p.z<0)
                    {
                        // Damp, russet cap skin. Canopy mottling crosses both spots and gills.
                        float3 spores=salt(p.xz*.32+p.y*float2(.118,.21));
                        float growth=smoothstep(.47,.71,.29*tide.r+.33*spores.g+.38*grain.b+.09*n.y);
                        float roof=saturate(.33*p.y+.15);
                        float warm=smoothstep(.022,.22,i.paint.r-i.paint.b);
                        float3 chestnut=lerp(c,float3(.097,.061,.036),.29*warm);
                        float3 cap=chestnut*float3(.54,.62,.69)*(.57+.52*spores.r);
                        cap=lerp(cap,float3(.04,.069,.025)*(.38+grain.g),.61*growth);
                        c=lerp(c*.66,cap,roof);
                        n=normalize(n+.24*(spores-.5));
                        spec*=.33;
                    }
                    else c*=.74+.21*streak;
                    // The five open-access museum photos share the item art's palette.
                    // Sample only the object interior. Keep the silhouette in the mesh.
                    float tag=i.tailoring.z;
                    float2 q=saturate(i.tailoring.xy);
                    if(tag>.5 && tag<2.5)
                    {
                        float2 sampleUV=tag<1.5?float2(.356+.288*q.x,.144+.325*q.y):float2(.218+.56*q.x,.226+.52*q.y);
                        float3 art=tag<1.5?SAMPLE_TEXTURE2D(_Glass,sampler_Patina,sampleUV).rgb:
                            SAMPLE_TEXTURE2D(_Jar,sampler_Patina,sampleUV).rgb;
                        float l=dot(art,float3(.38,.48,.14));
                        float3 hue=i.paint/(.12+max(i.paint.r,max(i.paint.g,i.paint.b)));
                        c=hue*(.048+1.32*l)+art*.31;
                        if(q.y>.81)c=i.paint*(.34+.75*wear);
                        else
                        {
                            float3 reflection=reflect(-v,n);
                            float glint=pow(saturate(dot(reflection,normalize(float3(-.45,.61,-.7*sign(p.z))))),46);
                            float rim=pow(1-saturate(dot(n,v)),3);
                            glow=float3(.69,.86,.91)*(.56*glint+.12*rim)+art*.084;
                            spec=.57;
                            n=normalize(i.n);
                            if(dot(n,v)<0)n=-n;
                        }
                    }
                    if(tag>2.5 && tag<3.5)
                    {
                        float page=abs(n.y)>.65?saturate((abs(p.z)-100.06)*1.55):q.y;
                        c=SAMPLE_TEXTURE2D(_Binding,sampler_Patina,.11+float2(q.x,page)*.75).rgb*1.19;
                        spec=.013;
                    }
                    if(tag>3.5 && tag<4.5)
                        c=SAMPLE_TEXTURE2D(_Pages,sampler_Patina,float2(.243+.343*q.x,.278+.145*q.y-.103*q.x)).rgb*1.83;
                    if(tag>4.5 && p.z>0 && i.paint.b>i.paint.g && i.paint.r>i.paint.g*2.8)
                    {
                        float2 cloth=frac(float2(i.tailoring.x,p.y+max(0,p.z-100.07))*float2(1.4,1.12));
                        float3 thread=SAMPLE_TEXTURE2D(_Brocade,sampler_Patina,float2(.349,.222)+cloth*float2(.287,.481)).rgb;
                        c=lerp(c,thread*float3(.64,.4,.32),.69);
                    }
                }
                if(_Kind==11)
                {
                    // Exposed weathering bands give way to moss on horizontal shelves.
                    float shelf=.5+.5*sin(6.23*p.y+1.8*grain.r+5.36*tide.b);
                    float cover=smoothstep(.31,.83,n.y*.44+grain.g*.63+tide.r*.28);
                    c*=.71+.39*shelf;
                    c=lerp(c,float3(.054,.104,.016)*(.47+.91*wear),cover);
                    n=normalize(n+float3(pits.g-.5,.14*shelf,grain.r-.5)*.36);
                }
                if(_Kind==12)
                {
                    float plaster=smoothstep(.19,.6,i.paint.g);
                    float flake=smoothstep(.52,.69,tide.r*.37+streak*.31+grain.g*.32);
                    float base=saturate(1-p.y*.61);
                    c=lerp(c,float3(.083,.042,.025)*(.47+wear),flake*plaster);
                    c*=1-.54*base-.21*streak;
                    n=normalize(n+.16*float3(pits.g-.5,pits.r-.5,grain.b-.5));
                }
                if(_Kind==13)
                {
                    // Merchant's rest-space pattern stays anchored during the greeting.
                    float2 hide=i.tailoring.xy;
                    float tag=i.tailoring.z;
                    float3 pore=salt(hide*3.7);
                    float rubbed=smoothstep(.27,.76,salt(hide*.92).r*.69+.31*pore.g);
                    float edge=pow(1-saturate(dot(n,v)),3);
                    c=i.paint*(.61+.75*rubbed+.25*pore.r);
                    n=normalize(n+(pore-.5)*(tag<.38?.27:.11));
                    spec=tag<.12?.01:.081;
                    wear=.35+.65*rubbed;
                    if(tag>.62 && tag<.88)
                    {
                        float3 r=reflect(-v,n);
                        float skyLine=smoothstep(.2,.45,r.y);
                        float flash=pow(saturate(dot(r,normalize(float3(-.6,.6,-.7)))),24);
                        glow=float3(.04,.099,.107)*(skyLine+.85*edge)+flash*float3(.93,.76,.47);
                        spec=.62;
                    }
                    else if(tag>.38 && tag<.62)
                    {
                        spec=.41;
                        glow=c*(.28+.6*edge);
                    }
                    else glow=float3(.037,.042,.051)*edge;
                }
                if(_Kind==4 && i.paint.r>.4)
                    {
                    glow=i.paint*(1.42+1.63*grain.b);
                    if(abs(p.z)<109)
                    {
                        float2 lead=abs(frac(float2(p.x+p.z+p.y,p.x+p.z-p.y)*2.6)-.5);
                        float panes=lerp(smoothstep(.018,.06,min(lead.x,lead.y)),1,smoothstep(12,30,d));
                        glow*=panes;c*=panes;
                    }
                }
                if(_Kind==5)
                    glow=half3(5.8,2.1,.39)*(.96+.056*sin(_Time.y*6.1+p.z));
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun=GetMainLight(ComputeScreenPos(TransformWorldToHClip(p)));
                #else
                    Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                #endif
                float z=clamp(round(p.z/12)*12,0,96);
                float3 ray=float3(sign(p.x)*(verge(z)+.71),3.66,z)-p;
                float dist2=dot(ray,ray);
                float3 lamps=float3(1,.341,.073)*31*saturate(1-dist2/65)*saturate(.19+dot(n,ray)*rsqrt(dist2+.001))/(1+dist2);
                // Twin lamps beneath the shop eaves. Camera-independent spill reaches
                // under both hat brims without adding lights to the player's scene.
                if(abs(p.z)>93)
                {
                    float3 stall=float3(5*sign(p.z),2.82,100.63*sign(p.z));
                    [unroll] for(int lamp=0;lamp<2;lamp++)
                    {
                        float3 delta=stall+float3((lamp*2-1)*2.136,0,0)-p;
                        float d2=dot(delta,delta);
                        float candle=.96+.047*sin(_Time.y*5.35+lamp*4.1+p.z*.016);
                        float fill=(.22+.78*saturate(dot(n,delta)*rsqrt(.015+d2)))
                            *saturate(1-d2/49)*candle/(1.17+d2);
                        float wattage=p.z<0?3.16:4.45;
                        float shade=_Kind==10?1-.81*smoothstep(2.9,4.7,p.y):1;
                        lamps+=float3(1,.57,.29)*wattage*shade*fill;
                    }
                }
                if(_Kind==1 && _ArenaFinish.x>.5)
                    c=lerp(c,SAMPLE_TEXTURE2D(_ArenaRoad,sampler_ArenaRoad,p.xz/8).rgb,.91);
                if(_Kind==1 && _ArenaFinish.w>.5){n=normalize(lerp(n,float3(0,1,0),.88));spec*=.12;}
                if((_Kind==0 || _Kind==2 || _Kind==3 || _Kind==7) && _ArenaFinish.y>.5)
                    c=lerp(c,arenaStone(p,n),.77);
                if(_Kind==9)c=arenaLeaf(c);
                half3 sky=lerp(half3(.094,.109,.143),half3(.32,.43,.59),saturate(.6*n.y+.4));
                half shine=pow(saturate(dot(n,normalize(v+sun.direction))),46);
                float visibility=sun.shadowAttenuation;
                if(_Kind==10 && p.z<0)visibility=lerp(visibility,.54,.62*smoothstep(3.6,4.7,p.y));
                half3 lit=c*sky+sun.color*visibility*(c*(.1+.69*saturate(dot(n,sun.direction)))+spec*shine*wear);
                // Long moving breaks in the canopy pick out patches at the woodland edge.
                if(p.z<0 && p.y<3.9)
                {
                    float shadeBreak=salt(p.xz*.079+float2(_Time.y*.004,0)).g;
                    float pools=smoothstep(.48,.64,.63*shadeBreak+.37*tide.r);
                    float edge=smoothstep(4,13,abs(p.x))*smoothstep(0,15,-p.z);
                    lit*=1+edge*(pools*.69-.11);
                    lit+=c*edge*float3(.073,.163,.071);
                }
                if(p.z<-98 && _Kind==0)lit*=float3(.73,.83,.8);
                if(_Kind<=3 || _Kind==7)lit=arenaShade(lit);
                lit+=lamps*(c+.033)+glow;
                // Rooted contact under the market houses, graded by distance to the counter.
                if(_Kind==1)
                {
                    float2 stepOff=float2(abs(p.x-sign(p.z)*5),100.21-abs(p.z));
                    lit*=.54+.46*smoothstep(0,1.12,length(max(float2(stepOff.x-2.46,stepOff.y),0)));
                }
                float greenAir=smoothstep(4,46,-p.z)*smoothstep(6,42,d)*exp(-abs(p.y-1.3)*.34);
                lit=lerp(lit,half3(.13,.226,.189),greenAir*.22);
                return half4(horizon(p,lit,sun.direction),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}


