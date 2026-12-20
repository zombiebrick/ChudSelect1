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
 half4 EveningSky(float3 ray)
 {
     float3 d=normalize(ray);
     float2 p=d.xz*(5.4/(.18+abs(d.y)))+float2(_Time.y*.012,0);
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
