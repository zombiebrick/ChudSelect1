import * as T from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {unzlibSync} from 'fflate'
import packed from '../assets/bober.glb'

let model,run,loading
const packs=new WeakMap()
export function loadBober(){
 return loading??=new GLTFLoader().parseAsync(unzlibSync(packed).buffer,'').then(g=>{
  model=g.scene
  model.traverse(n=>{if(n.isMesh)n.castShadow=n.receiveShadow=true})
  run=new T.AnimationClip('Bóbr',-1,g.animations.flatMap(a=>a.tracks))
 })
}
function spawn(scene){
 const body=model.clone(),mixer=new T.AnimationMixer(body)
 mixer.clipAction(run).play()
 scene.add(body)
 return {body,mixer,age:0,jaw:body.getObjectByName('Bite'),head:body.getObjectByName('Skull')}
}
export function updateBober(scene,state,dt,objects=null){
 if(!model)return
 let pool=packs.get(scene)
 if(!pool)packs.set(scene,pool=new Map())
 const seen=new Set()
 function use(id,speed){
  seen.add(id)
  if(!pool.has(id))pool.set(id,spawn(scene))
  const o=pool.get(id)
  o.age+=dt;o.mixer.update(dt*speed)
  return o
 }
 for(const p of state?.shots||[]){
  if(p.type!=='bober')continue
  const {body,age,jaw}=use(p.id,p.riding?.44:p.enraged?2.89:2.22)
  body.position.set(p.x,Math.max(0,p.y||0),p.z)
  body.rotation.set(p.riding?.49:0,Math.atan2(p.dx||0,p.dz||0),p.riding?.13*Math.sin(age*19):0,'YXZ')
  body.scale.setScalar((p.enraged?1.35:1)*T.MathUtils.smoothstep(age,0,.089))
  if(p.enraged)jaw.rotation.x=.38+.18*Math.sin(age*49)
 }
 for(const u of state?.units||[]){
  if(!u.human||u.dead||u.bookCharge<100)continue
  const {body,jaw,head,age}=use('book'+u.id,2.3)
  const grip=objects?.get(u.id)?.walker?.getObjectByName('Fist-1')
  const c=Math.cos(u.yaw),s=Math.sin(u.yaw)
  if(grip){
   grip.getWorldPosition(body.position)
   body.position.y+=.19
  }else body.position.set(u.x-.43*c+.48*s,(u.y||0)+1.62,u.z+.43*s+.48*c)
  body.rotation.set(-.49,u.yaw+Math.PI+.15*Math.sin(age*7),.17*Math.cos(age*17),'YXZ')
  body.scale.setScalar(.34*T.MathUtils.smoothstep(age,0,.24))
  jaw.rotation.x=.35+.3*Math.sin(age*24)
  head.rotation.z=.16*Math.sin(age*9)
 }
 for(const [key,o] of pool)if(!seen.has(key)){
  o.body.removeFromParent();o.mixer.stopAllAction();o.mixer.uncacheRoot(o.body);pool.delete(key)
 }
}
