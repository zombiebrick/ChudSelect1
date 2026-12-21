Shader "ChudSelect/Vespers"
{
 Properties {
    _Tint("Stone",Color)=(1,1,1,1)
    _Stone("Fossil limestone",2D)="gray"{}
    _Patina("Wear",2D)="gray"{}
    _Paint("Chitin",2D)="white"{}
    [HideInInspector] _Tissue("Forearm muscle",2D)="white"{}
    _Glow("Incandescence",Float)=0
    [HideInInspector] _PierFade("Pier fade",Float)=0
    [HideInInspector] _Tine("Walkable blade",Float)=0
    _GroundCover("Ground Cover",Float)=0
    _Kind("Surface",Float)=0
    [HideInInspector] _Chips("Local fractures",2D)="black"{}
    _Throb("Pulse",Vector)=(0,0,0,0)
    [HideInInspector] _Ecdysis("Exposed gills",Vector)=(0,0,0,0)
    _Altitude("Eye elevation",Float)=0
    [HideInInspector] _HuntEyes("Standard hunt",Float)=0
    [HideInInspector] _Articulated("Hunt arms",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
            #pragma editor_sync_compilation
 #pragma vertex vert
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
 #include "Assets/ChudSelect/Art/ArenaFinish.hlsl"
 TEXTURE2D(_Chips); SAMPLER(sampler_Chips);
 TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
 #include "EveningSky.hlsl"
 TEXTURE2D(_Patina); SAMPLER(sampler_Patina);
 TEXTURE2D(_Paint); SAMPLER(sampler_Paint);
 TEXTURE2D(_Tissue); SAMPLER(sampler_Tissue);
 TEXTURE2D(_TitanCut); SAMPLER(sampler_TitanCut);
 float _TitanExcavation;
 float4 _TitanSight;
 float4 _HuntCloud;
 float _JadeLight;
 half3 cloudBank(half3 colour,float3 ws,float3 view,float station){
    if(_HuntCloud.z<=0)return colour;
    // Let the tips penetrate the cloud deck. Fade every shoulder into the
    // same sky ray during both the reveal and the playable encounter.
    float2 uv=ws.xy*.024+ws.z*.012;
    float cloud=.65*valueNoise(uv)+.35*valueNoise(uv*3.2);
    // A stationary bank at the ridge conceals the wrists until they
    // physically come through it. Keep the solid tips clear in front.
    if(_HuntCloud.w>0){
        float reach=dot(_HuntMass.xz-ws.xz,float2(.333,.943));
        float front=reach-19-.11*(_HuntMass.y-ws.y)+10*(cloud-.5);
        if(front<-7)discard;
        float buried=1-smoothstep(-7,6,front);
        colour=lerp(colour,RidgeStorm(half3(.016,.021,.024),view),buried);
    }
    float mist=smoothstep(.042,.21+.065*_HuntCloud.w,station+.08*(cloud-.5));
    if(station>=.29)discard;
    return lerp(colour,EveningSky(view).rgb,mist);
 }
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint,_Throb,_Ecdysis;
 float _Glow,_Kind,_GroundCover,_Tine;
 float _Altitude,_PierFade,_HuntEyes,_Articulated;
 float4x4 _FaceSpace;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; float2 detail:TEXCOORD3; half4 paint:COLOR;};
 // Rest distances reconstructed from the Blender pincer atlas, even while bent.
 float axial(float2 uv){
    float band=floor(uv.y*3);
    return 30-((frac(uv.y*3)-.024)/.952*(band>0?19:11)+(band>0?11:0));
 }
 // The low-frequency hit field is replicated. Resolve each damaged edge
 // into small triangular flakes on the skinned surface, without splitting
 // the mesh. 16*64 by 32*64 by two triangles per claw, plus the forearm.
 float fracture(float spoke,float row,float firstRow,bool flakes){
    float2 cell=float2(frac(spoke)*16,row);
    float resistance=0;
    if(flakes){
        float2 lattice=cell*64;
        // Shear alternating rows. Each half of a tile samples damage at
        // its own centroid, so a flake always releases as a whole.
        float offset=.5*fmod(floor(lattice.y),2);
        lattice.x+=offset;
        float2 tile=floor(lattice);
        float2 f=frac(lattice);
        float2 id=float2(fmod(tile.x,1024),tile.y+firstRow*64);
        float flip=step(.5,hash21(id));
        float upper=step(1,lerp(f.x,1-f.x,flip)+f.y);
        float2 centre=lerp(1./3.,2./3.,float2(abs(upper-flip),upper));
        cell=(tile+centre-float2(offset,0))/64;
        resistance=(hash21(id*2+upper)-.5)*.26;
    }
    // Wrap the noise coordinates at the longitudinal seam.
    float a=cell.x*.39269908;
    float2 field=float2(cos(a),sin(a))*3.2+cell.y*float2(.39,.71);
    float2 warp=float2(valueNoise(field*1.2),valueNoise(field*2.1+19.3));
    float2 p=cell+(warp-.5)*.77;
    p.y=clamp(p.y,.5,31.5)+firstRow;
    float missing=SAMPLE_TEXTURE2D_LOD(_Chips,sampler_Chips,(p+float2(.5,0))/float2(16,64),0).r;
    return missing-.43-resistance;
 }
 float lesion(float2 uv,bool flakes){
    float at=axial(uv);
    float azimuth=frac((uv.x-.0125)/.975);
    // Two separate blades share a ring at the fork. Map their exposed
    // surfaces to opposite halves so a top hit cannot gut both blades.
    float band=floor(uv.y*3);
    if(band>0)azimuth=(band==1?1:-1)*min(azimuth,1-azimuth);
    // Red material and wound closure travel together, tip to wrist.
    float closure=smoothstep(0,.27,_Ecdysis.w-.71*(1-saturate(at/30)));
    return fracture(azimuth,at+max(0,at-28),0,flakes)-.63*closure;
 }
 float armLesion(float2 detail,bool flakes){
    return fracture(detail.y,detail.x*240,32,flakes)-.63*_Throb.w;
 }
 // A muscle belly sits below the carapace around each lip. The beat
 // inflates the exposed centre, with different compliance along the limb.
 float swelling(float tear,float row,float spoke){
    float2 station=float2(row*.85,frac(spoke)*16);
    float belly=valueNoise(station);
    float pump=_Throb.x*(.54+.46*belly);
    return smoothstep(-.04,.36,tear)*(.38+.34*belly+.68*pump);
 }
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float2 detail:TEXCOORD1,half4 paint:COLOR){
    if(_Kind==1 || _Kind==15){
        float at=axial(uv);
        float grow=smoothstep(.0,.27,_Throb.y-.71*(1-saturate(at/30)));
        float ridges=pow(saturate(cos(uv.x*37.699+at*.6)),6)*pow(saturate(sin(at*1.7)),2);
        float flare=grow*(.36+2.17*ridges+.15*_Throb.x);
        if(_Kind==15)flare+=-.29+swelling(lesion(uv,false),at,uv.x);
        else if(_Throb.w>.5)flare+=smoothstep(-.045,.06,lesion(uv,false))*.25;
        p+=n*flare*smoothstep(.1,2,at);
    }else if(_Kind==5 && _Articulated>1.5 && detail.x<.14){
        p+=n*swelling(armLesion(detail,false),detail.x*240,detail.y)*(1-smoothstep(.132,.14,detail.x));
    }
    V o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);
    o.normal=TransformObjectToWorldNormal(n);o.uv=uv;o.detail=detail;o.paint=paint;return o;
 }
 // The Blender strips wrap thumb and finger separately in thirds of the atlas.
    // Anchor the lip to the same angular stations as sweep.py.
    float2 shellWear(float2 uv,float grit){
        float band=floor(uv.y*3);
        float x=(frac(uv.y*3)-.024)/.952*(band>0?19:11)+(band>0?11:0);
        float a=(uv.x-.0125)/.975*6.2831853;
        float p=x/4.84+.27*sin(a)+.16*abs(cos(a))+.05*cos(3*a+.22*x)+.038*sin(.82*x);
        float split=frac(p+.5)-.5;
        float aperture=1-smoothstep(.005,.026,abs(split));
        float gold=(1-smoothstep(.002,.021,abs(split+.049)))*saturate(grit*3-.73);
        return float2(aperture,gold)*smoothstep(11,13,x)*(1-smoothstep(26,28,x));
    }
    #include "Iris.hlsl"
    #include "Carapace.hlsl"
    half3 weathered(half3 color,float2 uv,half grit){
        float2 course=uv*float2(2.78,6.1);
        float streak=.14+.74*valueNoise(uv*float2(10,2.3));
        course.x+=.5*frac(floor(course.y)*.5)*2;
        float tone=hash21(floor(course));
        float2 edge=abs(frac(course)-.5);
        float width=max(fwidth(course.y),fwidth(course.x));
        float joint=smoothstep(.43,.495,max(edge.x,edge.y)+(grit-.5)*.11)*(1-smoothstep(.3,1,width));
        half3 aged=color*(.42+.47*tone+.56*grit)*(1-.59*joint);
        aged*=lerp(half3(.29,.27,.22),half3(1.16,1.04,.96),smoothstep(.1,.65,streak+.27*(grit-.5)));
        return lerp(aged,aged*half3(.47,.69,.31),smoothstep(.6,.82,valueNoise(uv*3.3)+.32*(grit-.5)));
    }
 void ClearShoulders(V i,float dist){
    // Feather the narrow cone from the lens to the local player's shoulders.
    // Keep floor, targets behind the player, and the full guard shot intact.
    if(_TitanSight.w>.5 && (_TitanSight.w<1.5 || _Tine<.5) && dist<21 && _Kind!=2 && _Kind!=6 && _Kind!=7){
        float3 sight=_TitanSight.xyz-_WorldSpaceCameraPos;
        float t=dot(i.ws-_WorldSpaceCameraPos,sight)/max(.001,dot(sight,sight));
        // Cover the entire near plane during a swing through masonry.
        // Keep the ground under the feet and scenery behind the hunter.
        bool stone=_Kind==3 || _Kind==0;
        if(stone && t<.8 && dist<1.5)clip(dist-1.48);
        if(t>0 && t<.995 && i.ws.y>_TitanSight.y-(stone?1.24:1.02)){
            float r=length(i.ws-(_WorldSpaceCameraPos+sight*t));
            float hole=stone ? 1-smoothstep(1.32,1.96,r/max(.78,t))
                             : 1-smoothstep(1.28,1.76,r/max(.35,t));
            float grain=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584))));
            clip(1-hole-grain);
        }
    }
 }
 half4 frag(V i):SV_Target{
    if(_PierFade>0)clip(1-_PierFade-frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584)))));
    float3 v=normalize(_WorldSpaceCameraPos-i.ws);
    float3 n=normalize(i.normal);
    float dist=distance(i.ws,_WorldSpaceCameraPos);
    if(_Kind!=14)ClearShoulders(i,dist);
    if(_HuntCloud.y>.5 && (_Kind==1 || _Kind==5 || _Kind==15))discard;
    if(_Kind==18)
    {
        // Layered fog cuts across the silhouette in world metres. The dark
        // core contains no sky detail, even looking directly into the sun.
        float bank=SummitBank(-v);
        float2 p=i.ws.xy*float2(.018,.046);
        float cloud=.62*valueNoise(p)+.38*valueNoise(p*3.1);
        float height=i.ws.y+37*(bank-.5)+21*(cloud-.5);
        float lateral=abs(dot(i.ws.xz-_HuntMass.xz,float2(.93,-.37)));
        float reveal=smoothstep(112,173,height)*(1-smoothstep(49,96,lateral+19*(bank-.5)));
        if(reveal<=0)discard;
        half3 stone=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,i.uv).rgb;
        half3 shadow=half3(.008,.014,.018)+i.paint.rgb*stone*(.18+.28*saturate(n.y));
        shadow+=half3(.084,.074,.056)*smoothstep(.29,.83,cloud)*(.36+.64*(1-reveal));
        return half4(lerp(EveningSky(-v).rgb,RidgeStorm(shadow,-v),reveal),1);
    }
    if(_Kind==16 || _Kind==17){
        // Object-space fossil inclusions and a second, finer patina layer
        // stay registered as the hatchling turns with the amulet.
        float3 loc=TransformWorldToObject(i.ws);
        float2 grainUV=loc.xy*1.4+loc.z*float2(.79,-.83);
        float3 fleck=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,grainUV).rgb;
        float oxide=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,grainUV*2.4).g;
        float3 baked=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,i.uv).rgb;
        float edge=pow(1-saturate(dot(v,n)),3);
        float3 lightDir=normalize(float3(-.52,.74,-.43));
        float reflection=saturate(dot(n,normalize(lightDir+v)));
        float gleam=pow(reflection,42)*2+pow(reflection,7)*.48;
        if(_Kind==17){
            float vein=valueNoise(grainUV*13+fleck.r*3);
            return half4(baked*(1.02+vein+.49*edge+2.25*_JadeLight)+gleam*.4,1);
        }
        float3 metal=baked*(.59+1.22*saturate(dot(n,lightDir))+.43*oxide+.36*fleck.r);
        metal=lerp(metal,half3(.057,.135,.098),smoothstep(.58,.86,oxide)*.39);
        return half4(metal*(1+edge*.67)+half3(1,.76,.43)*gleam*(.08+.35*oxide)*saturate(baked.r*6),1);
    }
    if(_Kind==15){
        // The muscle mesh shares the claw's rest UVs, including the fork.
        Light sun=HeroMainLight(i.ws);
        float opening=smoothstep(-.02,.35,lesion(i.uv,false));
        float2 st=i.uv*float2(1,3);
        float2 drift=float2(valueNoise(st*5.4),valueNoise(st*7.9+11.2));
        float pressure=_Throb.x*opening;
        float2 muscleUV=st+.061*drift+.016*pressure*(drift-.5);
        half3 fibre=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,muscleUV).rgb;
        half3 detailFibre=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,muscleUV.yx*2.83+st*.17).rgb;
        half3 raw=fibre*(.75+.76*detailFibre.r)*half3(1.17,.72,.98);
        // Screen derivatives convert relief in the baked folds into wet normals.
        // Bundles of curved muscle separated by dark capillaries. Suppress
        // the thin ridges once a pixel covers more than one fold.
        float phase=st.x*148+drift.y*9+drift.x*3+_Throb.x*.55;
        float visibleFold=1-smoothstep(.75,3.1,fwidth(phase));
        float cord=.5+.5*cos(phase);
        float seam=visibleFold*(1-smoothstep(.02,.22,cord));
        float tendon=visibleFold*smoothstep(.84,1,cord)*smoothstep(.24,.72,drift.x);
        float vessels=abs(frac(st.x*9+drift.x*.91+drift.y*.6+.04*pressure)-.5);
        float vein=1-smoothstep(.012,.052+fwidth(vessels),vessels);
        vein*=visibleFold*smoothstep(.21,.57,drift.y);
        float relief=.115*fibre.r+.026*detailFibre.r+.03*vein*(1+pressure);
        float3 dx=ddx(i.ws),dy=ddy(i.ws);
        float3 a=cross(dy,n),b=cross(n,dx);
        float det=dot(dx,a);
        float2 gradient=float2(ddx(relief),ddy(relief))+.029*visibleFold*float2(ddx(cord),ddy(cord));
        float3 slope=(a*gradient.x+b*gradient.y)*sign(det)/max(abs(det),.00001);
        float3 film=normalize(n-slope*min(1.,rsqrt(max(.001,dot(slope,slope)))));
        float facing=saturate(dot(film,v));
        float direct=saturate(.35+.65*dot(film,sun.direction))*sun.shadowAttenuation;
        float3 h=normalize(v+sun.direction);
        float wet=pow(saturate(dot(film,h)),38);
        float rimWet=pow(1-facing,3);
        half3 blood=raw*(.51+.91*direct+.44*_Throb.x);
        blood=lerp(blood,half3(.055,.003,.014),seam*.77);
        blood=lerp(blood,half3(.17,.004,.041),vein*.74);
        blood+=half3(.72,.235,.16)*tendon*(.37+direct+.36*_Throb.x);
        blood+=half3(.94,.75,.65)*(wet*1.28+rimWet*.33)*(.23+fibre.r);
        blood+=half3(.12,.004,.013)*fibre.r*(1+_Throb.x);
        blood+=_Throb.y*(.18+.75*_Throb.x)*half3(.57,.035,.012)*(.38+fibre.r+wet);
        blood+=_Throb.z*(.28+detailFibre.r)*half3(.64,.32,.13);
        float glaze=pow(saturate(dot(film,h)),9)*.29+pow(facing,18)*.18;
        blood+=half3(1,.68,.59)*glaze*(.46+pressure+.4*detailFibre.r);
        // At sky height the amber rim can overwhelm the tissue. Preserve
        // small wet highlights but keep the shaded muscle deep crimson.
        float sky=smoothstep(14,47,i.ws.y);
        blood*=lerp(half3(1,1,1),half3(.58,.115,.22),sky)*(.73+.38*opening);
        blood+=sky*wet*half3(.66,.39,.31);
        if(_HuntCloud.w>0)blood=cloudBank(blood,i.ws,-v,0);
        return half4(blood,1);
    }
    if(_Kind==14){
        // The three ridgelines share a single material. UV.x encodes depth
        // and UV.y is the local valley-to-crest gradient from Blender.
        float nearRidge=saturate((i.uv.x-.15)/.66);
        float bank=SummitBank(-v);
        float strata=valueNoise(i.ws.xy*float2(.26,.084)+i.ws.z*.11);
        float key=saturate(dot(n,normalize(float3(-.82,.4,.21))));
        half3 sky=EveningSky(-v).rgb;
        half3 rock=lerp(half3(.017,.021,.036),half3(.117,.087,.067),
            saturate(.22*strata+.32*n.y+.45*key*key));
        rock*=1-.44*nearRidge;
        float edge=smoothstep(.56,1,i.uv.y+.22*(bank-.5));
        float fog=lerp(.58,.21,edge)*(.62+.65*bank)*(1-.45*nearRidge);
        return half4(lerp(rock,sky,fog),1);
    }
    float2 uv=i.ws.xy*.31+i.ws.z*float2(.13,.24);
    if(_Kind==1) uv=TransformWorldToObject(i.ws).xy*.44+TransformWorldToObject(i.ws).z*float2(.15,.26);
    half3 wear=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv).rgb;
    half3 base=_Tint.rgb*SAMPLE_TEXTURE2D(_Paint,sampler_Paint,i.uv).rgb;
    if(_Kind==8){
        float3 talon=TransformWorldToObject(i.ws);
        float2 veins=talon.xy*float2(3.7,5.4)+talon.z*float2(.9,-1.6);
        float fleck=valueNoise(veins)*.61+.39*valueNoise(veins*5.1);
        base=lerp(i.paint.rgb,base,_Glow>.1?1:.08)*(.7+.69*fleck);
        base+=half3(.26,.14,.042)*smoothstep(.74,.94,fleck);
    }

    if(_Kind==7 && _TitanExcavation>.5 && abs(i.ws.x)<50 && abs(i.ws.z)<50 && i.ws.y<0)
        clip(.12-SAMPLE_TEXTURE2D(_TitanCut,sampler_TitanCut,i.ws.xz/144.375+.5).r);
    if(_GroundCover>.5 && _TitanExcavation>.5)
        clip(.18-SAMPLE_TEXTURE2D(_TitanCut,sampler_TitanCut,i.ws.xz/144.375+.5).r);
    float surface=0;
    if((_Kind==3 || _Kind==10 || _Kind==11 || _Kind==1 || _Kind==8) && dist<96){
        float3 p=TransformWorldToObject(i.ws);
        if(_Kind==3) p=i.ws*.73;
        float3 axis=pow(abs(n),4);
        axis/=max(.001,axis.x+axis.y+axis.z);
        half3 rock=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,p.zy*.53).rgb*axis.x
                  +SAMPLE_TEXTURE2D(_Stone,sampler_Stone,p.xz*.53).rgb*axis.y
                  +SAMPLE_TEXTURE2D(_Stone,sampler_Stone,p.xy*.53).rgb*axis.z;
        if(_ArenaFinish.y>.5 && _Kind==3){
            half3 stone=arenaStone(i.ws,n);
            base=lerp(base,stone*.88,.79);
            rock=lerp(rock,stone,.88);
        }
        float relief=dot(rock,float3(.3,.56,.14));
        float detail=1-smoothstep(52,96,dist);
        float grit=clamp(relief*5.4,.29,1.96);
        if(_Kind==3){
            base*=lerp(1,grit*.88+.08,detail);
            if(_TitanExcavation>.5 && i.ws.y<2.2){
                float ash=SAMPLE_TEXTURE2D(_TitanCut,sampler_TitanCut,i.ws.xz/144.375+.5).r;
                float stain=smoothstep(.09,.44,ash+.13*(wear.b-.5)-max(0,i.ws.y)*.22);
                base*=lerp(half3(1,1,1),half3(.34,.24,.22),stain);
            }
            base=lerp(base,base*half3(.68,.92,.76),.4*smoothstep(.58,.82,valueNoise(i.ws.xz*.59+i.ws.y*.14))*(1-smoothstep(.1,2.5,i.ws.y)));
        }else if(_Kind==10){
            float2 cloth=i.uv*float2(29,12);
            float trim=smoothstep(.85,.98,cos(cloth.x*3+sin(cloth.y*3)*.9));
            base*=.6+.39*grit+.21*sin(cloth.x+.3*sin(cloth.y));
            base+=half3(.19,.083,.016)*trim*.27;
        }else if(_Kind==11)base*=.45+.51*grit;
        else base*=.64+.35*grit;
        // Surface gradient bump from the filtered mineral texture.
        float3 dx=ddx(i.ws),dy=ddy(i.ws),a=cross(dy,n),b=cross(n,dx);
        float det=dot(dx,a);
        float3 gradient=sign(det)*(ddx(relief)*a+ddy(relief)*b)/max(abs(det),.000001);
        n=normalize(n-clamp(gradient*(_ArenaFinish.w>.5 && _Kind==3?.006:.022),-.33,.33)*detail);
        surface=grit-1;
    }
    if(_ArenaFinish.w>.5 && _Kind==3)wear=lerp(wear,half3(.5,.46,.42),.82);
    Light l=HeroMainLight(i.ws);
    AmbientOcclusionFactor ao=HeroOcclusion(i.pos);
    half s=l.shadowAttenuation*ao.directAmbientOcclusion;
    half rim=pow(1-saturate(dot(n,v)),3);
    half sheen=pow(saturate(dot(n,normalize(l.direction+v))),24);
    half3 col=base*(.72+.72*wear.g)*(.35+.2*n.y+l.color*(.16+.67*s*saturate(dot(n,l.direction))));
    col+=l.color*(.24*sheen*s+rim*.084)*(.45+wear.b);
    col*=ao.indirectAmbientOcclusion;
    if(_Kind==3)col=arenaShade(col)*(.98-.19*smoothstep(17,64,dist));
    if(_Kind==11)col+=half3(.76,.37,.07)*s*pow(saturate(dot(n,normalize(l.direction+v))),12);
    // The lowered blade crosses the view at arm's length. Clear the line
    // from the lens to the rider, leaving surfaces beneath the boots intact.
    if(_TitanSight.w>1.5 && _Tine<.5 && dist<25 && _Kind!=2 && _Kind!=6 && _Kind!=7){
        float3 axis=_TitanSight.xyz-_WorldSpaceCameraPos;
        float span=length(axis);
        float ahead=dot(i.ws-_WorldSpaceCameraPos,axis)/max(span,.01);
        float radius=length(i.ws-_WorldSpaceCameraPos-axis*(ahead/max(span,.01)));
        float edge=radius/max(.4,ahead/span);
        float cutaway=(1-smoothstep(3.15,5.35,edge))*(1-smoothstep(span-.15,span+.17,ahead));
        cutaway*=max(smoothstep(.4,1.9,span-ahead),smoothstep(-1.1,-.91,i.ws.y-_TitanSight.y));
        clip(1-cutaway-frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584)))));
    }
    if(_Kind==12){
        float lamp=.74+.24*sin(i.ws.y*2.37)+.05*sin(_Time.y*4+i.ws.z);
        return half4(lerp(half3(.66,.108,.026),half3(3.46,1.38,.33),lamp*saturate(dot(n,v))*.92),1);
    }
    if(_Kind==3 && i.ws.z < -18.9 && abs(i.ws.x)<7.5){
        float2 alcove=float2(abs(i.ws.x)-5.88,abs(frac((i.ws.z+48.8)/7.2+.5)-.5)*7.2);
        float warmth=1/(1+.6*(dot(alcove,alcove)+pow(abs(i.ws.y-3.4),2)));
        col+=half3(1.42,.51,.13)*warmth*(.36+wear.g);
    }
    if(_Kind==9){
        clip(dist-1.85);
        if(_Glow>1){
            // V spans one pane. Darken the glass near the cap and base.
            float wick=saturate(1-abs(i.uv.y-.39)*1.85);
            wick*=saturate(dot(n,v)*1.2);
            return half4(half3(.82,.12,.016)+half3(3.5,1.26,.27)*wick*wick,1);
        }
    }
    float haze=1-exp(-.0058*max(0,dist-12)*exp(-.064*max(0,i.ws.y)));
    haze+=.16*smoothstep(65,156,dist);
    half3 mist=half3(.45,.29,.26);
    if(_Kind==6){
        // The wake scalar is carried by _Glow on these two materials only.
        // It must not add emission to the retina.
        float3 skull=mul(_FaceSpace,float4(i.ws,1)).xyz;
        half3 sky=EveningSky(-v).rgb;
        half3 eye=IrisLight(i.paint.rgb,TransformWorldToObject(i.ws),n,v,rim,sheen,saturate(_Glow-1));
        half fever=saturate(_Glow-1)*_HuntEyes;
        half3 limit=lerp(half3(.32,.245,.17),half3(.62,.44,.31),_HuntEyes);
        half3 gain=lerp(half3(.32,.26,.20),half3(.65,.56,.42),_HuntEyes);
        eye=min(limit+fever*half3(1.2,.31,.1),eye*gain*(1+fever));
        half3 wetEye=lerp(half3(.017,.023,.03),eye,lerp(.59,.86,_HuntEyes));
        float cover=_HuntCloud.x>.5?1:smoothstep(110,148,i.ws.y);
        return half4(SummitVeil(-v,skull,_Altitude,_Glow,sky,half3(.047,.045,.059),wetEye,cover),1);
    }
    if(_Kind==5){
        float depth=smoothstep(18,227,dist);
        float stratus=valueNoise(i.ws.xy*float2(.032,.14)+_Time.y*.014);
        float veil=saturate(depth*(.76+.49*stratus)+.16*i.detail.x+.36*smoothstep(64,160,dist));
        half3 rock=col*i.paint.rgb+rim*half3(.18,.09,.04);
        if(_Articulated>.5){
            // Keep the shell silhouette continuous through the cloud bank.
            half3 enamel=rock*half3(1.04,.82,.76)+rim*half3(.16,.095,.045);
            if(_Throb.y>0){
                // Transport colour along the skinned tube, never through world
                // space. Each ridge catches the pulse as the molt passes it.
                float joint=i.detail.x;
                float fleck=valueNoise(float2(joint*184,i.detail.y*26));
                float front=smoothstep(0,.32,_Throb.y-.53-1.28*joint+.095*(fleck-.5));
                float vent=abs(frac(joint*94+.18*fleck+.07*sin(i.detail.y*18))-.5);
                half3 lacquer=dot(enamel,half3(.32,.52,.16))*half3(2.35,.24,.17)+half3(.105,.009,.008);
                lacquer+=half3(.96,.15,.025)*(1-smoothstep(.014,.093,vent))*(.48+1.18*_Throb.x);
                lacquer+=rim*half3(.4,.19,.08)*(.45+.5*_Throb.x);
                enamel=lerp(enamel,lacquer,front);
            }
            if(_Articulated>1.5 && i.detail.x<.14){
                float tear=armLesion(i.detail,dist<18);
                float2 st=float2(i.detail.y*2,i.detail.x*21);
                float veins=valueNoise(st*19);
                half3 meat=SAMPLE_TEXTURE2D(_Tissue,sampler_Tissue,st+.03*veins).rgb;
                float glint=pow(saturate(dot(n,normalize(v+l.direction))),21);
                half3 fibre=meat*half3(1.21,.76,.95)*(.71+.63*_Throb.x+.52*veins);
                fibre+=half3(1,.71,.56)*(.91*glint+.31*rim)*(.42+meat.r+.61*_Throb.x);
                enamel=lerp(enamel,fibre,smoothstep(-.04,.04,tear)*(1-smoothstep(.132,.14,i.detail.x)));
                enamel+=half3(.34,.18,.056)*(1-smoothstep(.01,.1,abs(tear)));
            }
            return half4(cloudBank(enamel,i.ws,-v,i.detail.x),1);
        }
        // Downward views through the distant limbs must resolve to terrain.
        float aerial=smoothstep(14,68,_WorldSpaceCameraPos.y)*smoothstep(0,.29,v.y);
        float noise=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584))));
        clip(1-aerial*smoothstep(9,39,dist)-noise);
        return half4(lerp(rock,EveningSky(-v).rgb,veil*(1-aerial)),1);
    }
    if(_Kind==4){
        half3 shell=i.paint.rgb*half3(.65,.86,.89)*(.32+.84*l.color*s*saturate(dot(n,l.direction))+.14*n.y);
        float2 edge=min(i.uv,1-i.uv);
        half mask=smoothstep(.008,.105,min(edge.x,edge.y));
        half3 portrait=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,i.uv).rgb;
        half face=smoothstep(.44,.48,i.uv.x);
        half3 facets=pow(max(portrait,.0001),.85);
        half shine=lerp(1,smoothstep(.01,.12,portrait.g),face);
        half3 mineral=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,i.uv*15).rgb;
        half enamel=.54+.52*mineral.g;
        half direct=s*saturate(dot(n,l.direction));
        half3 armour=facets*half3(.64,.56,.6)*enamel*(.72+.42*n.y+.64*direct);
        half3 skin=facets*(1.12+.42*direct);
        shell=lerp(shell,lerp(armour,skin,face),mask)*ao.indirectAmbientOcclusion;
        // Cool upper plates stay legible against amber stone and dark banks.
        shell+=shine*(rim*half3(.085,.28,.32)+sheen*.16)
             +half3(.008,.052,.063)*saturate(.48+.52*n.y);
        return half4(shell+i.paint.rgb*_Glow*(.55-.39*face)+_Tint.rgb+(1-i.paint.a)*half3(2,1.32,.04),1);
    }
    if(_Kind==2){
        // Keep the original painted face in bind UV space. The two high
        // cloud decks cross the brow and jaw independently as the titan rises.
        float2 u=float2(i.ws.x*.027+(_HuntCloud.x>.5?0:_Time.y*.014),i.ws.y*.092+i.ws.z*.016);
        float billow=valueNoise(u)*.52+valueNoise(u*2.4)*.30+valueNoise(u*5.9)*.18;
        half3 sky=EveningSky(-v).rgb;
        half3 pigment=lerp(i.paint.rgb*(.62+.28*n.y),base,smoothstep(.04,.92,i.detail.x));
        // The source portrait and sculpt both contain spectacles. Replace
        // the old lower rim with the shaded cheek below the physical lenses.
        float3 skull=mul(_FaceSpace,float4(i.ws,1)).xyz;
        float temple=abs(skull.x);
        float lower=skull.y-.07*(temple-12);
        float socket=smoothstep(.9,3.6,temple)*(1-smoothstep(22.8,26,temple));
        socket*=smoothstep(-14.3,-9.2,lower)*(1-smoothstep(-.4,2.5,lower));
        socket*=1-smoothstep(4,13,skull.z);
        float cheek=smoothstep(-8.4,-4.4,lower);
        half3 skin=lerp(half3(.021,.133,.087),half3(.006,.032,.032),cheek);
        skin*=.76+.39*valueNoise(skull.xy*.19)+.13*valueNoise(skull.xy*2.37);
        pigment=lerp(pigment,skin,socket);
        float light=saturate(i.detail.y)*smoothstep(12,29,i.ws.y-_Altitude);
        // A continuous mountain silhouette with the same sky reflected
        // across the original spectacles, brow and both separate eyeballs.
        float bank=valueNoise(float2(i.ws.x*.018+(_HuntCloud.x>.5?0:_Time.y*.012),i.ws.y*.18));
        float fold=valueNoise(skull.xy*float2(.19,.066));
        half3 mountain=lerp(half3(.032,.034,.048),half3(.128,.101,.085),
            saturate(n.y*.36+.31*bank+.33*fold));
        float width=1-.64*smoothstep(33,73,abs(skull.x));
        float ridge=smoothstep(41,86,i.ws.y+14*(billow-.5));
        float lip=skull.y+5*(billow-.5);
        float head=lerp(.95,smoothstep(-25,-12,lip),smoothstep(.44,.96,_Glow));
        float cover=ridge*head*width;
        // Hide emissive feelers until the distant thunder. A tilted resting
        // head exposes the upper shell, not the hardware around the eyes.
        float stem=smoothstep(19,32,skull.y);
        float kindle=smoothstep(.39,.89,_Glow);
        cover*=lerp(1,kindle,stem);
        float core=pow(saturate(dot(n,v)),4)*(.46+.54*saturate(n.y+.48));
        half3 ember=lerp(half3(.16,.14,.025),half3(2.26,1.66,.14),core);
        half3 jade=lerp(half3(.029,.032,.046),pigment*(.45+.15*n.y),.69);
        half3 body=lerp(jade,ember,light);
        return half4(SummitVeil(-v,skull,_Altitude,_Glow,sky,mountain,body,cover),1);
    }
    if(_Kind==1){
        float3 local=TransformWorldToObject(i.ws);
        float cap=smoothstep(23,29,abs(local.x));
        float grain=valueNoise(local.xy*float2(3.6,5)+local.z*float2(2,4))*.58+.42*wear.g;
        float2 lip=shellWear(i.uv,grain);
        // Fine mineral pitting stays in object space as the pincers rotate.
        if(dist<16){
            float2 flake=local.xy*float2(32,46)+local.z*float2(-15,31);
            float speck=valueNoise(flake)*.6+valueNoise(flake*3.7)*.4;
            grain+=.62*(speck-.5)*(1-smoothstep(7,16,dist));
        }
        col=lerp(col,half3(.63,.35,.044)*(.28+.29*n.y+.55*grain),cap*.9);
        col*=(.41+1.03*grain)*(1-lip.x*.78);
        col=PlateLight(col,base,i.uv,local,n,v,l.direction,rim,grain,cap,_Glow)*(.97+.26*surface);
        if(_Throb.y>0){
            float vent=abs(frac(local.x*.38+grain*.53+surface*.17)-.5);
            float molten=1-smoothstep(.012,.095,vent);
            float wake=smoothstep(.0,.27,_Throb.y-.71*(1-saturate(axial(i.uv)/30)));
            float vein=pow(1-saturate(vent*24),2)*smoothstep(.22,.74,grain);
            col+=wake*(.25+1.4*_Throb.x)*half3(1.8,.63,.035)*(vein+.12*rim);
            half stone=dot(col,half3(.32,.52,.16));
            half3 crust=stone*half3(2.35,.24,.17)+half3(.105,.009,.008);
            crust+=half3(.96,.15,.025)*(molten+.46*vein)*(.48+1.18*_Throb.x);
            crust+=rim*half3(.4,.19,.08)*(.45+.5*_Throb.x);
            col=lerp(col,crust,wake);
        }
        if(_Throb.w>.5){
            float edge=-lesion(i.uv,dist<22);
            clip(edge);
            // Fractures branch out from the actual wound lip.
            float2 faultUV=float2(i.uv.x*48,axial(i.uv)*2.5);
            float vein=abs(frac(valueNoise(faultUV*.58)*2.6+grain*.24)-.5);
            float crack=(1-smoothstep(.015,.065,vein))*(1-smoothstep(.05,.43,edge));
            col*=lerp(.24+.76*smoothstep(.008,.083,edge),.045,crack);
            col+=half3(.68,.29,.082)*(1-smoothstep(0,.018,edge));
        }
        // Sky pincers and their forearms share chitin and backlight. Carry
        // scratches through the remap but leave combat heat and wounds intact.
        float distant=smoothstep(22,62,i.ws.y)*(1-saturate(_Throb.y));
        float lum=dot(col,half3(.26,.62,.12));
        half3 shellTone=lum*half3(.76,.85,.36)*(.79+.43*grain);
        shellTone+=half3(.19,.104,.038)*rim*(.44+.56*grain);
        col=lerp(col,shellTone,distant);
        mist=lerp(mist,half3(.114,.105,.037),distant);
        haze=.16*smoothstep(20,72,dist);
    }else{
        if(_Kind==3) col=lerp(col,weathered(col,i.uv,wear.g),.59);
        float2 uvFog=float2(i.ws.x*.036+_Time.y*.012,i.ws.y*.19+i.ws.z*.025);
        float layer=valueNoise(uvFog)*.64+valueNoise(uvFog*2.8)*.36;
        haze+=smoothstep(42,98,dist)*(.08+.21*layer-.21*smoothstep(7,35,i.ws.y));
        if(_Kind==0)haze+=.13*smoothstep(49,98,dist);
        mist=lerp(half3(.073,.082,.126),half3(.34,.192,.146),layer);
        bool district=_Kind==0 && dist>52;
        if(_Kind==7 || district || (_Kind!=8 && _WorldSpaceCameraPos.y>16)){
            float2 ridge=i.ws.xz*.021;
            float contour=valueNoise(ridge)*.56+valueNoise(ridge*3.9)*.29+valueNoise(ridge*12)*.15;
            float peak=smoothstep(18,64,i.ws.y+contour*26-10);
            float stratus=valueNoise(ridge*1.22+_Time.y*.014)*.65+valueNoise(ridge*3.6-_Time.y*.021)*.35;
            float shelf=smoothstep(0,26,44+stratus*46-i.ws.y);
            float air=smoothstep(16,72,_WorldSpaceCameraPos.y);
            float veil=shelf*smoothstep(.31,.8,stratus)*air;
            if(_Kind==7 && abs(_Tint.g-.181)<.012 && _Tint.r>.21){
                half3 woodland=lerp(half3(.027,.048,.052),half3(.18,.087,.045),smoothstep(.26,.7,contour));
                half3 crag=lerp(half3(.12,.093,.109),half3(.48,.33,.25),contour);
                col=lerp(woodland,crag,peak)*(.31+.86*l.color*saturate(dot(l.direction,n)))*(.68+.74*wear.g);
            }
            // Project one shallow veil across the full district. A shared
            // field keeps roof lines and forest edges from cutting into fog.
            float outer=smoothstep(60,220,length(i.ws.xz));
            float blend=_Kind==7?1:max(air,district?smoothstep(52,94,dist):0);
            half3 vapor=lerp(half3(.152,.108,.136),half3(.39,.235,.183),stratus);
            mist=lerp(mist,vapor+half3(.085,.06,.056)*veil,blend);
            float depth=.36*smoothstep(28,148,dist)+.26*smoothstep(150,450,dist);
            haze=lerp(haze,min(.72,depth+.11*outer+(.12+.1*outer)*veil),blend);
            col*=1-.23*air*(1-smoothstep(-4,15,i.ws.y));
            base*=1-air*.83;
        }
    }
    if(_GroundCover>.5)
        haze=max(haze,.29*smoothstep(8,34,dist)*(1-smoothstep(.2,2.8,i.ws.y)));
    if(_Kind==3)haze*=.72;
    half3 result=lerp(col,mist,saturate(haze))+base*_Glow*(_Kind==1?0:1);
    if(_Kind==1 && _HuntCloud.w>0)result=cloudBank(result,i.ws,-v,0);
    return half4(result,1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}

