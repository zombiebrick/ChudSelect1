import * as T from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {unzlibSync} from 'fflate'
import relics from '../../flood/relics.glb'
import {ground} from './coveHeight.js'

const {min,max,PI,sin,cos,hypot,floor,atan2}=Math,TAU=PI*2
const random=i=>{const n=sin(i*713.41+43.517)*7334.169;return n-floor(n)}
const V=T.Vector3
const up=new V(0,1,0),rot=new T.Quaternion(),temp=new V(),mat4=new T.Matrix4(),color=new T.Color()
const foam=0xc5faff,surf=0x29dcff,mint=0x50ffa8,core=0xff8626
const vert=`
 varying vec2 P;
 uniform vec2 dims;
 void main(){
  P=uv*dims;
  gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
 }`
// Signed distance to the exact line capsule or disk tested by the server.
// Fine meshes follow the same terrain function as the playable surface.
const frag=`
 varying vec2 P;
 uniform vec2 dims;
 uniform float radius,len,clockTime,charge,mode;
 void main(){
  vec2 p=P-dims*.5;
  vec2 delta=p-vec2(0.,clamp(p.y,-len*.5,len*.5));
  float d=length(delta);
  float edge=radius-d;
  if(edge<-.19)discard;
  float a=atan(delta.x,delta.y);
  float rim=1.-smoothstep(.035,.14,abs(edge));
  float arc=step(.37,fract((len>0.?p.y*.38:a*2.546)+clockTime*.71));
  float dots=arc*(1.-smoothstep(.02,.095,abs(edge-.29)));
  float line=1.-smoothstep(.014,.09,abs(d-charge*radius));
  float band=smoothstep(.0,.74,1.-abs(d-charge*radius));
  float shade=.5+.5*sin(14.*clockTime);
  float wake=1.-smoothstep(0.,.04,abs(fract((p.y-abs(p.x)*.73)*.22-clockTime*2.)-.5));
  vec3 tint=mode<.5?vec3(1.,.055,.016):mode<1.5?vec3(.02,.74,1.):mode<2.5?vec3(.01,1.,.46):vec3(1.,.29,.017);
  float lum=rim+.68*dots+.68*line+.35*band;
  if(len>0.)lum+=wake*.54;
  vec3 col=tint*(.75+lum)+vec3(.57)*pow(rim,5.)+.32*line;
  float alpha=.12+.13*charge+.82*lum;
  if(mode<.5)alpha+=.08+.18*charge*shade;
  if(edge<0.)col*=.31;
  gl_FragColor=vec4(col,min(1.,alpha));
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
 }`
