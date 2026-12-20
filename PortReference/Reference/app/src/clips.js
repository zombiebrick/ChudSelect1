import * as T from 'three'
import sheets from '../assets/benBaked.json'
// Each texture is shared by all players using the same clip & frame.
const clamp=x=>Math.max(0,Math.min(1,x))
for(const [skill,s] of Object.entries(sheets)){
 s.image=new Image();s.image.src=s.src
 s.total=s.delay.reduce((a,b)=>a+b,0)
 s.duration={chud:1.85,moderator:2.24,spaceglider:3.65}[skill]
 s.map=new T.Texture(s.image)
 s.map.colorSpace=T.SRGBColorSpace;s.map.generateMipmaps=false;s.map.minFilter=T.LinearFilter
}
export async function warmClips(renderer){
 for(const s of Object.values(sheets)){
  await s.image.decode()
  s.map.needsUpdate=true
  renderer.initTexture(s.map)
 }
}
export function visualizer(scene){
 const active=new Map(),right=new T.Vector3()
 function drop(id){
  const a=active.get(id);if(!a)return
  a.sprite.removeFromParent();a.sprite.material.dispose();a.map.dispose();active.delete(id)
 }
 function play(id,key){
  const s=sheets[key];if(!s)return
  drop(id)
  if(active.size>=5)drop(active.keys().next().value)
  const map=s.map.clone()
  map.repeat.set((s.w-1)/s.image.width,(s.h-1)/s.image.height)
  const sprite=new T.Sprite(new T.SpriteMaterial({map,transparent:true,depthWrite:false,toneMapped:false}))
  sprite.renderOrder=6;scene.add(sprite);active.set(id,{s,key,sprite,map,t:0})
 }
 function update(dt,camera,objects,me){
  right.setFromMatrixColumn(camera.matrixWorld,0)
  for(const [id,a] of active){
   const {s,sprite,key}=a,root=objects?.get(id)?.root
   a.t+=dt
   const f=a.t/s.duration
   if(f>=1||objects&&!root){drop(id);continue}
   const self=id===me?.id
   sprite.material.depthTest=!self;sprite.visible=!!(s.image.complete&&s.image.naturalWidth)&&(!root||root.visible)
   if(!sprite.visible)continue
   let t=f*s.total,i=0
   while(i<s.delay.length-1&&t>s.delay[i])t-=s.delay[i++]
   if(a.last!==i){
    a.last=i
    a.map.offset.set((i%s.columns*s.w+.5)/s.image.width,1-((Math.floor(i/s.columns)+1)*s.h-.5)/s.image.height)
   }
   const size=(self?2.45:root?1.6:1.48)*(.86+.14*clamp(f*9))
   sprite.scale.set(size*s.w/s.h,size,1)
   if(root){
    sprite.position.copy(root.position).addScaledVector(right,self?-1.74:0)
    sprite.position.y+=self?2.83:4.05
   }else sprite.position.set(3.58,2.31,6)
   sprite.position.y+=f*.3
   sprite.material.opacity=clamp(Math.min(f*14,(1-f)*6))*(self||!root?1:.84)
  }
 }
 return {play,update,clear(){for(const id of active.keys())drop(id)}}
}
