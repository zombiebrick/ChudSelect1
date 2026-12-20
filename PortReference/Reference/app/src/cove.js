import * as T from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {unzlibSync} from 'fflate'
import file from '../../cove/cove.glb'

let template,loading
export function loadCove(){
 return loading??=new GLTFLoader().parseAsync(unzlibSync(file).buffer,'').then(g=>template=g.scene)
}
const noise=`
float hash21(vec2 p){
 vec3 q=fract(p.xyx*vec3(.1031,.1030,.0973));
 q+=dot(q,q.yzx+33.33);
 return fract((q.x+q.y)*q.z);
}
float wave(vec2 p){
 vec2 a=floor(p),f=fract(p);
 f=f*f*(3.-2.*f);
 return mix(mix(hash21(a),hash21(a+vec2(1.,0.)),f.x),mix(hash21(a+vec2(0.,1.)),hash21(a+1.),f.x),f.y);
}
float fractal(vec2 p){return .54*wave(p)+.29*wave(p*2.21)+.17*wave(p*5.07);}
`
const floorShader=`
vec2 q=place.xz;
float moss=smoothstep(.24,1.3,place.y+fractal(q)*.64);
float dirt=wave(q*2.)*.36+wave(q*.12)*.96+wave(q*23.)*.29;
vec3 beach=mix(vec3(.109,.117,.098),vec3(.35,.265,.17),dirt*.81);
vec3 weed=mix(vec3(.025,.052,.034),vec3(.217,.258,.085),dirt*.76);
diffuseColor.rgb=mix(beach,weed,moss)*(.31+.87*dirt);
diffuseColor.rgb*=.7+.3*smoothstep(.02,.28,place.y);
float tideMark=.15+.025*sin(clock*1.7+q.x*.4+q.y*.25)+.053*(wave(q*4.1+clock*.18)-.5);
diffuseColor.rgb+=vec3(.33,.49,.5)*(1.-smoothstep(.0,.048,abs(place.y-tideMark)))*(.18+.64*wave(q*6.+clock*.3));
`
const rockShader=`
vec2 st=vec2(place.x+place.z,place.y);
float grit=fractal(st*.56)+.18*wave(st*9.);
diffuseColor.rgb*=.41+grit;
`
const waterShader=`
vec2 q=place.xz;
float chop=fractal(q*vec2(1.2,5.)+clock*vec2(.13,-.65));
float crest=fractal(q*vec2(.7,2.6)+clock*vec2(-.45,.62));
vec3 v=normalize(cameraPosition-place);
float fresnel=pow(1.-clamp(v.y+.14*(chop-.5),0.,1.),3.);
float shine=smoothstep(.695,.82,.57*chop+.43*crest);
float shoal=wave(.27*q+.19*chop);
vec3 col=mix(vec3(.006,.077,.096),vec3(.034,.36,.31),.38*shoal+.65*crest);
col=mix(col,vec3(.42,.66,.72),fresnel*.8);
col+=shine*vec3(.84,1.,.9);
diffuseColor=vec4(col,.45+.41*fresnel+.14*shine);
`
const fallsShader=`
float f=fractal(vec2(place.x*2.8,(place.y+clock*13.)*.35));
float bands=wave(vec2(place.x*4.,place.y*.11+clock));
float mist=(1.-smoothstep(.0,3.6,place.y))*(.85+.15*sin(7.*place.x+clock));
vec3 froth=mix(vec3(.184,.47,.58),vec3(1.),smoothstep(.4,.83,f+.27*bands)+mist*.54);
diffuseColor=vec4(froth,clamp(.27+.56*f+.16*bands+mist*.5,0.,1.));
`
const skyShader=`
vec3 dir=normalize(place-cameraPosition);
vec3 sun=normalize(vec3(-.42,.55,-1.));
float lift=max(dir.y,0.);
vec2 p=dir.xz/(lift+.13)*1.8;
float fogbank=fractal(p+.016*clock);
float clouds=smoothstep(.24,.74,fogbank+.18*fractal(p*4.+clock*.03));
float light=max(dot(dir,sun),0.);
vec3 gradient=mix(vec3(.50,.70,.72),vec3(.018,.074,.135),smoothstep(.0,.65,lift));
gradient=mix(gradient,mix(vec3(.66,.74,.76),vec3(.129,.186,.221),fogbank)*(.66+.62*light),clouds);
gradient+=vec3(1.,.67,.35)*(pow(light,7.)*.47+pow(light,130.)*.56+smoothstep(.998,.999,light));
diffuseColor.rgb=mix(vec3(.39,.57,.64),gradient,smoothstep(0.,.21,lift));
`
export function cove(scene,opts={}){
 const root=new T.Group(),clock={value:0},oldFog=scene.fog,oldSky=scene.background
 let active=true
 scene.add(root)
 scene.background=new T.Color(0x9abac9)
 scene.fog=new T.FogExp2(0x9fbfc9,.0084)
 const lights=scene.children.filter(n=>n.isLight).map(l=>[l,l.color.clone()])
 for(const [l] of lights)l.color.setHex(l.isHemisphereLight?0xd2f1ff:l.castShadow?0xffdfbe:0x91daff)
 function material(code,params={},lit=true){
  const m=lit?new T.MeshStandardMaterial(params):new T.MeshBasicMaterial(params)
  m.customProgramCacheKey=()=>code
  m.onBeforeCompile=s=>{
   s.uniforms.clock=clock
   s.vertexShader='varying vec3 place;\n'+s.vertexShader.replace('#include <begin_vertex>',`#include <begin_vertex>
    place=(modelMatrix*vec4(position,1.)).xyz;
   `)
   s.fragmentShader='varying vec3 place;uniform float clock;\n'+noise+s.fragmentShader.replace('#include <color_fragment>','#include <color_fragment>\n{'+code+'}\n')
  }
  return m
 }
 const sky=new T.Mesh(new T.SphereGeometry(187,32,18),material(skyShader,{side:T.BackSide,depthWrite:false,fog:false},false))
 sky.renderOrder=3
 root.add(sky)
 function mount(){
  if(!active)return
  const model=template.clone()
  const liquid={transparent:true,depthWrite:false,side:T.DoubleSide,forceSinglePass:true}
  const mats={
   Foreshore:material(floorShader,{roughness:.8}),
   Basalt:material(rockShader,{vertexColors:true,roughness:.89}),
   Spire:material(rockShader,{side:T.DoubleSide,vertexColors:true,roughness:.59,metalness:.14}),
   Sedge:new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide}),
   Tide:material(waterShader,liquid,false),
   Falls:material(fallsShader,liquid,false)
  }
  model.traverse(o=>{
   if(!o.isMesh)return
   o.material=mats[o.name];o.receiveShadow=!o.material.transparent
   if(o.name==='Tide')o.renderOrder=-1
   if(o.name==='Falls')o.renderOrder=-2
  })
  root.add(model)
 }
 if(template)mount();else loadCove().then(mount)
 return {
  update(dt,t,cam){clock.value=t;sky.position.copy(cam.position)},
  destroy(){return false},
  dispose(){
   active=false
   root.removeFromParent()
   root.traverse(o=>{if(o.isMesh)o.material.dispose()})
   sky.geometry.dispose()
   scene.fog=oldFog;scene.background=oldSky
   for(const [l,c] of lights)l.color.copy(c)
  }
 }
}
