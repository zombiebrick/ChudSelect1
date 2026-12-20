import * as T from 'three'

// Each rest frame uses the original GLB image. Landmarks are in top-down
// image UVs, except that the two expressions on Ben's atlas use cell UVs.
// Eyes are specified by center and two radii, independently for each eye.
const marks={
 crab:{
  left:[.296,.367,.105,.039],right:[.702,.356,.105,.040],
  lip:[.501,.782,.217,.065],edge:[.505,.532,.466,.492],
  rim:[0x564b41,0xdeceb7], lid:.94, jaw:.014
 },
 rat:{
  left:[.462,.312,.067,.045],right:[.706,.312,.068,.045],
  lip:[.585,.806,.119,.074],edge:[.575,.567,.304,.552],
  rim:[0x543b29,0xa27e5e],lid:.74,jaw:.012
 },
 pickle:{
  left:[.214,.275,.113,.035],right:[.722,.278,.108,.037],
  lip:[.461,.789,.178,.089],edge:[.493,.499,.446,.471],
  rim:[0x5d8738,0x769947],lid:.98,jaw:.022
 },
 burger:{
  left:[.321,.378,.103,.036],right:[.706,.378,.104,.036],
  lip:[.51,.761,.211,.081],edge:[.5,.496,.478,.49],
  rim:[0xb16125,0xcc843e],lid:.95,jaw:.022
 },
 chuddle:{
  left:[.409,.365,.072,.027],right:[.789,.328,.059,.023],
  lip:[.613,.714,.152,.055],edge:[.5,.5,.499,.499],
  rim:[0x235443,0x2e7861],lid:.76,jaw:.008
 }
}
const rigs=new WeakMap()
const vec=a=>({value:new T.Vector4(...a)})
const common=`
 uniform vec4 lEye,rEye,mouth,border,pose;
 uniform vec2 gaze;
 uniform float smile,atlasScale,jawTravel;
 vec2 cellUV(vec2 uv){return vec2(uv.x*atlasScale,uv.y);}
 float patchWeight(vec2 p,vec4 feature){
   vec2 q=(p-feature.xy)/feature.zw;
   return exp(-dot(q,q));
 }
`
const faceVertex=`
 #include <begin_vertex>
 vec2 fuv=cellUV(vMapUv);
 // Move the lower lip and the muzzle on the actual face surface.
 vec4 jaw=mouth;
 jaw.y+=jaw.w*.8;
 jaw.zw*=vec2(1.16,1.47);
 float edgeLock=1.-smoothstep(.78,1.,length((fuv-border.xy)/border.zw));
 float open=patchWeight(fuv,jaw)*pose.y*edgeLock;
 transformed.y-=jawTravel*open;
 transformed.z+=jawTravel*.46*open;
 vec4 browL=lEye,browR=rEye;
 browL.y-=lEye.w*1.95;browR.y-=rEye.w*1.95;
 browL.zw*=vec2(1.42,2.04);browR.zw*=vec2(1.42,2.04);
 transformed.y+=jawTravel*pose.z*(patchWeight(fuv,browL)+patchWeight(fuv,browR))*edgeLock;
 transformed.z+=.004*pose.w*edgeLock;
`
const skin=`
 uniform vec3 rimTop,rimBase;
 uniform float lidShade,cute;
 vec3 sourcePhoto(vec2 p){
   vec2 uv=vec2(clamp(p.x,.001,.999)/atlasScale,clamp(p.y,.001,.999));
   vec3 neutral=texture2D(map,uv).rgb;
   if(atlasScale>1.5 && smile>.0001){
     vec3 grin=texture2D(map,uv+vec2(.5,0.)).rgb;
     neutral=mix(neutral,grin,smile);
   }
   return neutral;
 }
 // Close the lids across an almond-shaped opening. Pigment is sampled
 // immediately above and below each eye so the owner's skin is preserved.
 vec3 lids(vec3 c,vec2 p,vec4 eye){
   vec2 q=(p-eye.xy)/eye.zw;
   if(abs(q.x)>1.27||abs(q.y)>1.39)return c;
   float x2=q.x*q.x;
   float h=max(.08,1.-x2*.76);
   float coverage=(1.-smoothstep(.78,1.13,abs(q.x)))*
       (1.-smoothstep(h*.88,h+.25,abs(q.y)));
   float glance=1.-smoothstep(.30,1.04,length(vec2(q.x*1.35,q.y)));
   c=mix(c,sourcePhoto(p-gaze*eye.zw*glance),coverage);
   float motion=pose.x;
   if(motion<.001)return c;
   float resting=.25-.25*x2;
   float upper=mix(-h-.25,resting+.065,motion);
   float lower=mix(h+.25,resting-.065,motion);
   float a=1.-smoothstep(upper-.10,upper+.045,q.y);
   float b=smoothstep(lower-.07,lower+.12,q.y);
   vec2 patchUV=vec2(p.x,eye.y+eye.w*(-1.225+.31*x2+.115*q.y));
   vec3 flesh=sourcePhoto(patchUV)*lidShade;
   flesh=mix(flesh,sourcePhoto(vec2(p.x,eye.y+eye.w*(1.34-.32*x2+.086*q.y))),b*.86);
   float lash=1.-smoothstep(.045,.185,abs(q.y-upper));
   flesh*=1.03-.16*abs(q.y)-.62*lash;
   return mix(c,flesh,coverage*min(1.,max(a,b)+lash*.45)*smoothstep(.0,.24,motion));
 }
 vec3 animatedFace(vec2 p){
    // Displace existing lip pixels away from their seam, tapering at both corners.
    vec2 q=(p-mouth.xy)/mouth.zw;
    float curve=q.y+.11*q.x*q.x;
    float shape=atlasScale>1.5?1.0+.27*pose.y-.09*pose.z:1.;
    float widthMask=max(0.,1.-q.x*q.x*shape);
    float gap=pose.y*widthMask*.54;
    float above=-.31*gap,below=gap;
    float offset=mix(above,below,smoothstep(above-.001,below+.001,curve));
    vec2 warped=p;
    warped.y-=mouth.w*offset*(1.-smoothstep(.55,1.78,abs(curve)));
    vec3 tex=sourcePhoto(warped);
    float opening=smoothstep(above-.046,above+.046,curve)*(1.-smoothstep(below-.046,below+.046,curve))*smoothstep(.013,.105,gap);
    vec3 cavity=mix(vec3(.017,.004,.004),vec3(.16,.035,.032),smoothstep(.49,.94,curve/max(.01,gap))*widthMask);
    tex=mix(tex,cavity,opening);

    tex=lids(tex,p,lEye);tex=lids(tex,p,rEye);
    if(cute>0.001){
      vec2 f=vec2(abs(p.x-.5),p.y);
      float eye=length(vec2(max(0.,abs(f.x-.202)-.091),abs(f.y-.36)-.63*(f.x-.11)));
      float smileLine=abs(length(vec2(f.x,(f.y-.783)*1.18))-.089);
      float ink=min(eye,min(max(smileLine,.783-f.y),max(abs(f.y-.783),f.x-.113)));
      vec2 blush=(f-vec2(.236,.59))/vec2(.139,.082);
      vec3 toon=mix(vec3(.95,.71,.49),vec3(.99,.19,.29),.78*exp(-dot(blush,blush)));
      toon=mix(toon,vec3(.021,.009,.014),1.-smoothstep(.012,.022,ink));
      tex=mix(tex,toon,cute*(1.-smoothstep(.36,.50,length((p-vec2(.5,.55))*vec2(1.,.88)))));
    }
    vec2 local=(p-border.xy)/border.zw;
    float r=length(local);
    float phi=atan(local.y,local.x+.00001);
    float fur=.018*sin(phi*107.+r*9.)+.016*sin(phi*245.-r*22.)+.014*sin(phi*411.);
    float blend=smoothstep(.765,1.006,r+fur);
    vec3 surrounding=mix(rimTop,rimBase,smoothstep(-.75,.8,local.y));
    float edgeDetail=clamp(.73+.66*dot(tex,vec3(.3,.6,.1))+fur*3.2,.58,1.4);
    return atlasScale>1.5?tex:mix(tex,surrounding*edgeDetail,blend*.98);
 }
`
function setup(node,type){
 const data=marks[type]
 const m=node.material=node.material.clone()
 const u={cute:{value:0},lEye:vec(data.left),rEye:vec(data.right),mouth:vec(data.lip),border:vec(data.edge),
   pose:vec([0,0,0,0]),smile:{value:0},gaze:{value:new T.Vector2()},
   rimTop:{value:new T.Color(data.rim[0])},rimBase:{value:new T.Color(data.rim[1])},
   atlasScale:{value:type==='burger'?2:1},lidShade:{value:data.lid},jawTravel:{value:data.jaw}}
 m.emissiveMap=null;m.emissive.setScalar(0);m.roughness=.86
 m.customProgramCacheKey=()=>'gb-face-v1'
 m.onBeforeCompile=shader=>{
   Object.assign(shader.uniforms,u)
   shader.vertexShader=common+shader.vertexShader.replace('#include <begin_vertex>',faceVertex)
   shader.fragmentShader=common+shader.fragmentShader.replace('#include <map_pars_fragment>','#include <map_pars_fragment>\n'+skin)
     .replace('#include <map_fragment>',`
      vec3 photo=animatedFace(cellUV(vMapUv));
      diffuseColor.rgb*=photo;
      totalEmissiveRadiance+=photo*.147;
     `)
 }
 return {type,m,u,seed:node.id*2.399,hold:0}
}
function animateFace(r,a){
 const {time,dt,menu,attack,hit,cast,dead,ult}=a
 const {u,type}=r
 u.cute.value=type==='crab'&&!a.human?T.MathUtils.smoothstep(a.cute||0,.41,.88):0
 const t=time+(menu?0:r.seed)
 const blink=(x)=>T.MathUtils.smoothstep(x,0,.078)*(1-T.MathUtils.smoothstep(x,.119,.245))
 const strike=Math.sin(attack*Math.PI)**2,castPower=Math.sin(cast*Math.PI)**2
 const lid=Math.max(blink(t%4.83-1.51),blink(t%7.41-5.37),blink(t%7.41-5.69),
     .94*hit,dead,a.sleep?1:0,.2*strike)
 const idle=Math.sin(2.41*t)
 const eyebrows=.116*idle+.49*castPower-.48*strike-.42*hit
 const loudness=a.speech?.()??-1
 const voice=r.open=T.MathUtils.damp(r.open||0,Math.max(0,loudness),loudness>(r.open||0)?48:23,dt)
 const murmur=menu&&type!=='burger'?.47*Math.pow(Math.max(0,Math.cos(1.38*t)),6)*(.56+.44*Math.sin(15*t)):0
 const jaw=a.sleep||dead?0:loudness>=0?voice:Math.max(voice,murmur,.44*strike,.62*castPower,.55*hit)
 u.pose.value.set(lid,jaw,eyebrows,idle)
 u.gaze.value.set(.083*Math.tanh(4*Math.sin(1.76*t))*(1-strike),.043*Math.sin(2.49*t))
 if(type==='burger'){
   r.hold=Math.max(0,r.hold-dt)
   if(ult||cast<.76||attack<.62||menu&&time%6>3.28)r.hold=.21
   const grin=(loudness<0&&!hit&&!dead&&r.hold>0)?1:0
   u.smile.value=T.MathUtils.damp(u.smile.value,grin,24,dt)
   if(Math.abs(grin-u.smile.value)<.002)u.smile.value=grin
 }
}
export function facePose(model,a){
 let rig=rigs.get(model)
 if(rig===undefined){
   const node=model.getObjectByName('BenFace')||model.getObjectByName('Portrait')||model.getObjectByName('Visor')||model.getObjectByName('Photo')
   rig=a.hero!=="kaiser"&&node?.material?.map?setup(node,a.hero||'chuddle'):null
   rigs.set(model,rig)
 }
 if(rig)animateFace(rig,a)
 if(a.speech&&a.speech()<0)a.speech=null
}
export function releaseFace(model){
 const rig=rigs.get(model)
 if(rig)rig.m.dispose()
 rigs.delete(model)
}
