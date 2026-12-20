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
     float2 p=d.xz*(5.4/(.18+abs(d.y)))+float2(_Time.y*.012,0);
     if(_HuntFront.x>0)p.x+=_Time.y*.012*(_HuntFront.y-1);
     // Below the horizon look across cloud tops. Use camera translation
     // for parallax during the climb and the return through the cloud bank.
     p+=smoothstep(12,90,_WorldSpaceCameraPos.y)*_WorldSpaceCameraPos.xz*.019;
     float2 uv=float2(d.x*3,d.y*13)+float2(_Time.y*.008,0);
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
     if(_HuntFront.x>0)return half4(HuntClouds(d,cloud,bank,a),1);
     float h=smoothstep(.08,.73,d.y);
     float3 col=lerp(float3(.58,.284,.19),float3(.095,.136,.32),h);
     float3 cloudCol=lerp(float3(.62,.37,.31),float3(.078,.061,.113),smoothstep(.36,.72,cloud));
     col=lerp(col,cloudCol,smoothstep(.32,.52,cloud));
     col+=float3(1,.4,.105)*(pow(a,12)*.12+pow(a,85)*.35+pow(a,900)*.84+smoothstep(.99952,.99978,a)*1.6)*(1-.75*smoothstep(.44,.72,cloud));
     col+=float3(.61,.177,.04)*pow(a,7)*exp(-abs(cloud-.435)*17);
     float3 floorCol=lerp(float3(.09,.085,.131),float3(.8,.409,.25),smoothstep(.27,.68,cloud));
     floorCol+=float3(.72,.49,.33)*smoothstep(.53,.74,cloud);
     float3 horizon=lerp(float3(.49,.28,.24),floorCol,smoothstep(.02,.25,-d.y));
     return half4(min(float3(1.32,1.12,1.05),lerp(horizon,col,smoothstep(.04,.33,d.y))),1);
 }
