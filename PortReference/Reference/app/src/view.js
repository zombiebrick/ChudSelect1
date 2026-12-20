import {ActorVisibility,cullBacks} from './cull.js'
import {prepareLOD,detail as setDetail,WaveBatch} from './lod.js'
import {muzzle} from './muzzle.js'
import {special,closeup} from './nicotine.js'
import packet from '../assets/packet.glb'
import gnash from '../assets/gnash.glb'
import {spectres,regaliaScale} from './mog.js'
import {cove,loadCove} from './cove.js'
import {ground} from './coveHeight.js'
import {flood} from './flood.js'
import {titan} from './titan.js'
import leviathan from '../../titan/titan.glb'
import {tideCam} from './tideCam.js'
import {shuffle} from './shuffle.js'
import {shoulder} from './aim.js'
import kacper from '../assets/kacper.glb'
import {stride} from './gait.js'
import {animate as knight} from './kaiser.js'
import {clone as skeletonClone} from 'three/addons/utils/SkeletonUtils.js'
import kaiser from '../../lord/assets/lord.glb'
import {visualizer,warmClips} from './clips.js'


import {dream,releaseDream,carryBook} from "./dream.js"
import {facePose,releaseFace} from "./faces.js"
import burgerPhoto from '../assets/burgerPhoto.glb'
import {makeFinish} from './finish.js'
import detail from '../assets/detail.json'
import * as T from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {unzlibSync} from 'fflate'
import {animate as grill} from './grill.js'
import {animate as critters} from './critters.js'
import {animate as chuddles,dress} from './chuddles.js'
import {createValley} from './valley.js'
import {createFX} from './fx.js'
import {ids,thumbs,clamp,$} from './art.js'
import {BOUNDS} from './combat.js'
import burger from '../assets/burger.glb'
import pickle from '../assets/broc.glb'
import {animate as broccoli} from './broc.js'
import {loadBober,updateBober} from './bober.js'

import crab from '../assets/crab.glb'
import minion from '../assets/minion.glb'
import tower from '../assets/tower.glb'
import core from '../assets/core.glb'

