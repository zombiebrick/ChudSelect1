import * as T from 'three'
import frames from '../assets/spell.json'
const sheet=new T.TextureLoader().load(frames)
sheet.colorSpace=T.SRGBColorSpace
const pages=new WeakMap()
export function dream(model,a){
 if(a.hero!=='crab')return
 let page=pages.get(model)
 if(!page){
  const leaf=model.getObjectByName('LeafL')
  if(!leaf)return
  const map=sheet.clone()
  map.repeat.set(.164,.247)
  const mat=new T.MeshBasicMaterial({map,transparent:true,depthWrite:false,side:T.DoubleSide})
  page=new T.Mesh(new T.PlaneGeometry(.66,1.17),mat)
  leaf.add(page)
  const edge=new T.Mesh(new T.PlaneGeometry(.704,1.214),new T.MeshBasicMaterial({color:0xffcf74,transparent:true,depthWrite:false,side:T.DoubleSide}))
  page.add(edge);edge.position.z=-.012;page.renderOrder=4;edge.renderOrder=3
  const print=page.print=new T.Mesh(new T.PlaneGeometry(.77,.94),new T.MeshBasicMaterial({map:portrait,transparent:true,side:T.DoubleSide}))
  print.rotation.set(-1.55,0,a.menu?0:Math.PI);print.position.set(.856,.159,0);model.getObjectByName("LeafR").add(print)
  pages.set(model,page)
 }
 page.print.visible=!!portrait.image&&!a.human
 if(a.cast<(page.prev??1))page.age=a.slot===1&&!a.human?0:3
 page.prev=a.cast
 page.age=(page.age??3)+a.dt
 const t=page.age
 page.visible=t<1.84&&!a.human
 if(!page.visible)return
 const frame=Math.min(21,Math.floor(t*12)),map=page.material.map
 map.offset.set(frame%6/6+.001,.751-Math.floor(frame/6)/4)
 const lift=T.MathUtils.smoothstep(t,.02,.36)*(1-T.MathUtils.smoothstep(t,1.49,1.83))
 page.material.opacity=page.children[0].material.opacity=Math.min(1,t*15,(1.84-t)*8)
 page.position.set(-.91-.56*lift,.16+1.06*lift,0)
 page.rotation.set(-1.54+(a.menu?1.31:-1.08)*lift,a.menu?0:Math.PI*lift,0,'YXZ')
 if(!a.menu)page.rotation.x=-1.54+1.83*lift
 page.scale.setScalar(1+.48*lift)
}
export function releaseDream(model){
 const p=pages.get(model)
 if(p){p.print.material.dispose();p.print.geometry.dispose();p.material.map.dispose();p.traverse(m=>{m.material.dispose();m.geometry.dispose()});pages.delete(model)}
}
let badge
export function pigPhoto(url){
 const i=new Image()
 i.onload=()=>{
  const g=badge.getContext('2d')
  g.clearRect(0,0,354,346)
  // Preserve pixels from the supplied picture. Ignore the black phone bars.
  const phone=Math.abs(i.width/i.height-591/1280)<.01
  const y=phone?Math.round(i.height*365/1280):0
  const h=phone?Math.round(i.height*551/1280):i.height
  const scale=Math.min(354/i.width,346/h)
  g.drawImage(i,0,y,i.width,h,(354-i.width*scale)/2,(346-h*scale)/2,i.width*scale,h*scale)
  try{localStorage.gbPig=badge.toDataURL()}catch{}
 }
 i.src=url
}
export function hush(){
 badge=document.createElement('canvas');badge.width=354;badge.height=346
 try{if(localStorage.gbPig)pigPhoto(localStorage.gbPig)}catch{}
 return badge
}
const portrait=new T.Texture()
portrait.colorSpace=T.SRGBColorSpace
export function setPortrait(url){
 const pic=new Image()
 pic.onload=()=>{portrait.image=pic;portrait.needsUpdate=true;try{localStorage.gbArt=url}catch{}}
 pic.src=url
}
try{if(localStorage.gbArt)setPortrait(localStorage.gbArt)}catch{}

