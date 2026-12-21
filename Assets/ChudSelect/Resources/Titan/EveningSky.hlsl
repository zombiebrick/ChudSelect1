 float hash21(float2 p){
     float3 u=frac(p.xyx*.1031);
     u+=dot(u,u.yzx+33.33);
     return frac((u.x+u.y)*u.z);
 }
 float valueNoise(float2 p){
     float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(hash21(k),hash21(k+float2(1,0)),f.x),
                 lerp(hash21(k+float2(0,1)),hash21(k+1),f.x),f.y);
 }
 float4 _HuntMass, _HuntFace;
 // Back the open cheek and jaw with opaque shadow, including at oblique
 // angles during the rage close-up. Apply only to sky, never to the eyes.
 half3 BackSummit(half3 sky,float3 d)
 {
     if(_HuntFace.w<=0)return sky;
     float3 centre=_HuntFace.xyz-_WorldSpaceCameraPos;
     float depth=dot(centre,d);
     if(depth<=0)return sky;
     float3 q=(d*depth-centre)/max(.01,_HuntFace.w);
     float2 p=d.xy*float2(14,55);
     float fog=.73*valueNoise(p)+.27*valueNoise(p*3.4);
     q.y=(q.y+6)*1.23;
     float density=1-smoothstep(34,57,length(q)+8*(fog-.5));
     return lerp(sky,lerp(half3(.004,.008,.012),half3(.044,.043,.039),fog),density);
 }
 // Project a fixed storm bank at the depth of the ridge. Sample the
 // same shelf on both sides of a silhouette so its joins disappear.
 half3 RidgeStorm(half3 colour,float3 ray)
 {
     if(_HuntMass.w<.5 || ray.z<.2)return colour;
     float3 local=_WorldSpaceCameraPos+ray*((_HuntMass.z-_WorldSpaceCameraPos.z)/ray.z)-_HuntMass.xyz;
     float2 p=float2(local.x*.012,(local.y+local.x*.14)*.046);
     float fog=.55*valueNoise(p)+.28*valueNoise(p*2.9)+.17*valueNoise(p*7.4);
     float y=local.y+.14*local.x+42*(fog-.5);
     float skirt=smoothstep(-144,-64,y)*(1-smoothstep(-52,2,y));
     float cap=smoothstep(8,58,y)*(1-smoothstep(56,124,y));
     float extent=1-smoothstep(67,184,abs(local.x)+31*(fog-.5));
     // A dense, broken shelf overlaps the crown and cheek. Keep a
     // narrow gap near eye level even as the mountain rises through it.
     float gap=smoothstep(-40,-18,y)*(1-smoothstep(0,23,y));
     float veil=smoothstep(-136,-64,y)*(1-smoothstep(58,131,y))*(.94-.78*gap);
     float cover=max(veil,saturate(skirt+.86*cap))*extent;
    // Fill the lower shelf immediately below the watching eyes.
    float shelf=smoothstep(-133,-61,y)*(1-smoothstep(-35,-5,y));
    cover=max(cover,.93*shelf*extent);
     half3 storm=lerp(half3(.009,.013,.018),half3(.103,.09,.064),smoothstep(.24,.82,fog));
     // Follow the line of the wrists with rolling cloud. Project in the
     // plane of the ridge so neither arm can silhouette against clear sky.
     if(_HuntMass.w>1){
         float3 north=float3(.333,0,.943);
         float3 delta=_WorldSpaceCameraPos-_HuntMass.xyz;
         float3 ridge=delta-ray*dot(delta,north)/max(.15,dot(ray,north));
         float2 coords=float2(dot(ridge,float3(.943,0,-.333)),ridge.y);
         float2 eddy=coords*float2(.021,.03);
         float billow=.53*valueNoise(eddy)+.29*valueNoise(eddy*2.7)+.18*valueNoise(eddy*6.7);
         float width=abs(coords.x);
         float top=abs(coords.y+12+18*cos(width*.028)+68*(billow-.5));
         float wing=smoothstep(28,81,width)*(1-smoothstep(156,246,width+34*(billow-.5)));
         float surge=wing*(1-smoothstep(23,101,top))*(_HuntMass.w-1);
         half3 smoke=lerp(half3(.006,.009,.013),half3(.096,.077,.052),smoothstep(.27,.86,billow));
         storm=lerp(storm,smoke,saturate(surge*1.6));
         // A wide low cloud shelf across the yellow gaps between the ridge
         // and suspended arms. Its world-space anchor never follows the head.
         float bank=coords.y+16*cos(coords.x*.026)+53*(billow-.5);
         float low=smoothstep(-202,-134,bank)*(1-smoothstep(-74,-24,bank));
         low*=1-smoothstep(139,263,width+32*(billow-.5));
         cover=max(cover,max(surge,.97*low));
         storm=lerp(storm,smoke,.74*low);
     }
     return lerp(colour,storm,cover);
 }
 float4 _HuntFront, _HuntRidge, _HuntVault, _HuntFire;
 float3 HuntClouds(float3 d,float cloud,float bank,float a)
 {
     float trial=_HuntFront.x;
     float t=_Time.y;
     float3 sunInk=_HuntFire.rgb;
     float3 haze=_HuntRidge.rgb;
     float3 sky=lerp(haze,_HuntVault.rgb,smoothstep(.015,.61,d.y));
     float veil=smoothstep(.28,.76,cloud);
     float edge=exp(-abs(cloud-.465)*23);
     float disk=1-a;
     sky*=1-.77*veil;
     sky+=sunInk*(.08+pow(a,10)*.6)*edge;
     if(trial==1 || trial==8)
     {
         // Incandescent seams, with a lower ash ceiling in the night variant.
         float rift=abs(cloud-.49+.035*sin(d.z*9+t*.32));
         sky+=sunInk*(exp(-rift*98)*.8+exp(-rift*18)*.25)*(1-smoothstep(.11,.42,d.y));
         if(trial==8)sky*=.28+.72*exp(-abs(d.y-.14)*8);
     }
     if(trial==2 || trial==5 || trial==7)
     {
         // The bell's wave refracts in the mist. Red shears across the sun.
         float band=d.y+.042*bank;
         if(trial==2)sky+=sunInk*.14*pow(saturate(cos(61*band-t*.82)),5);
         if(trial==5)sky*=.35+.65*smoothstep(.02,.04,abs(band+d.x*.32-.29));
         if(trial==7)sky+=sunInk*.28*pow(saturate(cos(46*sqrt(2*disk)+t*.5)),12)*pow(a,6);
     }
     if(trial==4)
     {
         float vx=d.x+.22+.16*d.y+.073*(bank-.8)+.02*valueNoise(d.xy*92);
         float sheet=pow(saturate(.5+.5*cos(t*1.56)),9);
         sky+=sunInk*(.24+.76*sheet)*(exp(-abs(vx)*490)*2+exp(-abs(vx)*20)*.4);
     }
     if(trial==6 || trial==9)
     {
         float wave=d.y-(trial==6?.29:.13)+.074*sin(d.x*9+d.z*3+t*.25)+.043*bank;
         float fringe=valueNoise(float2(d.x*132+t*.4,d.z*47));
         sky+=lerp(sunInk,float3(.29,.11,.61),smoothstep(.014,.14,wave))
              *exp(-abs(wave)*(wave>0?10:64))*(.24+.65*fringe);
     }
     if(trial==3 || trial==8)
     {
         float2 uv=d.xy*float2(117,76)+float2(t*.47,-t*.98);
         float roll=hash21(floor(uv));
         sky+=sunInk*step(.946,roll)*exp(-length(frac(uv)-.5)*15)*2;
     }
     float scale=trial==5?.007:trial==10?.005:.00072;
     float halo=exp(-abs(disk-scale)*690)*.75+pow(a,80)*.23;
     float core=1-smoothstep(scale*.9,scale,disk);
     sky+=sunInk*(halo+core*1.15)*(1-.52*veil);
     if(trial==10)sky=lerp(sky,float3(.013,.008,.02),core);
     return lerp(haze*.53,sky,smoothstep(-.025,.15,d.y));
 }
 half4 EveningSky(float3 ray)
 {
     float3 d=normalize(ray);
     float wind=_HuntMass.w>.5?0:_Time.y;
     float2 p=d.xz*(5.4/(.18+abs(d.y)))+float2(wind*.012,0);
     if(_HuntFront.x>0)p.x+=wind*.012*(_HuntFront.y-1);
     // Below the horizon look across cloud tops. Use camera translation
     // for parallax during the climb and the return through the cloud bank.
     if(_HuntMass.w<.5)p+=smoothstep(12,90,_WorldSpaceCameraPos.y)*_WorldSpaceCameraPos.xz*.019;
     float2 uv=float2(d.x*3,d.y*13)+float2(wind*.008,0);
     float bank=valueNoise(uv)+.48*valueNoise(uv*2.3)+.24*valueNoise(uv*5.5);
     float cloud=0;
     float weight=.52;
     [unroll] for(int k=0;k<6;k++){
         cloud+=weight*valueNoise(p);
         p=mul(float2x2(1.64,-1.23,1.23,1.64),p)+1.7;
         weight*=.51;
     }
     cloud=lerp(cloud,bank*.58,.34);
     Light sun=GetMainLight();
     float a=saturate(dot(d,sun.direction));
     if(_HuntFront.x>0)return half4(RidgeStorm(BackSummit(HuntClouds(d,cloud,bank,a),d),d),1);
     float h=smoothstep(.08,.73,d.y);
     float3 col=lerp(float3(.58,.284,.19),float3(.095,.136,.32),h);
     float3 cloudCol=lerp(float3(.62,.37,.31),float3(.078,.061,.113),smoothstep(.36,.72,cloud));
     col=lerp(col,cloudCol,smoothstep(.32,.52,cloud));
     col+=float3(1,.4,.105)*(pow(a,12)*.12+pow(a,85)*.35+pow(a,900)*.84+smoothstep(.99952,.99978,a)*1.6)*(1-.75*smoothstep(.44,.72,cloud));
     col+=float3(.61,.177,.04)*pow(a,7)*exp(-abs(cloud-.435)*17);
     float3 floorCol=lerp(float3(.09,.085,.131),float3(.8,.409,.25),smoothstep(.27,.68,cloud));
     floorCol+=float3(.72,.49,.33)*smoothstep(.53,.74,cloud);
     float3 horizon=lerp(float3(.49,.28,.24),floorCol,smoothstep(.02,.25,-d.y));
     return half4(RidgeStorm(BackSummit(min(float3(1.32,1.12,1.05),lerp(horizon,col,smoothstep(.04,.33,d.y))),d),d),1);
 }
