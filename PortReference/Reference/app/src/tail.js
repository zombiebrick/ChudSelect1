// The manager orders the skin joints from pelvis to tip. Each spring retains
// its own position and velocity in the world, even while the body rotates.
import {VRMSpringBoneManager} from './spring/VRMSpringBoneManager.ts'
import {Vector3 as V,Matrix3,MathUtils} from 'three'
import {ground} from './coveHeight.js'
const axis=new V(0,0,-1),root=new V(),p=new V(),dir=new V(),delta=new V(),sample=new V()
const {sin,cos,min,max,atan2,asin}=Math,clamp=MathUtils.clamp
const wrap=x=>atan2(sin(x),cos(x))
class Link{
 constructor(bone,index,chain){
  this.bone=bone;this.i=index;this.c=chain;this.dependencies=new Set([bone.parent]);this.colliderGroups=[]
  this.pos=new V();this.velocity=new V()
  this.heading=this.speed=0
 }
 update(dt){
  const {bone:b,c,i}=this,f=(i+1)/18,prev=c.links[i-1]
  const parent=b.parent.matrixWorld
  p.setFromMatrixPosition(b.matrixWorld)
  // A wave of displacement travels down the tail. The early springs stay
  // near the spine, distal springs continue moving after the hips stop.
  const omega=1/(.017+.123*f),angular=1/(.026+.118*f)+c.whip*7
  if(c.reset){
   this.pos.copy(root);this.velocity.setScalar(0)
   this.speed=0;this.heading=c.yaw
  }
  const steps=Math.ceil(dt*180),h=dt/steps
  for(let k=1;k<=steps;k++){
   const t=(k-.5)/steps
   sample.lerpVectors(c.last,root,t)
   delta.subVectors(sample,this.pos).multiplyScalar(omega*omega)
   delta.addScaledVector(this.velocity,-1.42*omega)
   this.velocity.addScaledVector(delta,h)
   this.pos.addScaledVector(this.velocity,h)
   const input=c.yaw-c.dy*(1-t)
   this.speed+=h*(wrap(input-this.heading)*angular*angular-1.52*angular*this.speed)
   this.heading+=this.speed*h
  }
  // The tangent of the retained path encodes lateral acceleration, vertical
  // travel, and the residual lift when the animal brakes on the ground.
  const L=.17*c.scale
  delta.subVectors(this.pos,prev?prev.pos:root).divideScalar(L)
  const u=c.phase-f*5.6
  const rest=(.22+.41*f)*sin(u)+.23*sin(.57*c.time-3*f+1.1)+f*f*(.64+.6*cos(.86*c.time))
  const heading=this.heading+rest*(1-.43*c.motion)*(1-c.whip)
  const side=delta.x*cos(heading)-delta.z*sin(heading)
  const along=delta.x*sin(heading)+delta.z*cos(heading)
  const yaw=heading-atan2(side,1+max(0,-along))*(.62+.92*f)*(1-.8*c.whip)
  this.yaw=prev?prev.yaw+clamp(wrap(yaw-prev.yaw),-.46,.46):yaw
  const dx=-sin(this.yaw),dz=-cos(this.yaw)
  const sag=-.26-.44*sin(2*Math.PI*f)+f**4*(.33+.34*sin(u+1))*(1-.45*c.motion)
  const inertia=atan2(delta.y,1+.25*max(0,-along))
  const pitch=sag*(1-c.whip)+inertia*(.34+1.36*f)*(1-.8*c.whip)+clamp(along,-.55,.95)*.29*f+.36*c.whip
  this.pitch=clamp(pitch,-1.28,1.23)
  if(prev)this.pitch=prev.pitch+clamp(this.pitch-prev.pitch,-.35,.35)
  const floor=(c.cove?ground(p.x+dx*L,p.z+dz*L):c.floor)+(.135-.112*f)*c.scale
  this.pitch=max(this.pitch,asin(clamp((floor-p.y)/L,-1,1)))
  const a=this.pitch
  dir.set(dx*cos(a),sin(a),dz*cos(a)).applyMatrix3(c.inverse.setFromMatrix4(parent).invert())
  // Compensate for the spine's squash/stretch to keep contact heights and
  // the skin's segment lengths stable through takeoff, landing and crouch.
  b.scale.z=dir.length()*c.scale
  b.quaternion.setFromUnitVectors(axis,dir.normalize())
  b.updateMatrix();b.matrixWorld.multiplyMatrices(parent,b.matrix)
 }
}
function create(n){
 const c={manager:new VRMSpringBoneManager(),links:[],phase:0,motion:0,last:new V(),reset:true,inverse:new Matrix3()}
 for(let i=0;i<18;i++){
  const joint=new Link(n['RatTail'+i],i,c)
  c.links.push(joint);c.manager.addJoint(joint)
 }
 return c
}
export function simulateTail(model,r,state,dt,lash){
 const n=r.joints
 if(!n.RatTail17||dt<=0)return
 const c=r.tailRig??=create(n)
 n.RatTail0.updateWorldMatrix(true,false)
 c.scale=p.setFromMatrixScale(model.matrixWorld).x
 if(c.scale<.01)return
 c.cove=state.cove;c.floor=p.setFromMatrixPosition(model.matrixWorld).y-(state.air||0)
 root.setFromMatrixPosition(n.RatTail0.matrixWorld)
 c.reset=c.reset||root.distanceTo(c.last)>4*c.scale
 dir.copy(axis).transformDirection(model.matrixWorld)
 const yaw=atan2(-dir.x,-dir.z)+lash*Math.PI*2
 c.dy=c.reset?0:wrap(yaw-c.yaw)
 c.yaw=yaw;c.whip=sin(lash*Math.PI)
 if(c.reset)c.last.copy(root)
 c.motion=MathUtils.damp(c.motion,min(1,root.distanceTo(c.last)/(dt*c.scale*5)),10,dt)
 c.phase+=dt*(1.65+2.55*c.motion)
 c.time=state.time||0
 c.manager.update(dt)
 c.last.copy(root);c.reset=false
}