// The legacy GLB stores the right-hand leather binding together with the
// left printed page. Partition triangles once, sharing all vertex attributes.
const splitCache=new WeakMap()
function halves(geo){
 if(splitCache.has(geo))return splitCache.get(geo)
 const pos=geo.attributes.position,side=[[],[]]
 const at=i=>geo.index?geo.index.getX(i):i
 for(let i=0;i<(geo.index?.count||pos.count);i+=3){
  const a=at(i),b=at(i+1),c=at(i+2)
  side[+(pos.getX(a)+pos.getX(b)+pos.getX(c)>0)].push(a,b,c)
 }
 const meshes=side.map(idx=>{
  const g=new T.BufferGeometry()
  for(const [key,attr] of Object.entries(geo.attributes))g.setAttribute(key,attr)
  g.setIndex(idx);return g
 })
 splitCache.set(geo,meshes)
 return meshes
}
const empty=new T.BufferGeometry()
empty.setAttribute('position',new T.Float32BufferAttribute([],3))
const seamGeo=new T.BoxGeometry(.045,1.23,1.76)
const inks=[0xff1e3a,0xffeac8].map(color=>new T.MeshBasicMaterial({color,toneMapped:false}))
// Tapered calligraphy strokes spiral from the spine through both forms.
const calligraphy=new T.TubeGeometry(new T.CatmullRomCurve3(Array.from({length:47},(_,i)=>{
 const f=i/46,angle=f*8.7,r=.48+.39*Math.sin(f*Math.PI)
 return new T.Vector3(r*Math.cos(angle),f*2.84,r*Math.sin(angle))
})),65,.043,5)
function binding(body){
 const node=k=>body.getObjectByName(k)
 const book=node('Tome'),left=node('LeafL'),right=node('LeafR')
 const [paper,bindingR]=halves(left.geometry)
 const covers=[new T.Mesh(book.geometry,book.material),new T.Mesh(bindingR,left.material)]
 book.geometry=empty;left.geometry=paper
 const sides=[]
 for(const [i,k] of ['L','R'].entries()){
  const hinge=new T.Group(),s=i?1:-1
  hinge.position.set(.122*s,0,0);book.add(hinge)
  const cover=covers[i]
  cover.castShadow=cover.receiveShadow=true
  cover.position.set(-hinge.position.x,i?-.021:0,0)
  hinge.add(cover)
  const folio=node('Folio'+k),page=i?right:left,marker=node('Marker'+k)
  for(const part of [folio,page,marker]){
   hinge.add(part);part.position.x-=hinge.position.x
  }
  const seam=new T.Mesh(seamGeo,inks[i]);seam.position.set(-.117*s,.68,0)
  seam.visible=false;book.add(seam)
  const stroke=new T.Mesh(calligraphy,inks[i])
  stroke.visible=false;body.add(stroke)
  sides.push({s,hinge,folio,page,marker,seam,cover,stroke})
 }
 return {book,sides,spine:node('Spine'),rider:node('Body'),head:node('Head'),
  dest:new T.Vector3(),rotation:new T.Quaternion(),spin:new T.Euler(),flight:new T.Vector3(),target:new T.Vector3()}
}
const step=T.MathUtils.smoothstep, {sin,PI}=Math
export function carryBook(o,a,u,shots){
 const rig=o.binding??=binding(o.body)
 const {book,sides,spine,rider,head,dest,rotation,spin,flight,target}=rig
 book.scale.setScalar(1)
 const man=o.walker
 const dismount=!!u.human
 const t=dismount?1-(u.turnPage||0)/1.05:(u.turnPage||0)/.92
 const held=step(t,.435,.713),close=step(t,.27,.546),show=step(t,.315,.594)
 const shock=dismount?step(t,0,.13)*(1-step(t,.18,.305)):0
 if(shock){
  rider.rotation.y+=(-2.72-rider.rotation.y)*shock
  rider.position.y+=.15*shock;head.rotation.z+=.23*shock
 }
 rider.visible=t<.426
 rider.scale.multiplyScalar(Math.max(.001,1-step(t,.139,.426)))
 const charge=dismount?Math.min(1,(u.bookCharge||0)/100):0
 const flicker=charge**3*(.5+.5*sin(a.time*41))
 const flash=step(t,.09,.33)*(1-step(t,.51,.805))
 for(const {s,hinge,folio,page,marker,seam,cover,stroke} of sides){
  stroke.visible=flash>0
  stroke.rotation.y=t*11+s*PI*.5
  stroke.position.y=.58+.27*flash
  stroke.scale.set(flash,flash*1.08,flash)
  hinge.rotation.z=s*close*(1.457-.075*flicker)
  // Pivot at the centre of the leather spine as the pages clap shut.
  hinge.position.x=s*.122*(1+close*.44)
  cover.position.x=-s*.122
  folio.rotation.z*=1-close;page.rotation.z*=1-close
  marker.rotation.x+=close*.75
  seam.visible=charge>0
  seam.scale.set(.4+flicker,charge,1);seam.position.y=.68*charge
 }
 spine.scale.x=1-.83*close
 if(!man)return
 man.visible=show>0
 const leap=dismount?sin(PI*step(t,.32,.86)):0
 const land=sin(PI*step(t,.82,1))
 man.scale.set(show,show*(1-.084*land),show)
 man.position.y+=1.07*(1-show)+.51*leap
 man.rotation.y+=.59*sin(show*PI)
 const action=step(t,.68,.93)
 const toss=a.slot===0&&a.cast<.93?a.cast:a.attack
 const slam=a.slot===1?sin(a.cast*PI):0
 const reach=sin(PI*step(t,.36,.83))
 const arm=man.getObjectByName('Arm-1')
 arm.rotation.x-=reach*.88+action*(1.74*slam+.63*sin(toss*PI*2))
 arm.rotation.z+=.39*slam-.2*reach
 man.getObjectByName('Body').rotation.x+=.44*slam+.16*land
 man.getObjectByName('Vintage').visible=false
 man.getObjectByName('Treat').visible=false
 if(!held){rig.airborne=false;book.position.y-=a.air*(1-t)*4*t;return}
 man.getObjectByName('Fist-1').getWorldPosition(dest)
 o.body.worldToLocal(dest)
 dest.z+=.08;dest.y-=.11;dest.x-=.04
 const shot=dismount&&shots.find(p=>p.src===u.id&&(p.type==='ink'||p.type==='flick'))
 if(shot){
  rig.airborne=true;rig.back=0;flight.set(shot.x,shot.y,shot.z)
 }else if(rig.airborne){
  rig.back=Math.min(1,rig.back+a.dt/.176)
  if(rig.back===1)rig.airborne=false
 }
 let arc=0
 if(rig.airborne){
  target.copy(flight);o.body.worldToLocal(target)
  const back=step(rig.back,0,1)
  dest.lerp(target,1-back);dest.y+=.64*sin(PI*back)
  arc=1-back
 }
 book.position.y-=a.air*(1-held)
 book.position.lerp(dest,held)
 book.position.y+=.38*sin(PI*held)
 spin.set(-.23+.36*slam-.82*arc,.15+.25*slam+(a.time*29%(2*PI))*arc,-.21+.14*flicker+.5*arc,'YXZ')
 book.quaternion.slerp(rotation.setFromEuler(spin),held)
 book.scale.setScalar(1-.68*held+.17*arc)
}
