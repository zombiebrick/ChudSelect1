import {bladeYaw} from './shuffle.js'
import * as T from 'three'
const V=(...a)=>new T.Vector3(...a),Q=()=>new T.Quaternion()
const {sin,cos,PI}=Math
const up=V(0,1,0),Y=0xf4ff61,green=0x80ff23
const bend=new T.Euler(0,0,0,'YXZ')
const smooth=T.MathUtils.smoothstep
// Solve each arm in the stalk's own space. Cancel the stretch on the child
// joint so changing the reach never changes the fist or weapon size.
// Counteract transverse bulging from the joint stretch without moving the grip.
const slim=new WeakMap()
function fibre(mesh,axis,stretch){
 if(!mesh.morphTargetInfluences)return
 mesh.morphTargetInfluences[0]=Math.min(.83,Math.max(0,(1-1/stretch)*1.55))
}
function prepare(mesh,axis){
 let g=slim.get(mesh.geometry)
 if(!g){
   g=mesh.geometry.clone()
   const pos=g.attributes.position,thin=pos.clone(),v=V(),a=axis.clone().normalize()
   for(let i=0;i<pos.count;i++){
     v.fromBufferAttribute(pos,i)
     const t=v.dot(a)
     v.multiplyScalar(.43).addScaledVector(a,.57*t)
     thin.setXYZ(i,v.x,v.y,v.z)
   }
   g.morphAttributes.position=[thin];slim.set(mesh.geometry,g)
 }
 mesh.geometry=g;mesh.updateMorphTargets()
}
function reach(n,s,goal,orient,weight,beast){
 const arm=n['Arm'+s],elbow=n['Glove'+s],fist=n['Fist'+s],B=n.Body
 const inv=B.quaternion.clone().invert()
 if(!beast){
   const pin=(s===1?V(.253,.026,.229):V(-.308,.03,-.096)).applyQuaternion(inv)
   arm.position.lerp(pin,weight)
 }
 const d=goal.clone().sub(B.position).applyQuaternion(inv).divide(B.scale).sub(arm.position)
 const L=d.length(),axis=d.clone().normalize()
 const pole=beast?V(s,.04,.27):V(-.47,-.14,-1).applyQuaternion(inv)
 pole.addScaledVector(axis,-pole.dot(axis)).normalize()
 const a=elbow.position.length(),b=fist.position.length()
 const k=Math.max(beast?1.49:1,L/(a+b)*1.026),h=(L*L+(a*a-b*b)*k*k)/(2*L)
 const first=axis.clone().multiplyScalar(h).addScaledVector(pole,Math.sqrt(Math.max(0,(a*k)**2-h*h)))
 const second=axis.multiplyScalar(L).sub(first)
 // The left shoulder leads. The elbow must pass the chest before the
 // forearm turns back around Sloan’s right flank, even when backpedalling.
 if(s===1&&!beast){
   const guide=V(-.465,-.18,.306).applyQuaternion(inv).sub(arm.position)
   const cross=smooth(-goal.z,.015,.14)
   first.lerp(guide,cross)
   second.copy(d).sub(first)
 }
 const upper=first.length()/a,lower=second.length()/b
 const A=Q().setFromUnitVectors(elbow.position.clone().normalize(),first.normalize())
 const E=Q().setFromUnitVectors(fist.position.clone().normalize(),second.normalize())
 arm.quaternion.slerp(A,weight)
 elbow.quaternion.slerp(A.clone().invert().multiply(E),weight)
 fist.quaternion.slerp(E.invert().multiply(inv).multiply(orient),weight)
 const stretch=1+(upper-1)*weight,endScale=1+(lower-1)*weight
 arm.scale.setScalar(stretch);elbow.scale.setScalar(endScale/stretch);fist.scale.setScalar(1/endScale)
 if(!beast){
   fibre(arm,elbow.position,stretch);fibre(elbow,fist.position,endScale)
 }
 if(beast){
   n['Bicep'+s].scale.multiplyScalar(1-.3*weight)
   n['Wrist'+s].scale.multiplyScalar(1-.14*weight)
 }
}
const rods=new T.CylinderGeometry(1,1,1,7),seeds=new T.IcosahedronGeometry(1,1)
const wrap=new T.MeshStandardMaterial({color:0x446720,roughness:.75})
const sprout=new T.MeshStandardMaterial({color:0x8bc83e,roughness:.71})
const leaf=new T.SphereGeometry(1,7,5)
const verts=leaf.attributes.position
for(let i=0;i<verts.count;i++){
 const x=verts.getX(i),y=verts.getY(i)
 verts.setXYZ(i,x*(1-.45*Math.abs(y)),y,.19*verts.getZ(i)+y*y*.28)
}
leaf.computeVertexNormals()
const light=new T.MeshBasicMaterial({color:0xc5ff54})
function batch(parent,geo,mat,num){
 const mesh=new T.InstancedMesh(geo,mat,num)
 mesh.frustumCulled=false;parent.add(mesh);return mesh
}
const pivot=new T.Object3D()
function draw(mesh,i,p,r,end){
 pivot.position.copy(p)
 pivot.scale.setScalar(r)
 if(end){
   const v=end.clone().sub(p)
   pivot.position.lerp(end,.5);pivot.scale.y=v.length()+.008
   pivot.quaternion.setFromUnitVectors(up,v.normalize())
 }
 pivot.updateMatrix();mesh.setMatrixAt(i,pivot.matrix);mesh.instanceMatrix.needsUpdate=true
}
function heartRig(n){
 for(const s of [-1,1]){
   prepare(n['Arm'+s],n['Glove'+s].position)
   prepare(n['Glove'+s],n['Fist'+s].position)
 }
 const group=new T.Group()
 n.Growth.add(group)
 n.PulseHeart.material=n.PulseHeart.material.clone()
 return {group,wire:batch(group,rods,wrap,48),leaves:batch(group,leaf,sprout,16),beads:batch(group,seeds,light,6),phase:0,ends:[]}
}
export function pump(r,a,u,base,drag,phase,elapsed){
 const n=r.n
 if(!n.PulseHeart)return
 const f=r.flow??=heartRig(n),sword=n.FloretCaster,B=n.Body
 f.group.visible=base
 const time=a.time,anger=(u?.rage||0)/100
 f.phase+=Math.min(.1,a.dt||.016)*(1.11+anger*.84+(base?0:.69))
 const beat=f.phase%1
 f.beat=Math.exp(-((beat-.12)**2)*180)+.59*Math.exp(-((beat-.34)**2)*290)
 f.ends.length=0
 if(base){
  const yaw=bladeYaw,h=.97-.12*a.move+.034*sin(phase*2)-.18*(a.duck||0)
  const mount=V(-.832-.032*a.move,h,-.378-.025*a.move)
  const rot=Q().setFromEuler(bend.set(Math.asin((h-.004)/2.82),yaw,.35,'YXZ'))
  const hand=mount.clone().sub(sword.position.clone().applyQuaternion(rot))
  for(const side of [-1,1]){
    const target=hand.clone()
    if(side===1)target.add(V(0,0,-.202).applyQuaternion(rot))
    reach(n,side,target,rot,drag,false)
  }
  sword.quaternion.slerp(Q().identity(),drag)
  // During the cut follow the second grip with the free hand.
  if(drag<1){
    sword.updateWorldMatrix(true,false)
    const q=Q();sword.getWorldQuaternion(q)
    const local=n.Growth.getWorldQuaternion(Q()).invert().multiply(q)
    reach(n,1,n.Growth.worldToLocal(sword.localToWorld(V(0,-.03,-.245))),local,1-drag,false)
  }
  const heart=n.PulseHeart
  heart.scale.setScalar(1+.29*f.beat+.12*anger)
  heart.material.emissive.setHex(0x8dbf11).multiplyScalar(.024+.19*f.beat)
  for(const s of [-1,1]){
    const start=n.Growth.worldToLocal(heart.localToWorld(V(.066*s,.08,-.03)))
    const end=n.Growth.worldToLocal(n['Jack'+s].localToWorld(V(0,0,-.084)))
    const path=new T.CubicBezierCurve3(start,start.clone().add(V(.28*s,-.12,-.34)),end.clone().add(V(.36*s,-.17+.08*sin(time*6+s),-.48)),end)
    const vine=t=>path.getPoint(t).addScaledVector(V(sin(19*t+s),.4*cos(8*t),cos(19*t+s)),.068*sin(PI*t))
    let prev=start
    for(let i=0;i<24;i++){
      const next=vine((i+1)/24)
      draw(f.wire,i+(s>0?24:0),prev,.021+.014*(.5+.5*cos(i*.54))+f.beat*.005,next)
      if(i%3===1){
        const dir=(i%2?1:-1)*s,size=.058+.046*sin(PI*i/24)
        pivot.position.copy(next).add(V(dir*size*.47,size*.5,-.023))
        pivot.rotation.set(.32*sin(i+time*3),i*.29,-dir*.9)
        pivot.scale.set(.42*size,size,size)
        pivot.updateMatrix();f.leaves.setMatrixAt(Math.floor(i/3)+(s>0?8:0),pivot.matrix)
      }
      prev=next
    }
    f.leaves.instanceMatrix.needsUpdate=true
    for(let i=0;i<3;i++)draw(f.beads,i+(s>0?3:0),vine((1+beat-i*.022)%1),.043-i*.006)
  }
  f.ends.push(sword.localToWorld(V(0,0,2.82)))
  f.core=heart.getWorldPosition(V())
 }else{
  const dragging=smooth(elapsed,.88,1.55)*(1-smooth(a.air||0,.01,.54))
  let swing=0
  if(u?.mower||u?.finish)swing=1
  else if(a.attack<1)swing=smooth(a.attack,0,.22)*(1-smooth(a.attack,.68,1))
  else if(a.skill==='five')swing=1-smooth(a.cast,.64,1)
  const w=dragging*(1-swing)
  B.scale.y+=(1-B.scale.y)*w
  for(const s of [-1,1]){
    const claw=n['Talons'+s],wave=sin(phase+s*PI/2)*a.move
    const rot=Q().setFromEuler(bend.set(.32+.09*wave,s*(PI-.29),0,'YXZ'))
    const offset=V(.015*s,-.362,.613).multiplyScalar(claw.scale.x).add(claw.position).applyQuaternion(rot)
    const target=V(s*(1.21+.08*wave),.003,-1.84+.21*wave).sub(offset)
    reach(n,s,target,rot,w,true)
    for(const i of [-1,0,1])f.ends.push(claw.localToWorld(V((.015+.277*i)*s,-.362,.613)))
  }
  f.core=B.localToWorld(V(0,.26,-.56))
 }
 return f
}
