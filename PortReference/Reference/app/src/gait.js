// Track heel contacts in world space. The phase follows path length, so a
// wall, root, slow, or backstep changes the feet on the same frame as the body.
const {sin,cos,hypot,min,max,PI}=Math
const sat=x=>max(0,min(x,1))
const mix=(a,b,t)=>a+(b-a)*t
const ease=x=>x*x*(3-2*x)
export function stride(o,u,dt,sound,mode){
 const a=o.a,rat=u.hero==='rat',iron=u.hero==='kaiser',veg=u.hero==='pickle'
 if(!rat&&!iron&&!veg&&u.hero!=='burger'&&!u.human){a.gait=o.walk=null;return}
 let g=o.walk??={cycle:.14,legs:{},moving:false,x:u.x,z:u.z,dx:0,dz:1,speed:0}
 const x=u.x,z=u.z,dx=x-g.x,dz=z-g.z,d=hypot(dx,dz)
 g.x=x;g.z=z
 if(u.dead||u.y>.02||u.glider||d>3||u.push||u.air){o.walk=a.gait=null;return}
 const moving=d>.0002
 if(moving){g.dx=dx/d;g.dz=dz/d;g.hold=.048}
 else g.hold=max(0,(g.hold||0)-dt)
 const c=cos(o.yaw),s=sin(o.yaw)
 const speed=min(17,hypot(u.vx||0,u.vz||0)||d/max(.001,dt))
 g.speed=mix(g.speed,g.hold?speed:0,1-Math.exp(-dt*19))
 // Keep the planted point in world metres, then convert back to rig space.
 const scale=veg?Math.max(1,o.body?.getObjectByName('Growth')?.scale.x??(u.broc?3:1)):1
 const bulk=sat((scale-1)/2)
 if(veg&&Math.abs(scale-(g.scale||scale))>.08)g.legs={}
 g.scale=scale
 // Slow drags keep one sole down. A fast run can have a flight phase.
 const shuffle=veg?(a.shuffle||0):0
 const length=veg?scale*(1.6-.27*shuffle+.95*sat((g.speed/scale-4)/6)+.54*sat((g.speed/scale-10)/4)):(rat?3.18:iron?3.52:3.38)*(.61+.39*sat(g.speed/10)+.23*sat((g.speed-10)/4))
 const reach=veg?scale*(.405-.07*shuffle+.032*bulk+.05*sat((g.speed/scale-4)/6)):(rat?.355:iron?.403:.475)*(.71+.29*sat(g.speed/8))
 const contact=min(.51,2*reach/length)
 if(!g.hold&&!a.move){a.gait=null;return}
 if(!g.moving&&moving){g.cycle=0;g.legs={}}
 g.moving=!!g.hold
 g.cycle+=d/length
 const wt=sat(a.move*1.6)
 a.gait=g
 g.phase=(.5-contact*.5+g.cycle)*2*PI
 g.weight=wt
 for(let side of [-1,1])for(let rear=0;rear<=(rat?1:0);rear++){
  const key=rear?side*2:side
  const leg=g.legs[key]??={x:0,z:0,lift:0}
  const phase=(g.cycle+(side<0?.5:0)+rear*.5)%1
  const stance=phase<contact
  const px=side*(rat?(rear?.375:.305):iron?.258:veg?.217+.112*bulk+.093*shuffle:.18),pz=rat?(rear?(a.sprint?-.813:-.32):.536):side*.052*shuffle
  const bx=x+scale*(px*c+pz*s),bz=z+scale*(-px*s+pz*c)
  const f=sat((phase-contact)/(1-contact)),rise=sin(PI*f)
  let tx=bx,tz=bz
  if(stance&&g.hold){
   if(!leg.down){
    const ahead=reach-phase*length
    leg.wx=bx+g.dx*ahead;leg.wz=bz+g.dz*ahead
    if((rat&&!a.sprint?rear:!rear)&&moving&&!u.dig&&!u.escape)sound(u,leg.wx,leg.wz,side,mode)
   }
   tx=leg.wx;tz=leg.wz
  }else if(g.hold){
   const along=-reach+2*reach*ease(f)-(.112-.085*shuffle)*scale*sin(f*2*PI)
   tx+=along*g.dx+side*scale*.067*c*rise;tz+=along*g.dz-side*scale*.067*s*rise
  }
  leg.down=stance&&!!g.hold
  const k=g.hold?1:1-Math.exp(-dt*22)
  leg.x=mix(leg.x*scale,(tx-bx)*c-(tz-bz)*s,k)
  leg.z=mix(leg.z*scale,(tx-bx)*s+(tz-bz)*c+(veg?pz*scale:0),k)
  const limit=min(1,(reach+.13)/max(.001,hypot(leg.x,leg.z)))
  leg.x*=limit/scale;leg.z*=limit/scale
  leg.lift=mix(leg.lift,(rat?.226:veg?.219-.035*bulk-shuffle*(side>0?.07:.122):.354)*rise*(1.28-.59*f),k)
  leg.pitch=(veg?.54:1)*rise*(.86-1.24*f)*(s*g.dx+c*g.dz)
  leg.px=px;leg.baseZ=veg?0:pz
 }
}