export function flood(scene,opts={}){
 const root=new T.Group()
 root.name='Tide | surf and warnings'
 scene.add(root)
 const low=!!opts.lite
 const props=[],tells=[],resources=new Set()
 let propIndex=0,tellIndex=0,bank=null,closed=false
 const own=res=>{resources.add(res);return res}
 const collect=g=>g.traverse(n=>{if(n.isMesh){own(n.material);own(n.geometry)}})
 new GLTFLoader().parseAsync(unzlibSync(relics).buffer,'').then(({scene:g})=>{
  collect(g)
  if(closed){for(const r of resources)r.dispose();resources.clear();return}
  bank=g
 }).catch(e=>console.warn('Tide props',e))
 function prop(id,x,y,z,scale,yaw){
  if(!bank)return
  const index=propIndex++
  let o=props[index]
  if(o?.name!==id){
   o?.removeFromParent()
   o=props[index]=bank.getObjectByName(id).clone()
   o.traverse(n=>{if(n.isMesh)n.castShadow=id==='Hatch'})
   root.add(o)
  }
  o.visible=true;o.position.set(x,y,z);o.scale.setScalar(scale);o.rotation.y=yaw
 }
 function tell(x,z,r,mode,f,t,X=x,Z=z){
  const len=hypot(X-x,Z-z),ix=tellIndex++
  let o=tells[ix]
  if(!o){
   const geom=own(new T.PlaneGeometry(1,1,14,low?18:32))
   const uniforms={dims:{value:new T.Vector2()},radius:{value:r},len:{value:len},clockTime:{value:t},charge:{value:f},mode:{value:mode}}
   const mat=own(new T.ShaderMaterial({uniforms,vertexShader:vert,fragmentShader:frag,transparent:true,side:T.DoubleSide,depthWrite:false,forceSinglePass:true}))
   o=tells[ix]=new T.Mesh(geom,mat)
   root.add(o);o.frustumCulled=false
  }
  o.visible=true;o.renderOrder=mode===0?16:14
  const u=o.material.uniforms
  u.clockTime.value=t;u.charge.value=f;u.mode.value=mode
  const key=[x,z,X,Z,r].join(',')
  if(o.key===key)return
  o.key=key;u.radius.value=r;u.len.value=len
  const {position,uv}=o.geometry.attributes
  const width=r*2+.43,height=width+len
  u.dims.value.set(width,height)
  const dx=len?(X-x)/len:0,dz=len?(Z-z)/len:1
  for(let j=0;j<position.count;j++){
   const a=(uv.getX(j)-.5)*width,b=(uv.getY(j)-.5)*height
   const px=(x+X)/2+a*dz+b*dx,pz=(z+Z)/2-a*dx+b*dz
   position.setXYZ(j,px,.128+ground(px,pz),pz)
  }
  position.needsUpdate=true
 }
 function pool(geometry,n,opacity,glow=false){
  const material=own(new T.MeshBasicMaterial({transparent:true,opacity,depthWrite:false,blending:glow?T.AdditiveBlending:T.NormalBlending,fog:false}))
  const o=own(new T.InstancedMesh(own(geometry),material,n))
  o.frustumCulled=false;o.renderOrder=glow?12:10;o.count=0
  root.add(o);o.instanceMatrix.setUsage(T.DynamicDrawUsage)
  return o
 }
 const pearl=pool(new T.OctahedronGeometry(.5),low?900:2600,.86)
 const stream=pool(new T.CylinderGeometry(.5,.5,1,8),750,.53)
 const light=pool(new T.CylinderGeometry(.5,.5,1,6),low?960:2100,.61,true)
 const halo=pool(new T.CylinderGeometry(.5,.5,1,32,1,true),116,.21,true)
 function put(pool,x,y,z,w,h,d,c,q=null){
  if(pool.count>=pool.instanceMatrix.count)return
  if(!q)rot.identity()
  mat4.compose(temp.set(x,y,z),q||rot,scaleVec.set(w,h,d))
  pool.setMatrixAt(pool.count,mat4);pool.setColorAt(pool.count++,color.setHex(c))
 }
 const scaleVec=new V()
 function line(pool,a,b,w,c){
  temp.subVectors(b,a);const d=temp.length()
  if(d<.001)return
  rot.setFromUnitVectors(up,temp.normalize())
  put(pool,(a.x+b.x)/2,(a.y+b.y)/2,(a.z+b.z)/2,w,d+w*.37,w,c,rot)
 }
 function spray(x,y,z,r,height,t,seed=0,count=36,c=foam){
  for(let j=0;j<(low?count*.54:count);j++){
   const f=(random(j+12)+t*(.69+.51*random(j+13)))%1
   const a=seed+2.4*j,d=r*f*(.54+random(j)*.7)
   const h=height*(.25+.85*random(j*7)),s=(1-f)*(.13+.39*random(j+5))*min(1.8,.55+r/7)
   const p=new V(x+cos(a)*d,y+4*h*f*(1-f),z+sin(a)*d)
   const tail=new V(cos(a)*.24,h*(1-2*f)*.19,sin(a)*.24)
   line(j%3?pearl:light,p,p.clone().sub(tail),s,j%3?c:surf)
  }
 }
 function circle(x,y,z,r,t,c,width,vertical=0,angle=0){
  const n=low?24:46
  let prev
  for(let i=0;i<=n;i++){
   const a=i*TAU/n+t
   const p=vertical?new V(x+r*cos(a)*cos(angle),y+r*sin(a),z-r*cos(a)*sin(angle)):new V(x+r*cos(a),y,z+r*sin(a))
   if(i&&(!vertical||i%6))line(light,prev,p,width,c)
   prev=p
  }
 }
 function jet(start,end,r,t){
  const axis=end.clone().sub(start).normalize()
  const nx=new V().crossVectors(axis,up).normalize(),ny=new V().crossVectors(axis,nx)
  const point=(f,a,R)=>{
   const p=start.clone().lerp(end,f)
   p.y+=sin(PI*f)*2.7
   return p.addScaledVector(nx,cos(a)*R).addScaledVector(ny,sin(a)*R)
  }
  const segments=low?15:26
  for(let j=0;j<(low?4:7);j++){
   let last
   for(let i=0;i<=segments;i++){
    const f=i/segments,a=TAU*j/5+f*10-t*11
    const q=point(f,a,j===0?0:r*(.34+.25*f))
    if(i)line(j===1?light:stream,last,q,j===0?r*1.36:r*(.18+.15*cos(a+f*27)),j===0?0x008eef:j%3?foam:surf)
    last=q
   }
  }
  for(let j=0;j<(low?48:118);j++){
   const f=(random(j)+t*(1.2+.66*random(j+8)))%1,a=j*3.48+3*t
   const R=r*(.48+random(j+2)*f)
   line(pearl,point(f,a,R),point(max(0,f-.034),a,R),r*.084,foam)
  }
 }
 function update(s,dt,t,model){
  if(!s.tide)return
  const {pads=[],eggs=[],heals=[],hazards=[]}=s.tide
  const boss=s.units.find(v=>v.boss)
  tellIndex=propIndex=pearl.count=stream.count=light.count=halo.count=0
  for(const {x,z} of pads){
   const y=ground(x,z)
   prop('Vent',x,y+.07,z,2,t*.24)
   tell(x,z,2.6,1,(t*1.2)%1,t)
   put(halo,x,y+2,z,3,4,3,0x258dff)
   for(let i=0;i<3;i++){
    const a=t*.7+i*TAU/3,h=y+1.3+.68*sin(t*4)+i*.055
    const p=new V(x+1.05*cos(a),h+1,z+1.05*sin(a))
    for(const k of [-1,1])line(light,p,new V(p.x+k*.62*sin(a),h,p.z-k*.62*cos(a)),.19,surf)
   }
   spray(x,y,z,1.27,4.1,t,3,21)
  }
  for(const {x,z,time} of heals){
   const y=ground(x,z),h=y+1.65+.19*sin(t*4)
   prop('Pulse',x,y+.59,z,.63,t*1.5)
   tell(x,z,2.4,2,(t*.88)%1,t)
   put(halo,x,y+1,z,2,2,2,mint)
   for(let j=0;j<3;j++)put(light,x,h,z,j===0?1.17:.3,j===1?1.17:.3,j===2?1.17:.3,mint)
   for(let j=0;j<9;j++)put(pearl,x+sin(j*2.4+t),y+((j*.61+t)%2.55),z+cos(j*2.4+t),.083,.19,.083,mint)
  }
  for(const {x,z,time,breed} of eggs){
   const y=ground(x,z)
   prop('Hatch',x,y,z,1+.065*sin(7*t),.14*sin(t*12)+x)
   tell(x,z,1.65,3,max(0,min(1,1-time/7.5)),t)
   const n=1+(breed||0)
   for(let j=0;j<n;j++){
    const a=j*TAU/n+1.9*t
    put(light,x+.56*cos(a),y+2.85+.15*cos(4*t),z+.56*sin(a),.23,.55,.23,[0xff5726,0x84e8ff,0xf3a1ff][n-1])
   }
   if(time<1.2)spray(x,y,z,1.36,2.81,t,x,15,core)
  }
  if(boss){
   const {x,z,yaw,act,progress:f,exposed}=boss
   const mouth=model?.getObjectByName?.('Crown')?.localToWorld(new V(0,-.7,8.2))||new V(x+9*sin(yaw),25.3,z+9*cos(yaw))
   if(exposed>0){
    const {x:bx,y:by,z:bz}=model?.getObjectByName?.('Heart')?.localToWorld(new V(0,0,2.64))||new V(x+9*sin(yaw),17,z+9*cos(yaw))
    circle(bx,by,bz,2.5,t,core,.39,1,yaw)
    circle(bx,by,bz,3.1+.22*sin(7*t),-t,0xffcf4b,.13,1,yaw)
   }
   if(['entry','molt','death'].includes(act)){
    const death=act==='death',h=sin(f*PI)
    for(let j=0;j<8;j++){
     const a=j*PI/4,d=12+4*sin(t*3+j)
     spray(x+d*cos(a),0,z+d*sin(a),9,22*h,t*.92,j,49,death?0xffd48e:foam)
    }
    for(let j=0;j<3;j++){
     const q=(f*3+j/3)%1,r=8+38*q
     circle(x,1.11+.47*sin(t*4),z,r,t*.22,death?core:surf,.64*(1-q))
     put(halo,x,1,z,r*2,3*(1-q),r*2,death?core:surf)
    }
   }
   for(const h of hazards){
    const {type,x,z,r,left,duration,linger}=h
    const aimed=type==='jet'||type==='sweep'
    const X=aimed?h.X:x,Z=aimed?h.Z:z
    const pct=left>0?1-left/max(.001,duration):-left/max(.001,linger)
    const y=ground(X,Z)+.14
    tell(x,z,r,left>0?0:1,min(1,max(0,pct)),t,X,Z)
    if(left>0){
     put(halo,X,y+.29,Z,2*r,.64,2*r,0xff4315)
     if(aimed)spray(mouth.x,mouth.y,mouth.z,2.6,2,t,7,12)
     if(type==='rain'){
      const high=23*(1-pct)+.8
      put(stream,x,y+high,z,1.18,3.75,1.18,0x2fbeff)
      put(light,x,y+high+2,z,.44,6,.44,foam)
     }
    }else{
     if(aimed){
      const distance=max(.1,hypot(X-x,Z-z)),dx=(X-x)/distance,dz=(Z-z)/distance
      const tx=x+dx*min(18,distance),tz=z+dz*min(18,distance)
      jet(mouth,new V(tx,ground(tx,tz),tz),r,t)
      spray(tx,ground(tx,tz),tz,r*1.66,6,t,tx,83)
      // The stream runs along the whole ground capsule, through the arena edge.
      for(let j=-1;j<=1;j++){
       let prev
       for(let i=0;i<=40;i++){
        const f=i/40,off=r*(.53*j+.18*sin(f*24+j-t*9))
        const px=x+dx*f*distance+dz*off,pz=z+dz*f*distance-dx*off
        const p=new V(px,ground(px,pz)+.32+.19*sin(i+8*t),pz)
        if(i)line(stream,prev,p,r*(j?.43:.68),j?surf:0x0868b4)
        if((i+j)%3===0)spray(px,p.y,pz,.97,1.63,t,i,5)
        prev=p
       }
      }
      continue
     }
     spray(X,y,Z,r*1.4,r*1.16+2,t,X,aimed?88:51)
     const rad=r*(.23+.78*min(1,pct))
     circle(X,y+.39,Z,rad,t,surf,.36)
     put(halo,X,y+.31,Z,rad*2,1.6,rad*2,surf)
    }
   }
  }
  for(let j=tellIndex;j<tells.length;j++)tells[j].visible=false
  for(let j=propIndex;j<props.length;j++)props[j].visible=false
  for(const o of [pearl,stream,light,halo]){
   o.instanceMatrix.needsUpdate=true
   if(o.instanceColor)o.instanceColor.needsUpdate=true
  }
 }
 return {update,dispose(){
  closed=true;scene.remove(root)
  for(const r of resources)r.dispose()
  resources.clear()
 }}
}
