import * as T from 'three'
import {ground} from './coveHeight.js'
const {sin,cos,PI,min,max}=Math
const sat=x=>min(1,max(0,x))
const point=new T.Vector3()
export function panel(u,w,h){
 const width=min(w*.44,h*.83),height=width/1.5
 const alpha=u.drag?sat((1.8-u.drag)*10):u.exhale?sat((u.exhale-.04)/.22):sat(u.misfire/.22)
 return {width,height,x:w-width-w*.022,y:h*.045,alpha}
}
function feed(view){
 const cam=new T.PerspectiveCamera(37,1.5,.035,8)
 const portrait=new T.Scene()
 portrait.matrixWorldAutoUpdate=false
 const lamp=new T.PointLight(0xff731f,0,2.3)
 const sun=new T.DirectionalLight(0xffe4be,2.68)
 sun.position.set(-25,40,18)
 portrait.add(new T.HemisphereLight(0xe0edff,0xddc7aa,1.21),sun,lamp)
 portrait.updateMatrixWorld(true)
 const target=new T.WebGLRenderTarget(view.opts.lite?360:540,view.opts.lite?240:360)
 const screen=new T.Scene(),eye=new T.OrthographicCamera(-1,1,1,-1,0,2)
 const mat=new T.ShaderMaterial({uniforms:{photo:{value:target.texture},alpha:{value:0},clock:{value:0}},transparent:true,depthWrite:false,depthTest:false,
 vertexShader:'varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}',
 fragmentShader:`uniform sampler2D photo;uniform float alpha,clock; varying vec2 v;
 void main(){
 vec2 q=v-.5;
 vec4 tex=texture2D(photo,v);
 float a=tex.a*smoothstep(0.,.18,v.y);
 vec3 rgb=tex.rgb;
 rgb*=vec3(1.21,1.,.87)*(1.32-2.35*dot(q,q));
 rgb+=.016*fract(sin(dot(floor(v*vec2(640.,288.)),vec2(41.3,29.1))+clock)*14711.);
 gl_FragColor=vec4(rgb,a*alpha*.87);
 #include <colorspace_fragment>
 }`})
 screen.add(new T.Mesh(new T.PlaneGeometry(2,2),mat))
 return {portrait,lamp,cam,target,screen,eye,mat,next:0}
}
export function closeup(view,u){
 if(view.opts.noClips||u.dead||u.hero!=='rat')return
 const warm=!view.feed
 if(!warm&&!u.drag&&!u.exhale&&!u.misfire)return
 const o=view.objects.get(u.id)
 if(!o?.a.cig)return
 const r=view.renderer,f=view.feed??=feed(view)
 const {cam,screen,eye,mat,target}=f
 const {width,height,x,y,alpha}=panel(u,innerWidth,innerHeight)
 if(view.t>=f.next){
  f.next=warm?0:view.t+1/(view.opts.lite?20:30)-.001
  const yaw=o.yaw+.48
  o.body.getObjectByName('Head').getWorldPosition(point)
  const d=3.18-.53*(1-u.drag/1.8)
  cam.position.set(point.x+d*sin(yaw),point.y+.36,point.z+d*cos(yaw))
  cam.lookAt(point.x+.38*sin(o.yaw),point.y+.09,point.z+.38*cos(o.yaw))
  const {portrait,lamp}=f,oldColor=r.getClearColor(new T.Color()),oldAlpha=r.getClearAlpha()
  // Borrow the finished world matrices without reparenting or updating the entire level.
  o.a.flame.getWorldPosition(lamp.position);lamp.updateMatrixWorld()
  lamp.intensity=o.a.lamp.intensity
  portrait.children.push(o.body)
  if(warm)r.compile(o.body,cam,portrait)
  const props=warm?[o.a.fire,o.a.cig,o.a.box,o.a.match,o.a.flame,o.a.spark]:[]
  const restore=props.map(m=>m.visible)
  try{
   for(const m of props)m.visible=true
   r.setClearColor(0,0);r.setRenderTarget(target);r.render(portrait,cam)
  }finally{
   props.forEach((m,i)=>m.visible=restore[i])
   portrait.children.pop()
   r.setRenderTarget(null);r.setClearColor(oldColor,oldAlpha)
  }
 }
 mat.uniforms.clock.value=view.t;mat.uniforms.alpha.value=warm?0:alpha
 const old=r.autoClear
 r.autoClear=false
 try{r.setViewport(x,innerHeight-y-height,width,height);r.render(screen,eye)}
 finally{r.setViewport(0,0,innerWidth,innerHeight);r.autoClear=old}
}
export function special(view,o,u,s,t,instantiate){
 const floor=s.tide?ground(u.x,u.z):0,a=o.a
 if(u.burn&&!o.brand){
  view.mark??=new T.RingGeometry(.16,.213,28)
  view.ash??=new T.MeshBasicMaterial({color:0xff6430,side:T.DoubleSide,depthTest:false,transparent:true})
  o.brand=new T.Mesh(view.mark,view.ash);o.brand.renderOrder=55;o.root.add(o.brand)
 }
 if(o.brand){
  o.brand.visible=!!u.burn&&!u.dead
  o.brand.position.y=(u.y||0)+(u.kind==='champ'?1.27:.74)
  o.brand.quaternion.copy(view.camera.quaternion);o.brand.scale.setScalar(.87+.14*sin(t*19))
  if(o.brand.visible&&t>(o.lastFume||0)){o.lastFume=t+.12;view.fx.puff(u.x,floor+o.brand.position.y,u.z,.28,0x69544b,2)}
 }
 if(u.hero!=='rat')return
 if(!o.giant){
  o.giant=instantiate('smokeProp',false);o.root.add(o.giant)
  o.giant.getObjectByName('Coal').material=view.bright
  o.glare=new T.Sprite(view.flameMat);o.giant.add(o.glare);o.glare.position.z=.365
 }
 if(o.giant){
  o.giant.visible=!!u.channel&&!u.dead
  if(o.giant.visible){
   const f=1-u.channel/2,b=sat((f-.44)/.56),d=1+14*(1-f)**4,angle=o.yaw+.7*(1-f)
   const m=o.giant
   m.position.set(d*sin(angle),1.99+8*(1-f)**3,d*cos(angle))
   m.rotation.set(-.55-.41*(1-f),angle,0,'YXZ')
   m.scale.set(39*(1-b**6),39*(1-b**6),62*(1-b*b))
   o.glare.scale.setScalar(.16+.07*sin(t*52)**2)
   if(t>(o.flick||0)){
    o.flick=t+.048;o.glare.getWorldPosition(point)
    view.fx.puff(point.x,point.y,point.z,1.4,0xbd9681,4)
    view.fx.puff(point.x,point.y,point.z,.58,0xff7022,3)
   }
  }
 }
 if(u.dead)return
 if(u.exhale&&u.exhale<.71&&t>(o.exhale||0)){
  o.exhale=t+.034;a.cig.getWorldPosition(point)
  const radius=(.71-u.exhale)*4
  for(let i=0;i<4;i++){
   const angle=u.yaw+(i-1.5)*.32
   view.fx.puff(point.x+sin(angle)*radius,point.y-.38*radius,point.z+cos(angle)*radius,.4+radius*.68,0xc8c2b6,3)
  }
 }
 if(u.nic&&t>(o.charge||0)){
  o.charge=t+.048
  view.fx.puff(u.x+.61*sin(28*t),floor+.67+u.y,u.z+.56*cos(28*t),.25,0xff9537,3)
 }
}
export function nicHud(g,u,s,w,h,k,font,box,opts){
 const time=s.time
 if(u.dead||u.hero!=='rat')return
 if(u.drag||u.exhale||u.misfire){
  const p=panel(u,w,h),width=min(w*.58,616*k),x=(w-width)/2,y=h*.61
  const hot=u.drag&&Math.abs(1.8-u.drag-u.igniteAt)<=u.window
  g.save();g.globalAlpha=p.alpha
  const gx=opts.noClips?w*.5:p.x+p.width*.5,gy=opts.noClips?h*.5:p.y+p.height*.47
  const shade=g.createRadialGradient(gx,gy,0,gx,gy,w*.85)
  shade.addColorStop(0,'#03060b00');shade.addColorStop(.19,'#03060b12');shade.addColorStop(.42,'#04060c80');shade.addColorStop(1,'#03050bcc')
  box(0,0,w,h,shade)
  const accent=u.misfire?'#ff704b':hot?'#adff80':'#ffcc64'
  box(x,y,width,78*k,'#090b10ef');box(x,y,width,3*k,accent)
  font(u.drag?(hot?'CLICK  OR  C   •   NOW':'CLICK  OR  C   /   HIT THE GOLD'):u.misfire?'MISFIRE':u.shortRush?'FIFTH LIGHT  /  FRENZY':u.perfect?'PERFECT   /   7s':'LIT   /   6s',w/2,y+30*k,hot?27:22,accent)
  const start=x+19*k,L=width-38*k
  box(start,y+46*k,L,17*k,'#544943')
  if(u.drag){
   for(const [range,c] of [[u.window,hot?'#77ea65':'#ff9925'],[u.window*.395,'#ffe882']])box(start+L*(u.igniteAt-range)/1.8,y+44*k,L*range/.9,21*k,c)
   const cursor=start+L*(1-u.drag/1.8)
   box(cursor-4*k,y+38*k,8*k,33*k,'#121011')
   box(cursor-2*k,y+38*k,4*k,33*k,'white')
  }else if(!u.misfire)box(start,y+46*k,L,17*k,accent)
  g.restore()
 }
 const width=min(254*k,w*.32),X=19*k,Y=h-(u.bag?205:179)*k
 const locked=u.nic||u.channel,pct=u.shortRush&&u.nic?100:u.meter
 g.save();g.translate(X,Y)
 box(0,0,width,65*k,'#0b101af2')
 box(0,0,3*k,65*k,locked?'#ff641b':'#dc3b24')
 const gap=width*.035
 for(let i=0;i<20;i++){
   const left=10*k+(i%10)*gap,top=(i<10?8:26)*k,active=i<u.pack
   box(left,top,gap*.76,15*k,active?'#f9e9ca':'#393335')
   box(left,top,gap*.76,5*k,active?'#e58238':'#4d403d')
 }
 font(u.pack+' / 20',width*.7,20*k,19,'#ffdfa2')
 font(locked?'C LOCKED':pct===80?'NEXT   /   RUSH':'NICCY   '+pct/20+' / 5',width*.7,38*k,14,pct===80?'#ffac41':'#dadcdb')
 for(let i=0;i<5;i++)box(10*k+i*(width-17*k)/5,49*k,(width-17*k)/5-3*k,8*k,i<pct/20?'#ff9f38':'#443733')
 if(u.lungs){
  box(0,-27*k,width,26*k,'#130f14ea')
  const color=u.cough?'#ff6947':'#ffc287'
  font(u.cough?'COUGH':'LUNGS ×'+u.lungs,width*.19,-10*k,14,color)
  box(width*.38,-16*k,width*.57,6*k,'#543d39')
  box(width*.38,-16*k,width*.57*(u.cough?1-u.cough:u.breath),6*k,color)
 }
 g.restore()
 if(u.channel||u.nic||u.crash){
  const duration=u.shortRush?5:10,f=u.channel?1-u.channel/2:u.nic?u.nic/duration:u.crash/.74
  const big=u.nic>duration-.82
  g.save()
  if(opts.shake&&(big||u.channel||u.hyper&&u.dig)){
   const intensity=big?(u.nic-duration+.82)/.82:u.channel?f:.74
   g.globalAlpha=.68*intensity
   const shade=g.createRadialGradient(w*.5,h*.48,h*.24,w*.5,h*.48,w*.62)
   shade.addColorStop(0,'#da420000');shade.addColorStop(1,'#ff5400bf');box(0,0,w,h,shade)
   for(let j=0;j<(opts.lite?24:54);j++){
    const a=j*2.4,v=(time*1.24+j*.618)%1,r=u.channel?1-v:v
    g.fillStyle=j%2?'#fff7ba':'#ff7621'
    g.beginPath();g.moveTo(w*(.5+(.18+.46*r)*sin(a)),h*(.5+(.27+.48*r)*cos(a)))
    g.lineTo(w*(.5+.71*sin(a)),h*(.5+.81*cos(a)));g.lineTo(w*(.5+.71*sin(a+.008)),h*(.5+.81*cos(a+.008)));g.fill()
   }
  }
  g.globalAlpha=1
  const y=big?h*.32:h*.21
  g.translate(w/2,y);if(big)g.rotate(-.068)
  font(u.channel?'INHALE    '+u.channel.toFixed(1):u.crash?'BURNOUT':(u.shortRush?'MAX NICCY':'NICCY RUSH')+(big?'':'    '+u.nic.toFixed(1)),0,0,big?68:26,'#ffb142')
  box(-112*k,(big?42:20)*k,224*k,5*k,'#201815')
  box(-112*k,(big?42:20)*k,224*k*f,5*k,'#ff8533')
  g.restore()
 }
 if(u.exhale&&!opts.noClips){
  const f=1-u.exhale,glow=u.perfect?'#ffe095':'#ff9242'
  g.save();g.globalAlpha=.8*sin(f*PI)
  g.translate(w*.775,h*.303)
  for(let j=0;j<31;j++){
   const angle=j*2.4,r=h*(.29+.14*sin(j))*(1-.9*f)
   g.save();g.rotate(angle);box(r,0,(.008+.016*f)*h,1.9*k,glow);g.restore()
  }
  g.restore()
 }
 if(s.mode==='hub')return
 const frenzy=u.nic>0,lit=u.nicotine>0,dry=u.withdrawal&&!frenzy
 const soon=u.composure<=4&&!frenzy&&!dry
 const color=dry?'#ff6067':soon?'#ff9461':frenzy?'#ffe461':lit?'#ffa441':'#8bdfd9'
 const text=frenzy?'NICCY RUSH':dry?'WITHDRAWAL':lit?'CIG BURN':soon?'CRAVING':'STEADY'
 const left=frenzy?u.nic:lit?u.nicotine:u.composure
 const W=min(w*.34,276*k),meterY=h-145*k
 g.save()
 if((dry||soon)&&!u.drag){
  const shade=g.createRadialGradient(w*.5,h*.48,h*.32,w*.5,h*.5,w*.62)
  shade.addColorStop(0,'#37061600');shade.addColorStop(1,dry?'#a00b30a6':'#86301252')
  g.globalAlpha=.7+.25*sin(time*(dry?5:3));box(0,0,w,h,shade);g.globalAlpha=1
 }
 box((w-W)/2,meterY,W,32*k,'#0b111aff')
 font(text+'   /   '+(dry?'−35% DMG':left.toFixed(1)+'s'),w*.5,meterY+19*k,16,color)
 box((w-W)/2,meterY+26*k,W,5*k,'#553f36')
 box((w-W)/2,meterY+26*k,W*(frenzy?1:sat(u.composure/14)),5*k,color)
 if(!frenzy&&!dry)box((w-W)/2+W*4/14,meterY+25*k,2*k,7*k,'#ffe0d2')
 if(dry&&!u.drag)font(u.hp<=u.maxHp*.15+.01?'HP FLOOR   /   C TO RECOVER':'−1.5% HP/s   /   C TO RECOVER',w*.5,meterY-6*k,15,color)
 g.restore()
}
