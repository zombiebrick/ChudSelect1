import {colossus} from './colossus.js'
import {pump} from './sap.js'
// Rigid-link channels and shape keys sampled directly from Brocclk.blend. We
// keep the heel locks and additive gesture layers from the shared locomotor.
import {animate as gait} from './grill.js'
import * as T from 'three'
const rigs=new WeakMap()
const {max,min,sin,PI}=Math
const ease=(a,b,x)=>T.MathUtils.smoothstep(x,a,b)
const Q=new T.Quaternion()
function drag(n,a,weight,phase){
 const body=n.Body
 // Hinge about the root of the stalk, keeping the lower fibres at the hips.
 const lean=weight*(.36+.045*sin(2*phase-.65)+.042*Number(!!a.sprint))
 body.scale.y+=(1-body.scale.y)*a.drag
 body.rotation.x+=lean
 body.position.z+=.6*sin(lean)
 body.position.y-=.60*(1-Math.cos(lean))+.064*weight
 body.rotation.y-=.31*a.drag+.06*weight
 body.position.x+=.062*a.drag
 body.rotation.z+=.245*a.drag+.035*weight*sin(phase)
 const turn=new T.Quaternion().setFromEuler(new T.Euler(body.rotation.x,body.rotation.y,body.rotation.z,'ZXY'))
 body.quaternion.slerp(turn,a.drag)
 // Rotate around the pelvis, keeping both hip sockets inside the stalk.
 const pivot=new T.Vector3(0,.69,0).applyQuaternion(body.quaternion)
 body.position.x=T.MathUtils.lerp(body.position.x,pivot.x,a.drag)
 body.position.z=T.MathUtils.lerp(body.position.z,pivot.z,a.drag)
 body.position.y-=.04*a.drag

}
function rig(model){
 const n={},channels=[]
 model.traverse(o=>n[o.name]=o)
 for(const clip of model.animations)for(const track of clip.tracks){
   const [name,prop]=track.name.split('.')
   if(n[name])channels.push({o:n[name],prop,sample:track.createInterpolant()})
 }
 const r={n,channels};rigs.set(model,r);return r
}
export function animate(model,a,u){
 const r=rigs.get(model)||rig(model),n=r.n
 const preview=a.menu&&a.slot===3&&a.preview<4.53
 const left=u?.broc||0,exit=u?.shrink||0
 const elapsed=preview?(a.preview<3.75?a.preview:(4.53-a.preview)*1.55/.78):
   left?17.55-left:exit?1.55*exit/.85:0
 let frame=max(0,min(93,elapsed*60))
 const base=!left&&!exit&&!preview
 const alpha=base?1:ease(0,12,frame)
 let step=false,dragWeight=0
 if(base){
   const casting=a.slot>=0&&a.slot<3&&a.cast<1
   const seq=casting?3+a.slot:Math.max(0,((u?.combo||1)-1)%3)
   const t=casting?a.cast:a.attack
   frame=301+41*seq+(seq===2?(t<.5?t*32:16+48*(t-.5)):t*40)
   dragWeight=(1-ease(0,.16,t)+ease(.71,1,t))*(1-ease(.01,.38,a.air||0))*(1-(a.dead||0))
 }else if(frame>=93){
   if(u?.finish)frame=178+(1-u.finish/.65)*24
   else if(u?.mower){
    const phase=(.72-u.mower)/.24
    frame=(Math.floor(phase)%2?137:96)+40*(phase%1)
   }else if(u?.march){step=true;frame=260+40*(((2.4-u.march)/.6)%1)}
   else if(a.skill==='five'&&a.cast<1)frame=219+a.cast*40
   else if(a.attack<1)frame=[96,137,178][(u?.combo||1)-1]+40*a.attack
 }
 // Suppress normal weapon animations during the shape change.
 const pose=frame?{...a,slot:-1,attack:1,cast:1,ult:false,reload:1}:a
 const load=dragWeight*a.move
 pose.hipSpread=.113*ease(0,39,min(93,elapsed*60))
 pose.load=.067*load
 pose.stomp=step?.48:0
 gait(model,pose)
 if(!n.Growth)return
 for(const {o,prop,sample} of r.channels){
   // The Blender action also exports bind-pose keys for the leg chain.
   // Reapplying these after the two-link solve erases the ankle and knee bends.
   if(/^(Hip|Knee|Foot)-?1$/.test(o.name)||(o===n.Body&&prop!=='quaternion'))continue
   const val=sample.evaluate(frame/60)
   if(prop==='morphTargetInfluences'){o.morphTargetInfluences[0]=val[0];continue}
   if(prop==='quaternion'){
    if(!alpha)continue
    Q.fromArray(val)
    if(o===n.Body)o.quaternion.multiply(Q)
    else if(o===n.Growth||o===n.FloretCaster)o.quaternion.copy(Q);else o.quaternion.slerp(Q,alpha)
   }else o[prop].fromArray(val)
   if(prop==='scale'&&o!==n.Growth)o.visible=val[0]>.005
 }
 for(let i=0;i<6;i++){
   const pod=n['Pod'+i]
   if(!preview&&i>=(u?.florets||0))pod.visible=false
   pod.rotation.x=.047*sin(a.time*4+i)+.067*sin(a.time*16+i)*a.move
 }
 n.FloretCaster.visible=base||frame<12
 n.ReloadBud.visible=false
 const anger=(u?.rage??(a.menu?35:0))*.01
 const bloom=base?anger:Math.min(1,.74+.26*frame/64)
 n.Crest.visible=bloom>.01
 n.Crest.scale.setScalar(.74*Math.sqrt(bloom))
 n.Crest.rotation.x+=.038*anger*anger*sin(a.time*39)
 if(left&&left<=16){
   n.Body.rotation.x+=.33+.15*a.move+.048*sin(2.8*a.time)
   n.Body.position.z+=.23
   n.Body.position.y-=.085
   if(u.mower)n.Body.rotation.x+=.32
   if(step)n.Body.position.y+=.21*Math.sin(Math.PI*2*(frame-260)/40)
   if(u.finish)n.Body.rotation.x+=.32*(1-u.finish/.65)
 }
 n.Body.rotation.z+=.019*anger**3*sin(a.time*48)
 model.scale.setScalar(1)
 const phase=a.gait?.phase??a.time*9
 if(dragWeight)drag(n,{...a,drag:dragWeight},load,phase)
 colossus(r,elapsed>=.84)
 a.sap=pump(r,a,u,base,dragWeight,phase,elapsed)
}