import ratPhoto from '../assets/daniel.glb'
import lighter from '../assets/lighter.glb'
import crabPhoto from '../assets/crabPhoto.glb'
import minionPhoto from '../assets/minionPhoto.glb'
import corePhoto from '../assets/corePhoto.glb'
const detailMaps={}
for(let k in detail){
 const tex=detailMaps[k]=new T.TextureLoader().load(detail[k]);tex.wrapS=tex.wrapT=T.RepeatWrapping
}
import smokeProp from '../../drag.glb'
const files={lighter,packet,gnash,smokeProp,leviathan,kacper,kaiser,burgerPhoto,burger,pickle,crab,minion,tower,core,ratPhoto,crabPhoto,minionPhoto,corePhoto}
const library={},atlas={},v=new T.Vector3()
const PI=Math.PI, {sin,cos,abs,min,max,exp}=Math
const smooth=(x,y,s)=>x+(y-x)*(1-exp(-s))
const toAngle=(x,y,s)=>x+Math.atan2(sin(y-x),cos(y-x))*(1-exp(-s))
const colors=[0x37c9ff,0xff334c,0xffd64f,0xb279ff,0x52eda6,0xfa88ca]
const actor={kaiser:knight,burger:grill,pickle:broccoli,rat:critters,crab:critters}
function texture(){
 const c=document.createElement('canvas'); c.width=c.height=128;const g=c.getContext('2d',{willReadFrequently:true})
 const gr=g.createRadialGradient(64,64,0,64,64,64)
 gr.addColorStop(0,'#ffffff');gr.addColorStop(.42,'#ffffff9f');gr.addColorStop(1,'#ffffff00')
 g.fillStyle=gr;g.fillRect(0,0,128,128)
 return new T.CanvasTexture(c)
}
const shadowTex=texture()
function ring(r,d,color,opacity=1){
 let m=new T.Mesh(new T.RingGeometry(r-d,r,96),new T.MeshBasicMaterial({color,transparent:true,opacity,depthWrite:false,side:T.DoubleSide}))
 m.rotation.x=-PI/2; m.position.y=.043; return m
}
function blob(radius){
 let m=new T.Mesh(new T.PlaneGeometry(radius*3.8,radius*3.1),new T.MeshBasicMaterial({map:shadowTex,color:0x21122b,transparent:true,opacity:.65,depthWrite:false}))
 m.position.y=.036;m.rotation.x=-PI/2; return m
}
function spring(){
 const group=new T.Group(),cross=new T.Group()
 const circle=ring(1.82,.093,0x54ffab,.9)
 group.add(circle,ring(1.66,1.66,0x34ffc3,.16),cross)
 for(let j=0;j<2;j++){
   const bar=new T.Mesh(new T.BoxGeometry(.33,1.18,.26),new T.MeshStandardMaterial({color:0xcaffed,emissive:0x31e996,emissiveIntensity:1.2}))
   bar.rotation.z=j*PI/2;cross.add(bar)
 }
 for(let j=0;j<8;j++){
   const gem=new T.Mesh(new T.OctahedronGeometry(.15),new T.MeshStandardMaterial({color:0x68eaa8,emissive:0x177c64}))
   gem.position.set(1.54*sin(j*PI/4),.18,1.54*cos(j*PI/4));gem.scale.y=1.7;group.add(gem)
 }
 return {group,cross,circle}
}
function lamps(scene){
 let hemi=new T.HemisphereLight(0xe0edff,0xddc7aa,1.21),sun=new T.DirectionalLight(0xffe4be,2.68),rim=new T.DirectionalLight(0xf5efce,1.72)
 sun.position.set(-25,40,18);rim.position.set(6,5,-8)
 scene.add(hemi,sun,sun.target,rim);return {sun,rim}
}
function paintAvatar(model,i,renderer){
 let stage=new T.Scene(),cam=new T.OrthographicCamera(-1,1,1,-1,.01,35)
 lamps(stage)
 stage.add(model)
 let y=[2.19,1.86,1.58,1.63,2.04][i],size=[.56,1.28,1.02,1.06,.855][i]
 cam.position.set(0,y+.24,7);cam.lookAt(0,y,0);cam.zoom=1/size;cam.updateProjectionMatrix()
 if(i===2&&model.getObjectByName('ForeL')){y=2;cam.position.y=2.28;cam.lookAt(0,y,0);cam.zoom=1/.98;cam.updateProjectionMatrix()}
 model.rotation.y=.12
 const pose=animation({hero:ids[i],kind:'champ'})
 pose.menu=true;pose.reload=1
 actor[ids[i]](model,pose)
 facePose(model,pose)
 renderer.setSize(240,240,false);renderer.render(stage,cam)
 releaseFace(model)
 return renderer.domElement.toDataURL()
}
function disposeExtras(node){
 node.traverse(o=>{if(o.isMesh||o.isLine){o.geometry.dispose();o.material.dispose()}})
 node.removeFromParent()
}
function plinth(){
 let p=new T.Group()
 for(let [r,b,h,y,c] of [[1.96,2.04,.17,.04,0x513333],[1.95,1.98,.055,.145,0xc38238],[1.92,1.94,.055,.195,0x68321f],[1.92,1.93,.06,.245,0xf5b441],[1.86,1.88,.04,.287,0xad5a24]]){
 let mesh=new T.Mesh(new T.CylinderGeometry(r,b,h,48),new T.MeshStandardMaterial({color:0x615c4d,map:detailMaps.stone,roughness:.88}))
 mesh.receiveShadow=true;mesh.position.y=y;p.add(mesh)
 }
 let t=detailMaps.stone;t.colorSpace=T.SRGBColorSpace;t.anisotropy=8
 let face=new T.Mesh(new T.CircleGeometry(1.856,56),new T.MeshStandardMaterial({map:t,color:0xb8ac93}));face.rotation.x=-PI/2;face.position.y=.309;face.receiveShadow=true;p.add(face)
 p.position.set(2,0,6)
 return p
}
function animation(u){
 return {kind:u.kind,hero:u.hero,time:0,dt:0,move:0,sprint:false,attack:1,combo:0,cast:1,slot:-1,hit:0,dead:0,air:0,menu:false,ult:false}
}
function instantiate(id,photos){
 if(id==='rat'){
  const m=skeletonClone(library.ratPhoto);m.animations=library.ratPhoto.animations
  m.traverse(o=>{if(o.isSkinnedMesh)o.frustumCulled=false})
  return m
 }
 if(id==='kaiser'){
  const model=skeletonClone(library[id]),cloth=model.userData.cloak=new T.Vector4()
  model.traverse(m=>{
   if(!m.isSkinnedMesh)return
   const index=m.skeleton.bones.findIndex(b=>b.name==='Cape')
   m.material=m.material.clone()
   m.material.onBeforeCompile=shader=>{
    shader.uniforms.cloak={value:cloth}
    shader.vertexShader='uniform vec4 cloak;\n'+shader.vertexShader.replace('#include <begin_vertex>',`#include <begin_vertex>
     if(abs(skinIndex.x-${index}.0)<.5){
      float f=clamp((1.917-position.y)/1.447,0.,1.);
      float wave=sin(6.8*f-cloak.x*(3.1+cloak.y*2.6)+position.x*2.2);
      float lift=.19+.59*cloak.y+.26*cloak.z;
      transformed.z-=f*(lift+.17*wave+.075*sin(12.*position.x-cloak.x*5.+f*4.));
      transformed.y+=f*f*(lift*.56+.119*wave-.15);
      transformed.x+=f*f*(position.x*.56+.23*sin(3.5*f-cloak.x*2.2)+.48*cloak.w);
     }`)
    shader.fragmentShader='uniform vec4 cloak;\n'+shader.fragmentShader.replace('#include <opaque_fragment>',`
     float rim=pow(1.-max(0.,dot(normal,normalize(vViewPosition))),3.);
     outgoingLight+=cloak.z*(rim*vec3(1.4,.27,.028)+vec3(.16,.01,.0)*diffuseColor.r);
     #include <opaque_fragment>`)
   }
  })
  return model
 }
 return library[photos&&library[id+'Photo']?id+'Photo':id].clone()
}
export class View{
 constructor(opts){
  this.opts=opts; this.scene=new T.Scene()
  this.visibility=new ActorVisibility();this.waveBatch=new WaveBatch(this.scene)
  this.camera=new T.PerspectiveCamera(60,1,.08,260)
  this.renderer=new T.WebGLRenderer({canvas:$('world'),alpha:true,antialias:true,powerPreference:'high-performance'})
  this.renderer.domElement.addEventListener('webglcontextlost',e=>{e.preventDefault();this.lost=true})
  this.renderer.domElement.addEventListener('webglcontextrestored',()=>{this.lost=false;this.opts.lite=true;this.clips.clear();this.fx.clear();this.resize()})
  this.warmQueue=[];this.finish=makeFinish(this.renderer,this.opts,this.warmQueue)
  let {sun,rim}=lamps(this.scene);this.sun=sun;this.rim=rim
  Object.assign(sun.shadow,{normalBias:.031,bias:-.00035,radius:2})
  sun.shadow.mapSize.set(1024,1024)
  this.renderer.shadowMap.type=T.PCFSoftShadowMap
  this.renderer.shadowMap.enabled=true;sun.castShadow=true
  this.clips=visualizer(this.scene)
  this.fx=createFX(this.scene,this.camera,opts)
  this.stage=plinth();this.scene.add(this.stage)
  this.objects=new Map();this.mode='';this.focus=new T.Vector3()
  this.shake=0;this.kick=0;this.t=0;this.turn=0;this.sprint=0
  this.mouse={x:0,y:0};this.size=1
 }
 async load(){
  await Promise.all([loadBober(),loadCove(),warmClips(this.renderer)])
  let ld=new GLTFLoader(),k=0
  await Promise.all(Object.keys(files).map(async id=>{
    let gltf=await ld.parseAsync(unzlibSync(files[id]).buffer,'')
    gltf.scene.animations=gltf.animations;library[id]=gltf.scene
    gltf.scene.traverse(o=>{
     if(!o.isMesh)return
     o.castShadow=true;o.receiveShadow=true
     cullBacks(id,o)
     prepareLOD(id,gltf,o)
     let m=o.material
     if(id==='kaiser'){o.frustumCulled=false;m.metalness=.32;m.side=T.DoubleSide}
     if(id==="leviathan"){
      if(!m.map){
       m.roughness=.43;m.metalness=.12
       m.customProgramCacheKey=()=>'salt'
       m.onBeforeCompile=sh=>{
        sh.uniforms.shellStone={value:detailMaps.stone}
        sh.vertexShader='varying vec3 plate;\n'+sh.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nplate=position;')
        sh.fragmentShader='varying vec3 plate;uniform sampler2D shellStone;\n'+sh.fragmentShader.replace('#include <color_fragment>',`#include <color_fragment>
         vec2 tideUV=plate.xy+plate.z*vec2(.72,.44);
         float crack=texture2D(shellStone,tideUV*.13).r;
         float pock=texture2D(shellStone,tideUV*.76).r;
         diffuseColor.rgb*=clamp(.34+.95*crack+.62*pock,.4,1.52);
         diffuseColor.rgb+=vec3(.08,.107,.066)*smoothstep(.59,.84,crack*pock);
        `).replace('#include <normal_fragment_maps>',`#include <normal_fragment_maps>
          normal=normalize(normal+vec3(dFdx(pock),dFdy(pock),0.)*.5);
        `)
       }
      }
      return
     }
     if(m.map){m.map.anisotropy=4; m.emissiveMap=m.map;m.emissive.setScalar(.16)}
     if(id==='ratPhoto'&&m.map){muzzle(m);m.emissive.setScalar(0)}
     if(id!=='kaiser'&&!m.map && m.isMeshStandardMaterial){
       const knit=(id==='burgerPhoto'||id==='kacper')&&/Hoodie|Cloth|Sleeve|Knee|Hip|Coat/.test(o.name)
       const key=knit?'knit':/rat|crab/.test(id)?'fur':/core|minion|tower|boss/.test(id)?'stone':'leather'
       m.roughness=(id==="picklePhoto"||id==="pickle")?.68:.82
       if(id==='ratPhoto'){
         m.roughness=/Eye|Pupil/.test(o.name)?.24:/SewerTail|Paw/.test(o.name)?.61:.9
         m.metalness=0
       }
       m.customProgramCacheKey=()=>key+(id==='ratPhoto'?'-rat':'')
       m.onBeforeCompile=sh=>{
        sh.uniforms.pattern={value:detailMaps[knit?'leather':key]}
        sh.vertexShader='varying vec3 localPos;\n'+sh.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n localPos=position;')
        sh.fragmentShader='uniform sampler2D pattern; varying vec3 localPos;\n'+sh.fragmentShader.replace('#include <color_fragment>',`#include <color_fragment>
          vec3 p=localPos*1.7;
          float detailG=texture2D(pattern,p.xy+p.z*vec2(.42,.61)).g;
          float grain=fract(sin(dot(floor(localPos*164.),vec3(12.92,50.31,25.93)))*3711.);
          diffuseColor.rgb*=clamp(.54+detailG*.89+grain*.21,.52,1.33);
          ${knit?`vec2 uvK=vec2(localPos.x+localPos.z*.74,localPos.y)*1100.;
          float fiber=sin(uvK.x+.58*sin(uvK.y))*sin(uvK.y);
          diffuseColor.rgb*=1.04+.09*fiber*(1.-smoothstep(.7,3.1,length(fwidth(uvK))));`:''}`)
        sh.fragmentShader=sh.fragmentShader.replace('#include <opaque_fragment>',`
       ${id==='ratPhoto'?'reflectedLight.indirectSpecular*=smoothstep(.0,.45,abs(dot(normal,normalize(vViewPosition))));outgoingLight=reflectedLight.directDiffuse+reflectedLight.indirectDiffuse+reflectedLight.directSpecular+reflectedLight.indirectSpecular+totalEmissiveRadiance;':''}
       float edge=pow(1.0-clamp(abs(dot(normal,normalize(vViewPosition))),0.0,1.0),3.4);outgoingLight+=vec3(.075,.065,.056)*edge;
       #include <opaque_fragment>`)}
     }
    })
    document.querySelector('#progress i').style.width=(++k*85/Object.keys(files).length)+'%'
  }))
  for(let id of ids)for(let photo of [false,true]){
   let n=id+(photo?'Photo':'')
   if(!atlas[n])atlas[n]=paintAvatar(instantiate(id,photo),ids.indexOf(id),this.renderer)
  }
  this.refresh();this.resize()
 }
 refresh(){for(let id of ids)thumbs[id]=atlas[id+(this.opts.photos?'Photo':'')]}
 resize(){
  const w=innerWidth,h=innerHeight,limit=this.opts.lite?960:1440
  this.renderer.setPixelRatio(min(devicePixelRatio,1.75,limit/w,this.opts.lite?600/h:900/h))
  this.renderer.setSize(w,h,false)
  this.camera.aspect=w/h;this.camera.updateProjectionMatrix()
  if(this.feed)this.feed.target.setSize(this.opts.lite?360:540,this.opts.lite?240:360)
  this.sun.castShadow=!this.opts.lite;this.renderer.shadowMap.needsUpdate=true
 }
 dismiss(o){
  if(!o.soul)return
  o.soul.removeFromParent();o.ectoplasm.dispose();o.soul=null
 }
 haunt(o,u,dt,t){
  if(!u.ghost||!actor[u.ghostHero]){this.dismiss(o);return}
  if(!o.soul||o.haunt!==u.ghostHero){
   this.dismiss(o)
   o.haunt=u.ghostHero
   o.soul=instantiate(o.haunt,false)
   o.ectoplasm=new T.MeshPhongMaterial({color:0x378f94,emissive:0x116956,transparent:true,depthWrite:false,opacity:.42,blending:T.AdditiveBlending})
   o.soul.traverse(m=>{if(m.isMesh){m.castShadow=false;m.material=o.ectoplasm}})
   o.spirit=animation({hero:o.haunt,kind:'champ'})
   this.scene.add(o.soul)
  }
  Object.assign(o.spirit,{time:t,dt,reload:1,move:.45,attack:clamp((.78-u.ghostCd)/.4,0,1)})
  actor[o.haunt](o.soul,o.spirit)
  o.soul.position.set(u.ghostX,.21+.14*sin(4*t),u.ghostZ);o.soul.rotation.y=u.ghostYaw
  o.ectoplasm.opacity=.31*min(1,u.ghost)
 }
 remove(o){
  this.dismiss(o)
  o.giant?.removeFromParent();o.brand?.removeFromParent()
  if(o.jaws)o.jaws.removeFromParent()
  if(o.walker){releaseFace(o.walker);o.walker.removeFromParent()}
  releaseDream(o.body)
  if(o.body!==this.sharedFace)releaseFace(o.body)
  o.body.traverse(m=>{
   if(m.isSkinnedMesh)m.skeleton.dispose()
   if(o.hero==='kaiser'&&m.isSkinnedMesh)m.material.dispose()
  })
  o.body.removeFromParent()
  disposeExtras(o.root)
 }
 setMode(mode,level=1){
  this.waveBatch.clear()
  if(this.sharedFace){releaseFace(this.sharedFace);this.sharedFace=this.faceMaterial=null}

  updateBober(this.scene,null,0);this.fx.clear();this.clips.clear()
  this.shake=this.kick=this.sprint=0
  for(const w of this.springs||[])disposeExtras(w.group)
  this.springs=[]
  this.objects.forEach(o=>this.remove(o));this.objects.clear()
  if(this.body)releaseDream(this.body)
  if(this.body)releaseFace(this.body)
  this.body?.removeFromParent();if(this.guest)disposeExtras(this.guest);this.guest=null
  this.valley?.dispose();this.flood?.dispose()
  const coast=mode==='coop'&&level===1
  this.flood=coast?flood(this.scene,this.opts):null
  this.valley=coast?cove(this.scene,this.opts):createValley(this.scene,mode,level,this.opts)
  this.camera.far=coast?400:260

  this.mode=mode;this.stage.visible=mode==='menu'
  this.camera.clearViewOffset()
  const r=this.stage.visible?4.4:coast?47:21
  Object.assign(this.sun.shadow.camera,{left:-r,right:r,top:r,bottom:-r,near:1,far:112})
  this.sun.shadow.camera.updateProjectionMatrix()
  this.rim.intensity=this.stage.visible?2.1:1.12
  this.resize()
 }
 preview(n,skill){
  const a=this.anim
  a.cast=0;a.slot=n;a.skill=skill;a.preview=0
  if(this.hero==='burger'&&!this.opts.noClips)this.clips.play('preview',skill)
  this.inspect=0
  if(skill==='spaceglider'&&!this.opts.quiet)a.speech=this.fx.sound('call-rush1')||a.speech
  this.fx.sound(skill)
 }
 show(hero){
  updateBober(this.scene,null,0);this.clips.clear()
  if(this.body)releaseDream(this.body)
  if(this.body)releaseFace(this.body)
  this.body?.removeFromParent();if(this.guest)disposeExtras(this.guest);this.guest=new T.Group()
  this.body=instantiate(hero,this.opts.photos);this.guest.add(this.body)
  this.hero=hero;this.turn=0;this.inspect=0
  const shadow=blob(.97);shadow.position.y=.008
  this.guest.add(shadow);this.guest.position.set(2,.317,6)
  this.scene.add(this.guest)
  this.anim=animation({kind:'champ',hero});this.anim.menu=true
  this.reveal=this.t
 }
 light(x,z){
  this.sun.position.set(x-25,40,z+18);this.sun.target.position.set(x,0,z)
 }
 party(rows,labels){
  if(this.line){
   for(const {body,base} of this.line){
    releaseDream(body);releaseFace(body);body.removeFromParent();disposeExtras(base)
   }
   this.line=null
  }
  if(this.guest)this.guest.visible=!rows
  this.stage.visible=!rows
  if(!rows)return
  this.clips.clear()
  this.line=rows.map(({hero,ready},i)=>{
   const body=instantiate(hero,this.opts.photos),base=plinth(),a=animation({kind:'champ',hero})
   a.menu=true
   const glow=ring(1.87,.14,ready?0x64ffce:0xffb75a)
   glow.position.y=.325
   base.add(glow,body,blob(1));body.position.y=.32
   base.children[base.children.length-1].position.y=.318
   this.scene.add(base)
   return {base,body,a,hero,tag:labels[i],glow}
  })
 }
 packetPose(body,a){
  if(!a.box){
   const attach=(id,bone)=>{const m=instantiate(id,false);body.getObjectByName(bone).add(m);return m}
   a.box=attach('packet','SocketPalmL');a.lid=a.box.getObjectByName('Lid')
   a.fire=attach('lighter','SocketPalmR');a.cig=attach('smokeProp','SocketMouth')
   a.match=attach('smokeProp','SocketPalmR')
   a.fingers=[]
   body.traverse(m=>{
    if(m.morphTargetDictionary?.Grip!=null)a.fingers.push(m)
   })
   a.extra=[];a.filters=a.box.children.filter(m=>m.name.startsWith('Cylinder'))
   a.coal=a.cig.getObjectByName('Coal')
   this.bright??=new T.MeshBasicMaterial({color:0xff5319})
   a.coal.material=this.bright
   this.flameMat??=new T.SpriteMaterial({map:shadowTex,color:0xff952b,depthWrite:false,blending:T.AdditiveBlending})
   a.lamp={intensity:0}
   a.flame=new T.Sprite(this.flameMat);a.fire.add(a.flame);a.flame.position.y=.205
   a.spark=new T.Sprite(this.flameMat);a.spark.position.z=.36;a.cig.add(a.spark)
   a.puffs=[]
   this.ashMat??=Array.from({length:7},(_,i)=>new T.SpriteMaterial({map:shadowTex,color:0xdde4ea,transparent:true,opacity:.29-i*.04,depthWrite:false}))
   for(const mat of this.ashMat){const puff=new T.Sprite(mat);a.cig.add(puff);a.puffs.push(puff)}
   a.packTime=0
  }
  const q=a.menu?a.packTime=(a.packTime+a.dt)%23.2:a.drag?Math.min(2.8,(1.8-a.drag)*3):a.exhale?2.8+(1-a.exhale)*2.4:a.misfire?3+(1-a.misfire)*2:8
  const f=(start,len)=>T.MathUtils.smoothstep(q,start,start+len)
  a.propTime=q
  a.hold=f(.04,.46)*(1-f(1.42,.53))
  a.grab=f(.24,.48)*(1-f(.83,.56))
  a.transfer=f(.76,.57)
  a.strike=f(1.56,.73)*(1-f(2.91,.66))
  // Mouth, wrist and exhalation clocks are deliberately offset.
  a.drawBack=a.menu?f(4.02,.58)*(1-f(18.77,.34)):0
  a.toLip=a.menu?f(4.01,.36)*(1-f(4.5,.5))+f(5.82,.7)*(1-f(7.04,.58))+f(9.21,.83)*(1-f(10.96,.66))+f(13.1,.57)*(1-f(14.15,.54))+f(15.96,.84)*(1-f(17.45,.59)):0
  a.lightGrip=f(.26,.48)*(1-f(1.37,.24))+a.strike+a.drawBack*(1-f(18.71,.15))
  a.idleScratch=a.menu&&q>21&&q<23?sin((q-21)*1.57):0
  a.inhale=a.menu?f(2.74,.54)*(1-f(3.51,.45))+f(5,.5)*a.toLip:a.exhale||0
  a.stamp=a.menu?f(19.76,.09)*(1-f(20.2,.29)):0
  a.expel=0
  if(a.menu){
   if(!a.breathCloud){
    a.breathCloud=this.ashMat.map(mat=>{const m=new T.Sprite(mat);a.cig.parent.add(m);return m})
    body.add(a.match)
    a.ember=new T.Sprite(this.flameMat);a.match.add(a.ember);a.ember.position.z=.37
    a.buttCoal=a.match.getObjectByName('Coal');a.buttCoal.material=this.bright
   }
   const since=q-(q<7.56?4.91:q<11.53?7.56:q<14.67?11.53:q<18.01?14.67:18.01)
   a.expel=T.MathUtils.smoothstep(since,0,.24)*(1-T.MathUtils.smoothstep(since,.46,.94))
   a.breathCloud.forEach((m,i)=>{
    const d=(since-i*.061)/1.15
    m.visible=d>0&&d<1
    if(!m.visible)return
    m.position.set(-.44*d+.13*sin(7*d+i*.26)*d,.08+d*(.2+.78*d),.095+1.24*d)
    m.scale.setScalar((.39+.88*d)*sin(d*Math.PI))
   })
  }
  a.box.visible=a.hold>.01;a.box.scale.setScalar(1.02*f(.04,.22)*(1-f(1.68,.27)));a.box.rotation.z=-.09
  a.lid.rotation.x=-2.25*f(.33,.25)*(1-f(1.29,.22))
  a.box.position.set(.026,.047,-.01)
  a.fire.position.set(.017,.026,.009)
  for(const m of a.fingers){
    m.morphTargetInfluences[m.morphTargetDictionary.Grip]=a.hold
    m.morphTargetInfluences[m.morphTargetDictionary.Pinch]=a.strike
    if(m.morphTargetDictionary.Cradle!=null)m.morphTargetInfluences[m.morphTargetDictionary.Cradle]=Math.max(0,a.lightGrip-a.strike)
  }
  a.filters.forEach((m,i)=>m.visible=i<(a.menu?10:Math.ceil((a.pack??20)/2))-(q>.76?1:0))
  a.match.visible=a.menu&&q>=18.77&&q<20.68
  if(a.match.visible){
    const fall=clamp((q-18.77)/.48,0,1),bounce=sin(Math.PI*f(19.25,.14))
    a.match.position.copy(a.dropStart||a.cig.position)
    a.match.position.x+=(.378-a.match.position.x)*fall
    a.match.position.z+=(.151-a.match.position.z)*fall
    a.match.position.y+=(.034-a.match.position.y)*fall*fall+.067*bounce-.021*f(19.8,.08)
    a.match.rotation.set(.28*sin(Math.PI*fall*2),1.24+fall*6.72+.18*bounce,0)
    a.match.scale.set(1.12,1.12*(1-.68*f(19.81,.07)),.43).multiplyScalar(1-f(20.33,.35))
    a.ember.visible=a.buttCoal.visible=q<19.81
    a.ember.scale.setScalar(.25+.05*sin(q*34))
  }
  a.fire.visible=q>1.63&&q<3.55;a.fire.scale.setScalar(f(1.63,.21)*(1-f(3.29,.26)))
  a.flame.visible=q>2.21&&q<3.04&&!a.misfire
  a.lamp.intensity=a.flame.visible?.66+.15*sin(this.t*39):0
  a.flame.scale.set(.23,.36+.07*sin(this.t*46),1)
  const lit=a.menu?q>2.72&&q<18.77:!!a.nicotine
  a.cig.visible=a.menu?q>.735&&q<18.77:q>.735&&q<4.7||lit
  a.cig.position.set(0,0,0);a.cig.rotation.set(.24+.035*sin(this.t*5),.26,0)
  a.cig.scale.set(1.12,1.12,lit?1.34*(.32+.68*(a.menu?1-f(3,15.7):a.nicotine/a.nicTotal)):1.34)
  const count=a.menu?1:a.drag?a.batch:a.litCount||1
  while(a.extra.length<count-1){
    const c=instantiate('smokeProp',false);a.cig.parent.add(c)
    const coal=c.getObjectByName('Coal');coal.material=this.bright
    a.extra.push({c,coal})
  }
  a.extra.forEach(({c,coal},i)=>{
   const n=(i%2?-1:1)*(1+Math.floor(i/2))
   c.visible=a.cig.visible&&i<count-1;coal.visible=lit
   c.scale.copy(a.cig.scale);c.position.set(.046*n,.018*(i%3),0)
   c.rotation.set(a.cig.rotation.x+.095*(i%3),a.cig.rotation.y+.13*n,0)
  })
  a.spark.visible=a.coal.visible=lit;a.spark.scale.setScalar(.22+.15*a.inhale+.046*sin(this.t*19))
  a.puffs.forEach((m,i)=>{
   const t=(i+this.t*5)%7
   m.visible=lit;m.scale.setScalar(.14+.073*t)
   m.position.set(.083*sin(this.t*4-t*.8)+t*.04,t*.13,.39+t*.044)
  })
  if(a.menu&&q>.78&&q<1.8&&!this.opts.quiet&&this.t>=(this.idleCall||0)){
   this.idleCall=this.t+28+Math.random()*18
   this.fx.sound('call-'+(['idlepack','idlepack2','ignition','ignition2'][this.packIndex=(1+(this.packIndex??-1))%4]));this.idleFlip=!this.idleFlip
  }
 }
 lineup(dt,t,w,h){
  const cam=this.camera,n=this.line.length,cols=Math.min(n,Math.max(2,Math.ceil(Math.sqrt(n*w/h*1.6)))),rows=Math.ceil(n/cols)
  const size=Math.min(1,4/cols,2/rows),dist=Math.max(8.9,cols*4.4*size*h/w*1.72,rows*7.7*size)
  cam.fov=37;cam.aspect=w/h;cam.clearViewOffset();cam.updateProjectionMatrix()
  cam.position.set(2,1.68+dist*(rows>1?.52:.24),6+dist);cam.lookAt(2,1.63,6);cam.updateMatrixWorld()
  this.light(2,6);this.valley.update(dt,t,cam)
  this.line.forEach(({base,body,a,hero,tag,glow},i)=>{
   const j=Math.floor(i/cols),x=i%cols-(Math.min(n-j*cols,cols)-1)*.5
   base.scale.setScalar(size)
   base.position.set(2+x*4.35*size,(j-(rows-1)/2)*1.7*size,6+((rows-1)/2-j)*5*size-.36*size*abs(x))
   body.rotation.y=-.13*x+(hero==='rat'?-.33:-.12)
   a.time=t+.64*i;a.dt=dt
   if(hero==='rat'){a.podium=true;this.packetPose(body,a)}
   actor[hero](body,a);facePose(body,a);dream(body,a)
   glow.material.opacity=.81+.18*sin(3*t+i)
   const pt=v.copy(base.position);pt.y+=size*3.65;pt.project(cam)
   tag.style.left=(pt.x+1)*50+'%';tag.style.top=(1-pt.y)*50+'%'
  })
  this.finish(this.scene,cam,true,this.opts.lite)
 }
 lobby(dt){
  const t=this.t+=dt,w=innerWidth,h=innerHeight,compact=w/h<1.07,angle=this.t-this.reveal
  if(this.line)return this.lineup(dt,t,w,h)
  const cam=this.camera
  cam.fov=37;cam.aspect=w/h
  let extent=compact?max(6,3.7*h/w):max(4.36,5.7*h/w)
  const close=this.hero==='burger'&&!compact?(Math.max(this.inspect||0,this.anim.speech?.()>=0?.61*Math.min(1,angle*5):Math.max(0,(this.talkZoom||0)-dt*1.6))):0
  let rise=0
  if(this.hero==='kaiser'){
    const a=this.anim
    a.regalia=a.slot===3?clamp(min(a.preview/.68,(4-a.preview)/.6),0,1):0
    extent*=1+a.regalia*2;rise=2.35*a.regalia
  }
  if(this.hero==='pickle'&&this.anim.slot===3&&this.anim.preview<4.53){
    const f=Math.min(1,this.anim.preview/1.55,(4.53-this.anim.preview)/.78)
    extent*=1+2.09*f;rise=2.66*f
  }
  extent*=1-.705*close
  this.talkZoom=close;let tx=compact?.5:.683,ty=compact?.267:.425
  let d=extent/(2*Math.tan(cam.fov*PI/360))
  let rat=this.hero==="rat"&&this.opts.photos;cam.position.set(2+this.mouse.x*.12,rat?2.38:this.hero==='crab'?3.68:2.03-this.mouse.y*.084,6+d)
  cam.lookAt(2,rat?1.34:this.hero==='crab'?1.94:1.63,6)
  if(rise){cam.position.y+=rise;cam.lookAt(2,1.63+rise,6)}
  if(close){
   cam.position.y+=.515*close;cam.position.z+=.18*close
   cam.lookAt(2,1.63+.825*close,6.13)
  }
  cam.setViewOffset(w,h,(.5-tx)*w,(.5-ty)*h,w,h)
  this.light(2,6)
  this.valley.update(dt,t,this.camera)
  let a=this.anim
  a.dt=dt;a.time=t;a.attack=min(1,a.attack+dt/.45);a.cast=min(1,a.cast+dt/(this.hero==="kaiser"&&a.slot===0?.92:.6))
  a.preview=(a.preview??10)+dt
  a.ult=a.slot===3&&a.preview<3.75;a.fury=a.slot===2&&a.preview<2.5
  a.reload=this.hero==='pickle'&&a.slot===2?clamp((a.preview-.5)/1.15,0,1):1
  this.clips.update(dt,cam)
  this.guest.rotation.y=(this.hero==="rat"&&this.opts.photos?-.355:-.235)+this.turn+.024*sin(t*1.4)+this.mouse.x*.059-.25*exp(-angle*12)
  this.guest.scale.setScalar((1+1.5*(a.regalia||0))-.14*exp(-angle*8)*cos(angle*15))
  if(this.hero==='rat')this.packetPose(this.body,a)
  actor[this.hero](this.body,a)
  facePose(this.body,a)
  dream(this.body,a)
  if(this.hero==='rat'&&this.opts.photos){
   const head=this.body.getObjectByName('Head')
   if(head){head.rotation.y+=.26;head.rotation.x-=.08}
  }
  this.finish(this.scene,cam,this.stage.visible,this.opts.lite)
 }
 add(u){
  let model=instantiate(u.titan?'leviathan':u.hero||u.kind,this.opts.photos)
  if(!u.titan&&u.kind!=='champ')dress(model,u.kind,u.team)
  let root=new T.Group(),base=new T.Group();root.add(base);base.add(model)
  root.add(blob(u.r))
  let a=animation(u)
  const o={root,base,body:model,a,fn:actor[u.hero]||chuddles,hero:u.hero,yaw:u.yaw,x:u.x,z:u.z}
  if(u.kind==='tower'){
   let edge=ring(u.range,.112,colors[u.team%colors.length],.9),area=ring(u.range,.85,colors[u.team%colors.length],.08)
   edge.position.y=.075;area.position.y=.06;root.add(edge,area)
   o.edge=edge;o.area=area
  }
  if(u.kind==='champ')root.add(ring(u.r+.24,.054,u.party?0x74fdd2:colors[u.team%colors.length],.83))
  if(u.kind==='minion'||u.kind==='core'){
   let badge=ring(u.r*1.36,u.kind==='core'?.082:.055,this.mode==='coop'?0xff784b:u.neutral?0xffda69:colors[u.team%colors.length],.93)
   badge.position.y=.078
   root.add(badge)
  }
  if(u.neutral){
   const jewel=new T.Mesh(new T.OctahedronGeometry(.43),new T.MeshStandardMaterial({color:0xffe6a4,emissive:0xff9f26,emissiveIntensity:.72,flatShading:true}))
   jewel.scale.y=1.55;jewel.position.y=4.52;base.add(jewel);o.jewel=jewel
   const halo=ring(2.68,.08,0xffd06a,.88);halo.position.y=.2;root.add(halo)
  }
  this.scene.add(root);this.objects.set(u.id,o);return o
 }
 event(e,s,me){
  if(e.type==='cough'){this.fx.sound('cough',e.x,e.z,.67);return}

  if(e.type==='clawTell'&&e.target===me.id)this.fx.sound('claw')
  if(e.type==='impact'&&e.skill==='claw'&&Math.hypot(me.x-e.x,me.z-e.z)<10)this.shake=.16
  if(e.type==='impact')this.fx.sound('boom',e.x,e.z,.8)
  if(e.type==='destroy'){if(this.valley.destroy(e.x,e.z,e.r))this.fx.sound('leaves',e.x,e.z);return}
  if(e.type==='retaliate'){
   if(e.target===me.id)this.fx.sound('lock')
   else this.fx.sound('ironHit',e.x,e.z,.65)
   return
  }
  if(e.type==='danger'){if(e.target===me.id)this.fx.sound('alert');return}
  let self=e.source===me.id,a=this.objects.get(e.source)?.a,b=this.objects.get(e.target)?.a
  if(e.type==='hit'&&a?.hero==='rat'&&e.skill==='attack'&&b){
   const o=this.objects.get(e.target)
   if(!o.jaws){o.jaws=instantiate('gnash',false);o.root.add(o.jaws)
    this.enamel??=new T.MeshStandardMaterial({color:0xffedbf,emissive:0xff7827,emissiveIntensity:.48,roughness:.35})
    o.upper=o.jaws.getObjectByName('TopTeeth')
    o.lower=o.jaws.getObjectByName('BottomTeeth')
    o.jaws.traverse(m=>{if(m.isMesh)m.material=this.enamel})
   }
   const attacker=s.units.find(v=>v.id===e.source)
   o.bite=0
   o.biteDuration=clamp((attacker?.swingTime||.295)*.94,.103,.264)
   o.biteAngle=[0,-.27,.28,-.07][attacker?.combo]??-.21
   o.biteHot=!!(attacker?.nicotine||attacker?.nic)
   o.biteHeavy=attacker?.combo===3||e.cheese===3
   o.biteCheese=e.cheese||0
   o.snapped=false
  }
  if(e.type==='cast'&&a){
   a.skill=e.skill
   if(a.hero==='burger'&&!this.opts.noClips)this.clips.play(e.source,e.skill)
  }
  if(self&&e.type==='ignite'){this.kick=e.perfect?6:3;this.shake=e.perfect?.115:.055}
  if(self&&e.type==='withdraw')this.fx.sound('heartbeat')
  if(self&&e.type==='craving')this.fx.sound('heartbeat',e.x,e.z,.36)
  if(self&&e.type==='nicrush'){this.shake=.27;this.kick=12}
  if(self&&a&&!this.opts.quiet){
   if(a.hero==='rat'){
    const lines={misfire:['badflint','badflint2'],ignite:['goodflint','goodflint2'],crash:['smogcough']}
    if(e.type==='nicrush')this.fx.sound('call-niccall')
    else if(e.type==='cast'&&e.slot===3)this.fx.sound('call-fix')
    else if(lines[e.type]&&this.t>=(this.lastRat||0)&&Math.random()<.64){
     const bank=lines[e.type];a.speech=this.fx.sound('call-'+bank[Math.floor(Math.random()*bank.length)]);this.lastRat=this.t+8
    }
   }
   if(a.hero==='kaiser'&&e.type==='cast'&&this.t>=(this.lordTalk||0)){
    const line=['crash','guard','crypt','ascension'][e.slot]
    if(e.slot===3||e.slot!==0&&this.t>=(this.lordSpell||0)||e.slot===0&&me.prime){
     this.fx.sound('call-'+line);this.lordTalk=this.t+2;this.lordSpell=this.t+9
    }
   }
   let line=e.skill==='stand'?'stand':e.skill==='returnCat'&&e.type==='cast'?'returnCat':e.skill==='bigsleep'&&e.type==='cast'?'eagle':null
   if(a.hero==='rat'&&(e.type==='reveal'||e.type==='burst'&&['bait','ashtrail'].includes(e.skill))&&this.t>=(this.lastRat||0)){
     if(Math.random()<.64){
       const bank=(e.type==='reveal'?['hiding','hiding2','raniel2']:['raniel','raniel2','hiding','ash']).filter(n=>n!==this.prevRat)
       this.prevRat=line=bank[Math.floor(Math.random()*bank.length)]
       this.lastRat=this.t+11+Math.random()*8
     }else this.lastRat=this.t+2
   }else if(a.hero==='rat'&&e.type==='cast'&&e.slot===0&&this.t>=(this.lastRat||0)&&Math.random()<.12){
     line=['lash','tunnel','fog','bolt'][e.slot];this.lastRat=this.t+7
   }
   if(a.hero==='crab'&&e.type==='cast'){
    line=({chill:'bober',drift:'miau',napfield:'papers'})[e.skill]||line
    if(this.t<(this.nextChant||0)&&e.slot!==3)line=null
    if(line)this.nextChant=this.t+1.4
   }
   if(e.skill==='chud'&&e.type==='cast'&&this.t>=(this.nextMod||0)){
    this.nextMod=this.t+12;line=this.modFlip?'mod2':'mod';this.modFlip=!this.modFlip
   }
   if(line)a.speech=this.fx.sound('call-'+line)||a.speech
  }
  if(self&&!this.opts.quiet&&a?.hero&&a.hero!=='crab'&&a.hero!=='rat'&&a.hero!=='kaiser'&&e.type==='cast'&&e.slot===3&&this.t>=(a.hero==='burger'?(this.benCall||0):(this.nextCall||0))){
   this.nextCall=this.t+32
   if(a.hero==='burger'){
    this.benCall=this.t+6
    this.benLine=((this.benLine||0)+1)%3
    a.speech=this.fx.sound('call-rush'+(1+this.benLine))
   }else
   if(!a.speech||a.speech()<0){a.speech=this.fx.sound('call-'+a.hero,e.x,e.z,self?1:.6)}
  }
  if(self&&e.type==='burst'&&e.skill==='bait'){this.shake=.28;this.kick=10}
  if(self&&e.type==='burst'&&e.skill==='mace'){this.shake=.26;this.kick=6}
  if(e.type==='attack'&&a){a.attack=0;a.combo=e.combo||a.combo+1;if(a.hero==="kaiser")a.cast=1}
  if(e.type==='cast'&&a){a.cast=0;a.slot=e.slot;if(self){this.kick=e.slot===3?7:2.7;this.shake=e.slot===3?.14:.05}}
  if(e.type==='hit'){
   if(b)b.hit=1
   if(e.target===me.id)this.shake=max(this.shake,min(.15,e.amount*.0006))
   if(self)this.shake=max(this.shake,.037)
  }
  if(e.type==='death'&&b?.kind!=='minion')this.shake=.18
  if(self&&me.hero==='pickle'){
    if(e.type==='burst'&&e.skill==='buckshot')this.shake=.12
    if(e.type==='hit')this.shake=max(this.shake,e.amount>120?.09:.052)
    if(e.type==='burst'&&['finish','broc','quake','five'].includes(e.skill)){
     this.shake=e.skill==='finish'?.26:.14;this.kick=3.8
    }
  }
  this.fx.event(e,s,self)
 }
 render(dt,s,me,input,local){
  let t=this.t+=dt
  const cam=this.camera,forwardX=sin(input.yaw),forwardZ=cos(input.yaw),k=1-exp(-dt*13)
  this.sprint+=((me.glider?1.46:Number(me.sprinting||0))-this.sprint)*k
  let fov=(me.nic?7:0)+(s.tide?82:innerWidth<innerHeight?74:59)+this.sprint*5+this.kick
  this.focusC=(this.focusC||0)+((me===local&&me.drag?1:0)-(this.focusC||0))*k
  cam.fov=fov-this.focusC*5;cam.setViewOffset(innerWidth,innerHeight,0,innerHeight*(s.tide?-.03:.07),innerWidth,innerHeight)
  const grow=me.mog?.84:me.broc?clamp((17.55-me.broc)/1.55,0,1):(me.shrink||0)/.85
  const giant=this.giant=(this.giant||0)+(grow-(this.giant||0))*k
  this.focus.set(me.x,1.66,me.z)
  const j=this.opts.shake?this.shake:0
  this.jx=sin(t*112)*j;this.jy=sin(t*154)*j
  const ray=shoulder(me,input,cam.aspect,this.sprint,giant,this.jx,this.jy)
  const rightX=-forwardZ,rightZ=forwardX,follow=-ray.cx*forwardX-ray.cz*forwardZ
  cam.position.set(me.x+ray.cx,ray.cy,me.z+ray.cz)
  cam.lookAt(me.x+ray.tx,ray.ty,me.z+ray.tz)
  const lord=s.throne&&s.units.find(v=>v.id===s.throne.id)
  if(lord&&!this.opts.noClips){
   const progress=1-s.throne.left/1.1,theta=lord.yaw-.64+.88*progress,radius=4.6+progress*1.1
   const high=lord.y+(s.tide?ground(lord.x,lord.z):0)
   cam.clearViewOffset();cam.position.set(lord.x+radius*sin(theta),high+1.12+progress*3.1,lord.z+radius*cos(theta))
   cam.lookAt(lord.x,high+2.12*regaliaScale(lord),lord.z)
  }
  if(s.tide){
   if(s.tide.film)tideCam(cam,s)
   else if(!lord||this.opts.noClips)cam.position.y+=ground(me.x,me.z)

  }
  if(me.channel&&me===local&&!this.opts.noClips&&!lord&&!s.tide?.film){
   const p=1-me.channel/2,y=me.y+(s.tide?ground(me.x,me.z):0),a=me.yaw-1.56-.46*p
   const r=19-11*p*p
   cam.clearViewOffset();cam.position.set(me.x+r*sin(a),y+4+p*1.3,me.z+r*cos(a))
   cam.lookAt(me.x+sin(me.yaw)*6*(1-p),y+2+5*(1-p),me.z+cos(me.yaw)*6*(1-p))
  }
  this.valley.update(dt,t,cam)
  this.shake*=exp(-13*dt);this.kick*=exp(-9*dt)
  this.visibility.begin(cam)
  this.light(me.x,me.z)
  s.wells?.forEach((well,j)=>{
   let w=this.springs[j]
   if(!w){w=this.springs[j]=spring();w.group.position.set(well.x,.1,well.z);this.scene.add(w.group)}
   w.cross.visible=!well.cd;w.cross.position.y=1.22+.145*sin(t*3+j)
   w.cross.quaternion.copy(cam.quaternion);w.circle.material.opacity=well.cd?.13:.89
   w.group.children[1].visible=!well.cd
  })
let alive=new Set()
  for(let u of s.units){
   if(u.egg)continue
   alive.add(u.id)
   let o=this.objects.get(u.id)
   if(o&&o.hero!==u.hero){this.remove(o);this.objects.delete(u.id);o=null}
   if(!o)o=this.add(u)
   const {a,body,root,base}=o
   if(u.titan){
    root.position.set(0,0,-18);base.rotation.y=u.yaw;titan(body,u,s.time);this.flood.update(s,dt,t,body);continue
   }
   if(u.ghost||o.soul)this.haunt(o,u,dt,t)
   a.duck=smooth(a.duck||0,u.duck?1:0,dt*17)
   if(o.jewel)o.jewel.rotation.y=t*1.67
   a.dt=dt;a.time=t+u.id*.374
   a.dead=u.dead?min(1,a.dead+dt/.54):0
   if(u.hero==='rat'){
    a.cough=u.cough;a.withdrawal=u.withdrawal;a.crash=u.crash;Object.assign(a,{pack:u.pack,batch:u.batch,litCount:u.litCount,drag:u.drag,nic:u.nic,channel:u.channel,exhale:u.exhale,nicotine:u.nicotine,nicTotal:u.nicTotal,misfire:u.misfire})
    this.packetPose(body,a)
    a.cove=!!s.tide;a.plunge=u.plunge;a.erupt=u.erupt;a.drag=u.drag;a.dig=u.dig;a.escape=u.escape
    if((u.dig||u.escape||u.exhale)&&t>(o.dust||0)){
      o.dust=t+.047
      if(u.exhale)a.spark.getWorldPosition(v)
      if(u.escape||u.dig)this.fx.puff(u.x+.35*sin(t*31),.29+(s.tide?ground(u.x,u.z):0),u.z+.27*cos(t*37),.24,0xffab4b,2)
      this.fx.puff(u.exhale?v.x:u.x,u.exhale?v.y+.09:.18+(s.tide?ground(u.x,u.z):0),u.exhale?v.z:u.z,u.exhale?.22:u.dig?.9:1.04,u.exhale?0xaaaebb:u.dig?0x8c6748:0x635347,2)
    }
   }
   root.visible=a.dead<1
   if(!root.visible)continue

   if(o.jaws){
    const f=o.bite/o.biteDuration
    o.jaws.visible=f<1
    if(o.jaws.visible){
     // Give even a fast bite one fully open frame and one closed frame.
     const close=f>=.38999?1:clamp((f-.21)/.18,0,1),after=clamp((f-.39)/.61,0,1)
     const gap=(.65+.16*sin(PI*min(1,f/.36)))*(1-close**3)+.06*sin(PI*after)**2
     const punch=exp(-after*11)*Number(close>=1)
     const size=(u.kind==='minion'?1.04:u.hero==='rat'?1.25:1.45)*(o.biteHeavy?1.12:1)*(1+.063*o.biteCheese)*(1-T.MathUtils.smoothstep(f,.68,1))
     const y=(u.y||0)+(u.kind==='minion'?.76:u.hero==='rat'?.97:u.broc?2.16:1.51)
     o.jaws.quaternion.copy(cam.quaternion);o.jaws.rotateZ(o.biteAngle*(1-.48*after))
     o.jaws.position.set(0,y,0);o.jaws.translateZ(1.03)
     o.jaws.scale.set(size*(1+.32*punch),size*(1-.16*punch),size)
     o.upper.position.y=gap
     o.lower.position.y=-gap
     if(close>=1&&!o.snapped){
      o.snapped=true
      this.fx.chomp(o.x,y+(s.tide?ground(o.x,o.z):0),o.z,o.biteHot,o.biteHeavy,o.biteCheese)
     }
     o.bite=min(o.bite+dt,(o.snapped?1:.39)*o.biteDuration)
    }
   }
   const mag=Math.hypot(u.vx,u.vz)||1
   a.forward=u.kind==="champ"?(u.vx*sin(u.yaw)+u.vz*cos(u.yaw))/mag:1; a.strafe=u.kind==="champ"?(-u.vx*cos(u.yaw)+u.vz*sin(u.yaw))/mag:0
   a.sprint=Boolean(u.sprinting||u.nic&&!u.drag&&!u.channel);a.air=u.y||0;a.reload=1-(u.reload||0)/1.15;a.fury=!!u.fury;a.ult=!!(u.glider||u.inferno||(a.cast<1&&a.slot===3))
   let d=Math.hypot(o.x-u.x,o.z-u.z)
   if(d>.0002)o.lastTravel=t
   const traveling=u.kind==='champ'?((t-(o.lastTravel??-1))<.052?Math.hypot(u.vx,u.vz)/6:0):d/max(.001,dt*3)
   a.move=smooth(a.move,min(1,traveling),dt*20)
   if(a.move<.001)a.move=0
   a.attack=min(1,a.attack+dt/(u.hero==='rat'?u.swingTime||.29:u.hero==='kaiser'?u.swingTime||.46:u.hero==='burger'?(u.glider?.085:.16):u.human?.46:u.broc?.62:u.hero==="pickle"?u.swingTime||.46:.32));a.cast=min(1,a.cast+dt/(u.hero==="rat"&&a.slot===0?.24:u.hero==="kaiser"&&a.slot===0?.92:u.hero==="pickle"&&!u.broc?([.7,.5,.48][a.slot]||.55):.55));a.hit=max(0,a.hit-dt/.22)
   o.x=u.x;o.z=u.z
   if(u.hero==='pickle'&&u.kind==='champ')shuffle(o,u,dt)
   else o.yaw=toAngle(o.yaw,u.yaw,dt*23)
   if(u.kind==='champ')stride(o,u,dt,this.fx.footstep,s.mode)
   root.position.set(o.x,s.tide?ground(o.x,o.z):0,o.z)
   base.position.y=a.air-(u.escape?3*min(1,(.9-u.escape)*8,u.escape*8):0)-(u.buried?min(1,u.buried*6,(1-u.buried)*12)*(u.hero==="rat"?.56:u.broc?2.2:1.03):0)-(u.dig?3*min(1,(2-u.dig)*6,u.dig*9):0)
   base.rotation.y=o.yaw
   if(s.tide){
    const slide=u.evade?sin(Math.PI*u.evade/.35):0
    base.rotation.order='YXZ'
    base.rotation.z=-.42*slide*((u.eX||0)*cos(o.yaw)-(u.eZ||0)*sin(o.yaw))
    base.rotation.x=.36*slide
   }
   a.clock=s.time
   a.regalia=(regaliaScale(u)-1)/1.5
   const size=regaliaScale(u)*(u.nic?1.18:1)*(u.size||1)*(u.inferno?1.23:1)*(u.kind==='minion'?(u.ranged?.87:1)*(1+.095*(u.buff||0)):1)
   base.scale.setScalar(size*(1-a.dead**7))
   base.scale.y*=1-a.duck*(u.hero==='rat'?.36:u.hero==='crab'?.31:.22)
   if(o.edge){
    let enemy=u.team!==me.team
    const locked=u.target===me.id&&enemy
    o.edge.material.color.setHex(locked?0xff6026:colors[u.team%colors.length])
    o.edge.material.opacity=u.dead?0:locked?.85+.15*sin(t*17):enemy?.74:.22
    o.area.material.opacity=u.dead?0:enemy?(Math.hypot(u.x-me.x,u.z-me.z)<u.range?.23+sin(t*11)*.09:.09):.03
   }
   if(u.kind==='tower'||u.kind==='core'){
    const dx=u.x-cam.position.x,dz=u.z-cam.position.z
    base.visible=!(dx*forwardX+dz*forwardZ<follow-.6&&Math.abs(dx*rightX+dz*rightZ)<u.r+1)
   }
   const inView=u.kind!=='champ'||u===me||u===local||this.visibility.seen(o,u)
   if(u.kind==='champ')base.visible=inView||(!this.opts.lite&&root.position.distanceToSquared(cam.position)<225)
   if(u.hero==='rat'&&s.tide){
    a.floor={}
    for(const [name,x,z] of [['ForeL',-.31,.54],['ForeR',.31,.54],['RearL',-.38,-.8],['RearR',.38,-.8]])
     a.floor[name]=ground(u.x+x*cos(o.yaw)+z*sin(o.yaw),u.z-x*sin(o.yaw)+z*cos(o.yaw))-root.position.y
   }
   if(u.hero==='crab'){
    a.local=u===me;a.human=u.human
    o.fn(body,a)
    if(u.human&&!o.walker){o.walker=instantiate('kacper',false);base.add(o.walker)}
    if(o.walker&&(u.human||u.turnPage)){
      const pose={...a,ult:false,slot:-1}
      grill(o.walker,pose)
      if(inView)facePose(o.walker,pose)
    }
    carryBook(o,a,u,s.shots)
   }else o.fn(body,a,u)
   special(this,o,u,s,t,instantiate)
   if(a.gait&&a.move>.01&&Math.hypot(u.x-me.x,u.z-me.z)<16){
    for(const [key,step] of Object.entries(a.gait.legs)){
     if(u.hero==="rat"&&!a.sprint&&Math.abs(+key)===1)continue
     const size=a.gait.scale||1,px=(step.px+step.x)*size,pz=(step.baseZ+step.z)*size
     this.fx.contact(u.x+px*cos(o.yaw)+pz*sin(o.yaw),u.z-px*sin(o.yaw)+pz*cos(o.yaw),step.lift,u.hero)
    }
   }
   a.sleep=u.sleep||0
   if(u.kind==='minion'){
    if(!this.sharedFace){
     this.sharedFace=body
     facePose(body,a)
     this.faceMaterial=body.getObjectByName('Photo')?.material
    }else if(this.faceMaterial&&!o.sharedFace){
     const photo=body.getObjectByName('Photo')
     if(photo)photo.material=this.faceMaterial
     o.sharedFace=true
    }
    if(this.faceFrame!==t){facePose(this.sharedFace,a);this.faceFrame=t}
   }else if(inView||o.prepared===undefined)facePose(body,a)
   dream(body,a)
   setDetail(o,cam,this.opts.lite,u===me)
   if(u.kind==="champ"&&o.prepared!==!!this.opts.lite){
    this.warmQueue.push(o.root);o.prepared=!!this.opts.lite
   }
  }
  for(let [id,o] of this.objects)if(!alive.has(id)){this.remove(o);this.objects.delete(id)}
  this.clips.update(dt,cam,this.objects,me)

  updateBober(this.scene,s,dt,this.objects)
  this.fx.setClips?.(!this.opts.noClips)
  if(s.tide){
    const shift=v=>({...v,y:(v.y||0)+ground(v.x,v.z)})
    this.fx.update(dt,{...s,units:s.units.map(shift),shots:s.shots.map(shift)},this.objects,me)
  }else this.fx.update(dt,s,this.objects,me)
  spectres(s,cam,t,this.opts)
  this.waveBatch.update(this.objects,cam)
  this.finish(this.scene,cam,this.stage.visible,this.opts.lite)
  if(me===local)closeup(this,me)
 }
}
