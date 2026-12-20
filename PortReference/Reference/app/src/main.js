import {meter} from './perf.js'
import {nicHud} from './nicotine.js'

import {ground} from './coveHeight.js'
import {tideAudio} from './tideAudio.js'
import {tideOverlay} from './tideCam.js'
import {score,soundtrack} from './mog.js'
import {front} from './front.js'
import {overgrowth} from './overgrowth.js'
import {shoulder,trace,bodyHeight} from './aim.js'
import {rush} from './rush.js'
import {createHub} from './hub.js'


import {hush} from "./dream.js"
const sleepBadge=hush()
import {createTour} from './tour.js'
import {logo,$,ids,clamp,modes,titles,fmt,keys,skillURL} from './art.js'
import {View} from './view.js'
import {menu} from './menu.js'
import {items,price} from './mayhem.js'
import {Battle,AUGMENTS,KITS,BOUNDS} from './combat.js'
import {openRoom,identify} from './room.js'
import * as T from 'three'
$('bootbrand').innerHTML=logo('load')
const opts={photos:true,mute:false,lite:false,shake:true,sens:1}
try{Object.assign(opts,JSON.parse(localStorage.gbPrefs||'{}'))}catch{}
const {min,max,sin,cos,PI,hypot}=Math
async function run(){
 let noise=document.createElement('canvas');noise.width=noise.height=256;let ctx=noise.getContext('2d',{willReadFrequently:true});for(let i=0;i<65536;i++){ctx.fillStyle=Math.random()<.49?'white':'black';ctx.fillRect(i%256,i>>8,1,1)}document.body.style.setProperty('--grain','url('+noise.toDataURL()+')');for(let i=0;i<2400;i++)ctx.clearRect(Math.random()*256,Math.random()*256,1,1);document.body.style.setProperty('--wear','url('+noise.toDataURL()+')')
 const view=new View(opts)
 await Promise.all([view.load(),document.fonts.ready])
 const app={hero:ids.includes(opts.favorite)?opts.favorite:'kaiser',mode:'coop',launch,lastStage:0,diff:1,foe:'random',view,opts,save(){try{localStorage.gbPrefs=JSON.stringify(opts)}catch{}},start,leave,online,resume,reset,me:()=>me()}
 const hub=createHub(app),ui=menu(app),fx=view.fx,c=$('overlay'),g=c.getContext('2d')
 let sapHit=0,sapCast=0
 let litTime=null,nextImpact=0,punch=null
 let shop=false,shelf=0,evading=false,jumping=false,sim,s,team=0,remote={},events=[],netTime=0,acc=0,pressed={},drag=false,fire=false,queue=[],flash=0,hit=0,pop=[],msg='',ttl=0,count=0,delay=0,round=0
 const chants={chill:'JA PIERDOLĘ, KURWA BÓBR!',bober:'JA PIERDOLĘ, KURWA BÓBR!',napfield:'CZYTAJ KSIĄŻKI, DEBILU!',drift:'MIAU, KURWA!',bigsleep:'POLSKA GUROM!!!',returnCat:'WRACAMY, BÓBR!',stand:'O KURWA, GDZIE JEST MÓJ KOT?!'}
 let subtitle='',chantLife=0
 let epoch=0,completed=[],resolved=false
 try{const saved=JSON.parse(localStorage.gbCleared);if(Array.isArray(saved))completed=saved.filter(n=>Number.isInteger(n)&&n>=1&&n===1)}catch{}
 function launch(level){
  if(team||s.mode!=='hub'||!Number.isInteger(level)||level<1||level>1||!playing())return
  if(app.sendStage)app.sendStage(level)
  else start(app.hero,null,0,[app.hero],level)
 }
 function backToHub(){
  if(team)return
  if(app.sendStage)app.sendStage(0)
  else start(app.hero,null,0,[app.hero],0)
 }
 function stageResult(){
  const victory=s.winner===0
  if(victory&&!completed.includes(s.level)){
   completed.push(s.level)
   try{localStorage.gbCleared=JSON.stringify(completed)}catch{}
  }
  if(!resolved){
   resolved=true;delay=performance.now()
   fx.sound(victory?'win':'lose')
   release();ui.close();app.state='playing'
   say(victory?'Hunt cleared · Returning to hub':'Party wiped · Returning to hub')
   ttl=4
  }
 }
 const aim={yaw:PI,pitch:.14},point=new T.Vector3()
 const me=()=>s.units[team],playing=()=>app.state==='playing',locked=()=>document.pointerLockElement===c
 const tour=createTour(app,aim,say)
 function resize(){view.resize();c.width=innerWidth;c.height=innerHeight}
 function lock(){if(s?.mode!=='hub'&&!tour.active&&!locked()&&c.requestPointerLock)try{c.requestPointerLock()?.catch(()=>{})}catch{}}
 let ignoreRelease=false
 function release(){if(locked()){ignoreRelease=true;document.exitPointerLock()}clear()}
 function clear(){litTime=null;evading=false;jumping=false;pressed={};fire=false;queue=[];drag=false}
 function leave(){app.names=null;hub.hide();app.sendStage=null;epoch=0;$('hud').hidden=false;tour.clear(true);app.state='lobby';release();app.net?.close();app.net=null;view.refresh();ui.enter()}
 function resume(){ui.close();app.state='playing';lock()}
 function pause(){if(resolved||!playing()||tour.active)return;app.state='pause';release();ui.pause()}
 function reset(h){
  if(s.mode!=='sandbox')return
  view.clips?.clear();if(h){sim.swap(h);app.hero=h}else sim.resetSandbox()
  aim.yaw=PI;aim.pitch=.14;fx.clear();pop=[];clear();say(h?KITS[h].name:'Targets reset')
 }
 function say(text){msg=text;ttl=1.4}
 function start(h=app.hero,enemy,side=0,roster=null,level=0){
  const campaign=app.mode==='coop', mode=campaign&&!level?'hub':app.mode
  const refreshHub=mode==='hub'&&s?.mode==='hub'&&app.state!=='lobby'
  const prev=refreshHub?s.units:null
  if(campaign)roster??=[h]
  if(level)app.lastStage=level

  shop=mode==='siege'&&!tour.active;shelf=0;resolved=false;hub.hide()
  $('hud').hidden=mode==='hub'
  $('ouch').style.opacity=0
  team=side;let options=ids.filter(x=>x!==h)
  enemy=enemy||(app.foe!=='random'?app.foe:options[Math.floor(Math.random()*options.length)])
  ui.close();$('lobby').hidden=true;$('arena').hidden=false
  app.state='playing';clear();if(mode==='hub')release()
  litTime=null;punch=null;nextImpact=0;chantLife=0;events=[];remote=[];netTime=acc=flash=hit=delay=ttl=round=0;pop=[]
  aim.yaw=team?0:PI;aim.pitch=.14
  if(app.mode==='ffa'&&!roster)roster=[h,enemy,...ids.filter(x=>x!==h&&x!==enemy)].slice(0,4)
  sim=new Battle(mode,roster?.[0]||h,roster?.[1]||enemy,e=>{if(app.net)events.push(e);event(e)},roster,level)
  if(app.net)remote=roster.map(()=>({cast:-1}))
  if(!refreshHub)aim.yaw=sim.state.units[team].yaw
  else if(!team)for(const [i,v] of sim.state.units.entries()){
   const before=prev[i];if(before&&before.hero===v.hero)Object.assign(v,{x:before.x,z:before.z,yaw:before.yaw})
  }
  sim.difficulty=app.diff;s=sim.state
  if(!tour.active)s.units.forEach((v,i)=>{if(v.kind==='champ')v.username=app.names?.[i]||(i===team?opts.username:null)})
  if(s.tide)aim.pitch=.09
  if(!refreshHub){view.setMode(s.mode,level);resize();fx.sound('start')}
  count=s.tide||s.mode==='sandbox'||mode==='hub'?0:2.25
  if(mode!=='hub')lock()
 }
 function event(e){
  const u=me(),t=s.units.find(x=>x.id===e.target)
  if((e.type==='nicrush'||e.impact||e.type==="burst"&&e.skill==="bait")&&opts.shake&&(u.id===e.source||u.id===e.target)&&s.time>=nextImpact){
   nextImpact=s.time+.34
   punch={t:.16,x:e.x??t?.x,z:e.z??t?.z,y:(t?.y||0)+1,color:['bait','bury','whip'].includes(e.skill)?'#ffab49':['brine','claw'].includes(e.skill)?'#baff58':'#97ecff'}
  }
  if(e.type==='rank'&&e.source===u.id)say(u.level===6?'LEVEL 6    /    ULTIMATE UNLOCKED':'LEVEL '+u.level)
  if(e.type==='recharged'&&e.source===u.id)fx.sound('recharged')
  if(e.source===u.id&&u.hero==='crab'&&!opts.quiet&&chants[e.skill]&&((e.type==='cast'&&e.skill!=='stand')||(e.skill==='stand'&&e.type==='burst'))){
   subtitle=chants[e.skill];chantLife=2.12
  }
  if(e.source===u.id&&u.hero==='pickle'){
   if(e.type==='hit')sapHit=e.amount>155?1:.67
   if(e.type==='cast'||e.type==='burst'&&['broc','finish','quake'].includes(e.skill))sapCast=e.slot===3||e.skill==='finish'?1:.72
  }
  view.event(e,s,u)
  if(e.type==='hit'||e.type==='heal'){
    if(t===u&&e.type==='hit')flash=.65
    if(e.source===u.id&&e.type==='hit')hit=.18
    if(t&&e.source===u.id&&u.hero==='burger'&&['sauce','ringGem','shatter'].includes(e.skill)){
      let q=pop.find(p=>p.burstId===t.id&&p.t>.49)
      if(!q){q={burstId:t.id,t:.82,n:0,col:'#ffe099'};pop.push(q)}
      Object.assign(q,{x:t.x,z:t.z,y:t.y+height(t)-.72,n:q.n+e.amount,t:.82})
      if(e.skill==='shatter')q.col='#71fff1'
    }else if(t&&(e.source===u.id||t===u))pop.push({x:t.x+Math.random()-.5,z:t.z,y:t.y+height(t)-.35,t:.82,n:e.amount,col:e.type==='heal'?'#68ffae':t===u?'#ff8262':'#ffe099'})
  }
  if(e.type==='claim'){say(e.source===u.id?'Chuddle claimed · +35% HP':'Rival claimed Chuddle');fx.sound('augment')}
  if(e.type==='pickup'&&e.source===u.id){
   say(s.tide?'Healing spring':s.mode==='coop'?'Supply collected':'Spring · +14% HP');fx.sound('augment')
  }
  if(e.type==='spawn'&&t?.neutral)say('Chuddle has returned')
  if(e.type==='spawn'&&t===u)aim.yaw=u.yaw
  if(e.type==='death'&&t){
   if(t.kind==='tower')say((t.team===u.team?'Allied':'Enemy')+' tower down · crabs reinforced')
   if(t.kind==='champ'&&t!==u)say(s.mode==='coop'?'P'+(t.team+1)+' down · Stand nearby':s.mode==='ffa'?'P'+(t.team+1)+' eliminated':'Knockout')
  }
 }
 function online(){
  openRoom(app,ui,{
   begin(mode,heroes,side,level=0,version=0){
    if(side&&s?.mode==='coop'&&s.winner!==null)stageResult()
    epoch=version;app.mode=mode==='hub'?'coop':mode;start(app.hero,heroes[1],side,heroes,level)
   },
   lost(side){sim.disconnect(side);say('P'+(side+1)+' disconnected')},
   receive(m,side){
    if(app.state==='over')return
    if(side){
     const i=m.input,prev=remote[side]
     if(i&&prev&&['fx','fz','dx','dz','dist','cast'].every(k=>Number.isFinite(i[k]))&&Number.isInteger(i.cast)&&i.cast>=-1&&i.cast<4){
      remote[side]={...i,litTime:prev.cast===2?prev.litTime:i.litTime,cast:prev.cast>=0?prev.cast:i.cast,jump:prev.jump||i.jump,dodge:prev.dodge||i.dodge}
     }
     if(Number.isInteger(m.buy)&&s.mode==='siege')sim.buy(side,m.buy)
     if(Number.isInteger(m.pick)&&s.mode==='siege')sim.choose(side,m.pick)
    }else if(m.snapshot&&m.snapshot.mode===s.mode){s=m.snapshot;count=m.count;for(let e of m.events)event(e)}
   }
  })
 }
 function choose(i){let a=me().choices[i];if(a==null)return
  fx.sound('augment');if(team)app.net.send({pick:a,epoch});else sim.choose(0,a)
 }
 function sight(){
  return trace(me(),s.units,shoulder(me(),aim,innerWidth/innerHeight,view.sprint,view.giant,view.jx,view.jy))
 }
 function input(dt){
  if(playing())aim.yaw+=((pressed.ArrowLeft?1:0)-(pressed.ArrowRight?1:0))*dt*3
  let f=sin(aim.yaw),z=cos(aim.yaw),a=+!!pressed.KeyW-!!pressed.KeyS,b=+!!pressed.KeyD-!!pressed.KeyA,l=hypot(a,b)||1
  const {fx,fz,slope,dist}=sight();const jump=jumping,dodge=evading;jumping=false;evading=false
  const cast=queue.shift()??-1,lit=cast===2?litTime:null
  if(cast===2)litTime=null
  return {litTime:lit,jump,dodge,duck:!!(pressed.ControlLeft||pressed.ControlRight||pressed.KeyX),dx:(a*f-b*z)/l,dz:(a*z+b*f)/l,fx,fz,slope,dist,cast,sprint:!!(pressed.ShiftLeft||pressed.ShiftRight),attack:fire||!!pressed.KeyF}
 }
 addEventListener('keydown',e=>{
  if(e.target.tagName==='INPUT')return
  if(e.code==='F3'){e.preventDefault();if(!e.repeat){opts.stats=!opts.stats;app.save()}return}
  if(tour.active&&e.code!=='KeyM'){if(!e.repeat)tour.key(e.code);e.preventDefault();return}
  if(e.code==='Escape'){if(!e.repeat){if(app.back)app.back();else pause()}return}
  if(e.code==='KeyM'&&!e.repeat){ui.mute();return}
  if(!playing())return
  e.preventDefault();if(e.repeat)return
  if(me().bag){
   const u=me()
   if(e.code==='KeyB'){shop=!shop||!u.bag.length;return}
   if(shop||!u.bag.length){
    if(e.code==='Tab'){shelf=(shelf+1)%3;return}
    if(/^Digit[1-6]$/.test(e.code)){
     const id=6*shelf+Number(e.code.slice(-1))-1
     if(u.bag.length<6&&!u.bag.includes(id)&&u.gold>=items[id][1]&&(u.dead||!u.out)){
      if(team)app.net.send({buy:id,epoch});else sim.buy(0,id)
      fx.sound('augment');shop=false;say(items[id][0])
     }
     return
    }
   }
  }
  pressed[e.code]=true
  if(e.code==='Space')jumping=true
  if(e.code==='KeyV'&&s.tide&&!s.tide.film)evading=true
  const slot=['KeyQ','KeyE','KeyC','KeyR'].indexOf(e.code)
  if(slot===2&&me().drag){if(queue.includes(2))return;litTime=1.8-me().drag;fire=false}
  if(slot!==-1)queue.push(slot)
  if(e.code==='KeyP')pause()
  if(e.code==='KeyT')reset()
  if(e.code==='KeyG'&&s.mode==='sandbox'&&!team&&me().hero==='pickle'&&!me().broc&&!me().dead){
   const u=me();u.rage=100;u.coolOff=s.time+10;u.cd[3]=0
  }
  if(e.code==='KeyL'&&s.mode==='sandbox'&&me().hero==='crab'&&!team&&!me().human){
   const u=me();u.invincible=u.shield=0;sim.hit(s.units[1],u,u.maxHp*3,'practice')
  }
  if(/^Digit[12345]$/.test(e.code)){const i=+e.code.slice(-1)-1
   if(s.mode==='sandbox')reset(ids[i]);else choose(i)
  }
 })
 addEventListener('keyup',e=>delete pressed[e.code])
 addEventListener('blur',()=>{clear();if(!app.net)pause()})
 document.addEventListener('pointerlockchange',()=>{if(!locked()&&playing()&&!ignoreRelease)pause();ignoreRelease=false})
 addEventListener('contextmenu',e=>{if(playing())e.preventDefault()})
 addEventListener('wheel',e=>{
  if(app.state==='lobby'&&view.hero==='burger'&&$('shade').hidden)view.inspect=clamp((view.inspect||0)-Math.sign(e.deltaY)*.25,0,1)
 },{passive:true})
 addEventListener('pointerdown',e=>{
  if(e.target===$('world'))drag=true
  if(e.button===2&&playing()&&s?.tide&&!s.tide.film)evading=true
  if(playing()&&!tour.active&&e.target===c){drag=true;lock();if(e.button===0&&s.mode!=='hub'){
    if(me().hero==='rat'&&me().drag){
     fire=false
     if(!queue.includes(2)){litTime=1.8-me().drag;queue.unshift(2)}
    }else fire=true
   }}
 })
 addEventListener('pointerup',e=>{drag=false;if(e.button===0)fire=false})
 addEventListener('mousemove',e=>{
  if(app.state==='lobby'){view.mouse.x=e.clientX/innerWidth-.5;view.mouse.y=e.clientY/innerHeight-.5;if(drag)view.turn+=e.movementX*.012}
  if(playing()&&!s?.throne&&!s?.tide?.film&&!tour.active&&(locked()||drag)){
   aim.yaw-=e.movementX*.003*opts.sens;aim.pitch=clamp(aim.pitch+e.movementY*.002*opts.sens,-.32,.69)
  }
 })
 addEventListener('resize',resize)
 const height=u=>u.kind==='minion'?1.32*(u.size||1):u.boss?5.1*(u.size||1):u.kind==='tower'?6.55:u.kind==='core'?5.1:u.hero==='rat'&&opts.photos?bodyHeight(u)+.35:u.broc?bodyHeight(u)+.5:3.15
 function draw(dt){
  let w=c.width,h=c.height,k=clamp(min(w/1250,h/750),.72,1.65),u=me(),coop=s.mode==='coop',ffa=s.mode==='ffa'
  const living=ffa?s.units.filter(t=>!t.dead&&!t.neutral):[]
  let enemy=ffa?living.filter(t=>t!==u).sort((a,b)=>hypot(a.x-u.x,a.z-u.z)-hypot(b.x-u.x,b.z-u.z))[0]:s.units[1-u.team]
  const font=(str,x,y,size,col='#fff',align='center')=>{
   g.textAlign=align;g.font='italic 800 '+size*k+'px Cond';g.lineJoin='round';g.strokeStyle='#090f19';g.lineWidth=3.5*k;g.strokeText(str,x,y);g.fillStyle=col;g.fillText(str,x,y)
  }
  const box=(x,y,width,height,col='#0c101bdc')=>{g.fillStyle=col;g.fillRect(x,y,width,height)}
  const project=(x,y,z)=>{point.set(x,y+(s.tide?ground(x,z):0),z).project(view.camera);return [(point.x+1)*w/2,(1-point.y)*h/2,point.z<1&&point.z>0]}
  g.clearRect(0,0,w,h)
  if(punch){
   const [px,py,on]=project(punch.x,punch.y,punch.z),f=punch.t/.16
   g.save();g.globalAlpha=f
   box(0,0,w,h,f>.77?'#ffefca66':'#08091444')
   g.translate(on?clamp(px,.23*w,.77*w):w/2,on?clamp(py,.23*h,.77*h):h/2)
   for(let j=0;j<49;j++){
    g.rotate(2.4)
    const reach=h*(.1+.27*(1-f)+.16*sin(j*4)**2),len=w+h
    g.fillStyle=j%3===0?'#130e1d':j%3===1?punch.color:'#fff'
    g.beginPath();g.moveTo(reach,0);g.lineTo(len,-len*(j%5?.009:.07));g.lineTo(len,len*.014);g.fill()
   }
   g.restore()
   if((punch.t-=dt)<=0)punch=null
  }
  if(u.hero==='rat'&&(u.drag||u.escape||u.erupt)&&!opts.noClips){
   g.save()
   for(let j=0;j<42;j++){
    const q=(s.time*(u.escape?2.5:.55)+j*.618)%1,x=w*(.5+.57*sin(j*21)*(u.escape?q:1)),y=h*(u.escape?.5+q*cos(j)*.69:1-q)
    g.fillStyle=j%3?'#ff842d':'#ffe8a6';g.globalAlpha=.86*sin(PI*q)
    g.beginPath();g.moveTo(x,y);g.lineTo(x+3*k,y+2*k);g.lineTo(x+(u.escape?(w/2-x)*.12:5),y+(u.escape?(h/2-y)*.12:10));g.fill()
   }
   g.restore()
  }
  nicHud(g,u,s,w,h,k,font,box,opts)


  if(u.dig)font('UNDERGROUND    '+u.dig.toFixed(1)+'s    /    SPACE  Erupt     E  Surface',w/2,h*.58,24,'#ffcf77')
  let target=false,seen=false
  if(s.mode==='hub'||s.tide?.film)return
  if(s.tide){
   const b=s.units.find(v=>v.titan)
   if(!u.dead&&s.winner===null){
    const wait=u.evadeCD||0
    const ax=w-180*k,ay=h-46*k
    box(ax-10*k,ay-20*k,176*k,39*k,'#02151fde')
    font(wait?'DODGE      '+wait.toFixed(1)+'s':'RMB  /  V     DODGE',ax+78*k,ay,17,wait?'#c3cccd':'#8efffa')
    box(ax,ay+6*k,156*k*(1-wait/2.1),3*k,'#8efffa')
    if(u.brackish>s.time)font('DRENCHED   +40%   '+Math.ceil(u.brackish-s.time)+'s',ax+78*k,ay-31*k,16,'#ffc16e')
    const claw=s.tide.hazards.find(h=>h.type==='claw'&&h.left>0&&hypot(h.x-u.x,h.z-u.z)<h.r+u.r)
    if(claw){font('CLAW   /   DODGE',w*.5,h*.43,28,'#ff9257');box(w/2-90,h*.43+22,180,5,'#160f11');box(w/2-90,h*.43+22,180*(1-claw.left/.5),5,'#ffc886')}
    else if(u.riposte>s.time)font('COUNTER   +50%   /   '+(u.riposte-s.time).toFixed(1),w*.5,h*.43,22,'#74ffd3')
    const text=u.criticalUntil>s.time?'CORE HIT   ×4.25':u.vault?'STRIKE THE HEART':b.exposed?'BLUE PADS   /   LAUNCH TO CORE':s.tide.eggs.length?'BREAK THE EGGS   ·   '+Math.ceil(s.tide.eggs[0].time)+'s':''
    if(text)font(text,w*.5,h*.31,21,'#ffe095')
    if(b.exposed&&!u.vault)for(const pad of s.tide.pads){
     const [x,y,ok]=project(pad.x,3,pad.z);if(ok)font('↑   LAUNCH',x,y,17,'#8efffa')
    }
   }
  }
  sapHit=max(0,sapHit-dt*2.85);sapCast=max(0,sapCast-dt*1.32)
  if(!opts.noSap&&u.hero==='pickle'&&!u.dead)overgrowth(g,w,h,u,view.objects.get(u.id)?.a?.sap,sapHit,sapCast,view.t,opts.lite)
  if(u.glider&&!u.dead)rush(g,w,h,u,opts)
  if(coop)enemy=s.units.filter(t=>t.kind!=='champ'&&!t.dead).sort((a,b)=>hypot(a.x-u.x,a.z-u.z)-hypot(b.x-u.x,b.z-u.z))[0]
  const cheese=[]
  for(let t of s.units){
   if(coop&&t.dead&&t.kind==='champ'&&!t.disconnected&&t!==u){
    let [x,y,ok]=project(t.x,2,t.z)
    if(ok)font('P'+(t.team+1)+'   +   '+Math.round((t.revive||0)*100)+'%',x,y,20,'#80ffcf')
   }
   if(t.dead||t===u||t.dig||t.escape)continue
   let d=hypot(t.x-u.x,t.z-u.z)
   if(d>46||t.locked&&d>17||!coop&&t.kind==='minion'&&t.hp===t.maxHp)continue
   if(t.kind==='tower'&&u.danger&&t.team!==u.team&&d>t.range)continue
   let [x,y,ok]=project(t.x,t.y+height(t),t.z)
   if(!ok||x<0||x>w)continue
   if(t===enemy)seen=true
   let hostile=coop?t.kind!=='champ':t.team!==u.team,small=t.kind==='minion',size=(small?44:t.kind==='champ'?123:150)*k*clamp(24/(d+9),.56,1.1)
   if(hostile&&d<=u.range+t.r&&Math.cos(Math.atan2(t.x-u.x,t.z-u.z)-aim.yaw)>(u.range<5?.43:.98))target=true
   if(t.kind==='tower'&&Math.abs(x-w/2)<172*k&&y<148*k){
    x=w/2+194*k;y=max(52*k,y)
   }
   y=max(30*k,y)
   if(t.cheeseBy?.[u.id]&&u.hero==='rat')cheese.push(()=>{
    const full=t.cheeseBy[u.id].count===3,cy=coop&&t.boss?Math.max(y,130*k):y+25*k
    g.save();g.translate(x,cy);g.scale(k,k)
    box(-26,-6,52,17,'#140f09ec')
    for(let j=0;j<3;j++){
     const px=j*16-22
     g.fillStyle=j<t.cheeseBy[u.id].count?(full?'#ffbc28':'#ffeb91'):'#685444'
     g.beginPath();g.moveTo(px,-3);g.lineTo(px+12,2);g.lineTo(px+12,6);g.lineTo(px,6);g.fill()
     box(px+4,1,2.2,2.2,'#764107')
    }
    box(-24,8,48*t.cheeseBy[u.id].time/4,2,full?'#ff762d':'#ffd662')
    g.restore()
    if(full&&!small)font('BITE!',x,cy+28*k,18,'#ffc535')
   })
   if(coop&&t.boss)continue
   let name=t.neutral?'CHUDDLE   ·   +35% HP':t.kind==='core'?'nothing ever happens':t.kind==='tower'?(t.locked?'LOCKED':'TOWER'):small?'':(ffa?'P'+(t.team+1)+' · ':'')+(t.username||KITS[t.hero].name)
   if(name)font(name,x,y-6*k,17)
   box(x-size/2-2,y-2,size+4,(small?4:8)*k+4)
   box(x-size/2,y,size*t.hp/t.maxHp,(small?4:8)*k,t.neutral?'#ffd064':t.locked?'#858c96':hostile?'#ff4842':'#35caff')
   const absorb=(t.shield||0)+(t.brocShield||0)+(t.guard||0)
   if(absorb)box(x-size/2,y-4*k,size*min(1,absorb/t.maxHp),4*k,'#86eeff')
   if(t.healUntil>s.time)box(x-size/2,y+8*k,size*t.hp/t.maxHp,3*k,'#adffaa')

   if(t.hero==='crab'){
    box(x-size/2-2,y-2,size+4,13*k+4,'#10141a')
    box(x-size/2,y,size*(t.human?0:t.hp/t.maxHp),6*k,'#ffda52')
    box(x-size/2,y+7*k,size*(t.human?t.hp/t.maxHp:t.kaspHP/t.kaspMax),6*k,'#75ec9d')
   }
   if(t.hero==='pickle'){
    box(x-size/2,y+9*k,size,4*k,'#0f1115')
    box(x-size/2,y+9*k,size*(t.broc?t.brocShield/650:t.rage/100),4*k,t.broc?'#a3fa5c':'#ff7929')
   }
   if(t.baited&&t.baitSrc===u.id)font('EXPOSED   /   '+t.baited.toFixed(1),x,y-48*k,15,'#ffe786')
   if(t.gnawed?.[u.id]>s.time)font('GNAWED    +20%',x,y-(small?8:25)*k,15,'#ffdb98')
   if(t.brineStacks&&u.hero==='pickle')font('SPORES   '+t.brineStacks+' / 3',x,y-24*k,15,'#bef069')
   if(t.plagueStacks&&t.plagueSrc===u.id&&u.hero==='rat')font('☣  ×'+t.plagueStacks,x,y-29*k,18,'#ceff52')
   if(t.status&&!small)font(t.status,x,y+25*k,16,'#ffcd74')
   if(t.sleep)g.drawImage(sleepBadge,x-40*k,Math.max(0,y-105*k),80*k,78*k)
  }
  for(const show of cheese)show()
  if(!seen&&enemy&&!enemy.dig&&!enemy.escape&&!u.dead&&!enemy.dead&&s.mode!=='sandbox'){
   let angle=Math.atan2(enemy.x-u.x,enemy.z-u.z)-aim.yaw
   font(sin(angle)>0?'◀ ENEMY':'ENEMY ▶',sin(angle)>0?63*k:w-63*k,h*.45,20,'#ff8460')
  }
  for(let p of pop){p.t-=dt;let [x,y,ok]=project(p.x,p.y+(.82-p.t)*1.65,p.z);if(ok){g.globalAlpha=min(1,max(0,p.t*4));font(p.n,x+(p.burstId?58*k:0),y,24+p.t*7,p.col)}}
  pop=pop.filter(p=>p.t>0);g.globalAlpha=1
  chantLife=max(0,chantLife-dt)
  if(chantLife>0&&!u.dead&&u.hero==='crab'&&!opts.quiet){
   g.save()
   g.translate(w*.5,h*.275)
   g.rotate(-.037)
   g.globalAlpha=min(1,chantLife*3.6)
   const fs=min(30,w/(k*subtitle.length*.66))*(1+.18*max(0,(chantLife-1.91)/.21))
   font(subtitle,1.8*k,2.6*k,fs,'#e51e43')
   font(subtitle,0,0,fs,'#fff8e8')
   g.restore()
  }
  flash=max(0,flash-dt*2);hit=max(0,hit-dt);ttl-=dt
  $('ouch').style.opacity=flash+(u.hp/u.maxHp<.27?.34:0)
  if(!u.dead&&!u.drag&&!u.channel&&!u.dig){
   const x=w*.5,y=h*(s.tide?.53:.43),hot=hit>0
   const ray=sight(),far=ray.body&&ray.dist>u.range
   const color=hot?'#ff5740':far?'#ffc350':ray.body?'#82ffcf':'#fffce7'
   if(far)font('OUT OF RANGE',x,y+35*k,13,color)
   g.save()
   if(u.range>8){
    const d=min(u.broc?30:u.hero==='pickle'?19:u.hero==='crab'?17:16,ray.dist)
    const [px,py,ok]=project(u.x+ray.fx*d,.07,u.z+ray.fz*d)
    if(ok&&py>y+16*k){
     g.strokeStyle='#ffdc91';g.lineWidth=1.7*k;g.beginPath();g.ellipse(px,py,9*k,3*k,0,0,2*PI);g.stroke()
    }
   }
   g.globalAlpha=1;g.translate(x,y);g.scale(k,k);g.rotate(hit>0?PI/4:0)
   if(u.hero==='burger'&&u.attackCd>0){let f=1+.22*Math.min(1,u.attackCd*(u.glider?15:6));g.scale(f,f)}
   g.strokeStyle='#101515';g.lineWidth=2;g.fillStyle=color
   g.beginPath();g.arc(0,0,2.7,0,PI*2);g.stroke();g.fill()
   for(let j=0;j<4;j++){g.rotate(PI/2);box(-2.4,6,4.8,13,'#111d');box(-1.25,7,2.5,11,color)}
   g.restore()
  }
  const training=s.mode==='sandbox'

  if((s.mode==='ffa'||s.mode==='duel')&&!tour.active&&w>580){
   // A fixed north-up map keeps the edges visible while backing away.
   const b=BOUNDS[s.mode],scale=1.82*k,X=(16+66)*k,Y=(18+66)*k
   g.save();g.translate(X,Y);g.scale(scale,scale)
   box(-b.x-2,-b.z-2,b.x*2+4,b.z*2+4,'#0b0e0ed9')
   box(-b.x,-b.z,b.x*2,b.z*2,'#384534b5')
   box(-b.x,-2.8,b.x*2,5.6,'#446f7699')
   g.lineWidth=.62;g.strokeStyle='#d2ba8966';g.strokeRect(-b.x,-b.z,b.x*2,b.z*2)
   for(const well of s.wells){
    const color=well.cd>0?'#69867e':'#69ffc0'
    box(well.x-3,well.z-.85,6,1.7,color);box(well.x-.85,well.z-3,1.7,6,color)
   }
   for(const t of s.units){
    if(t.dead||t===u||t.dig||t.escape)continue
    if(t.neutral){g.save();g.rotate(.785);box(-2.6,-2.6,5.2,5.2,'#ffd36e');g.restore();continue}
    g.beginPath();g.arc(t.x,t.z,2,0,2*PI);g.fillStyle='#ff7359';g.fill()
   }
   if(!u.dead){
    g.translate(u.x,u.z);g.rotate(-aim.yaw)
    g.fillStyle='#90e7ff';g.strokeStyle='#142732';g.lineWidth=.7
    g.beginPath();g.moveTo(0,4.4);g.lineTo(-3,-3);g.lineTo(0,-1.7);g.lineTo(3,-3);g.closePath();g.fill();g.stroke()
   }
   g.restore()
  }
  if(!coop){
  box(w/2-150*k,0,300*k,54*k)
  font(titles[modes.indexOf(s.mode)].toUpperCase()+'     '+fmt(s.time),w/2,34*k,25,'#ffce79')
  if(ffa){
   font('P'+(team+1)+'   •   '+u.kills+' KO   •   '+living.length+' ALIVE',w/2,77*k,19,'#ffcc88')
   if(u.dead)font('ELIMINATED   ·   SPECTATING',w/2,h*.24,28,'#ffd595')
  }else if(!training){font(s.scores?.[u.team]??u.kills,w/2-120*k,36*k,30,'#79eaff');font(s.scores?.[1-u.team]??enemy.kills,w/2+120*k,36*k,30,'#ff7763')}
  }
  if(s.mode==='siege'){
    font('WAVE '+s.wave+'     •     TOWERS '+(2-s.lost[u.team])+' / '+(2-s.lost[1-u.team]),w/2,75*k,16)
    font('LV '+u.level+'    /    '+Math.floor(u.gold)+' G     [ B ]   SHOP   '+u.bag.length+'/6',20*k,h-90*k,18,'#ffcf7c','left')
    box(20*k,h-80*k,230*k,4*k,'#121826');box(20*k,h-80*k,230*k*min(1,u.xp/price(u)),4*k,'#73dfed')
    const mx=w-34*k,my=h*.48
    box(mx-14*k,my-120*k,28*k,240*k,'#091723df')
    for(const v of s.units)if(!v.dead&&!v.dig&&!v.escape){
     const size=k*(v.kind==='minion'?2:v.kind==='champ'?7:10)
     box(mx+v.x*k*.63-size/2,my+v.z*(u.team?-1:1)*k-size/2,size,size,v===u?'#fff':v.team===u.team?'#5bdfff':'#ff715c')
    }
  }
  if(!tour.active&&!coop)font('ESC   MENU',w-20*k,32*k,18,'#fff','right')
  // shield shown alongside health
  if(!u.dead&&u.hero==='pickle'){
   const rage=u.rage||0,full=rage>=100,ready=full&&u.cd[3]<=0&&!u.shrink
   const x=w*.5-121*k,y=h-120*k
   const hue=ready?'#fff079':rage>=75?'#ff5636':rage>=50?'#ffab32':'#f7cc73'
   if(u.broc){
    const charging=u.broc>16
    box(x-4*k,y-36*k,250*k,54*k)
    font(charging?'GROWING':u.finish?'SLAM!':'BROCCLK   '+u.broc.toFixed(1)+'s',x,y-17*k,18,'#cbfc72','left')
    font('+'+Math.ceil(u.brocShield)+' HP',x+242*k,y-17*k,17,'#a0edff','right')
    for(let i=0;i<6;i++)box(x+i*41*k,y-8*k,36*k,8*k,i<u.florets?'#b2ef66':'#354138')
    box(x,y+6*k,241*k,5*k,'#342328')
    box(x,y+6*k,241*k*(charging?(17.55-u.broc)/1.55:u.broc/16),5*k,charging?'#d7ff87':'#ff864d')
   }else{
    for(let i=0;i<3;i++)box(w*.5+(i-1)*15*k-6*k,h*.43+22*k,12*k,3*k,u.combo>i&&s.time<u.chainUntil?'#e8ff73':'#152720aa')
    box(x-4*k,y-19*k,250*k,36*k)
    font(ready?'R   •   TRANSFORM':u.shrink?'SHRINKING':'RAGE',x,y,17,hue,'left')
    font((ready?Math.ceil(max(0,u.coolOff-s.time))+'s   ·   ':'')+Math.floor(rage)+' / 100',x+242*k,y,17,hue,'right')
    for(let i=0;i<4;i++){
     box(x+i*61*k,y+6*k,58*k,6*k,'#453332')
     box(x+i*61*k,y+6*k,58*k*clamp((rage-i*25)/25,0,1),6*k,hue)
    }
   }
  }
  if(!u.dead&&u.hero==='kaiser'){
   const col=u.drain?'#84fff4':u.needSoul?'#ff8669':u.souls>=30?'#75e6ca':'#d1d5e2'
   const x=w*.5-121*k,y=h-121*k
   box(x-6*k,y-17*k,254*k,37*k,'#0a1019eb')
   font(u.drain?'DRAIN   /   C TO STOP':u.needSoul?'NEED 30 SOUL':'SOUL FORGE',x,y,17,col,'left')
   font(Math.floor(u.souls)+' / 100',x+242*k,y,17,col,'right')
   box(x,y+6*k,242*k,7*k,'#35414c');box(x,y+6*k,2.42*k*u.souls,7*k,col)
   box(x+72*k,y+4*k,2*k,11*k,'#fff')
   if(u.prime||u.surge||u.counter)font(u.prime?'Q   LEAP SLAM   '+u.prime.toFixed(1)+'s':u.surge?'DOUBLE DRAIN':'REPRISAL   +'+Math.ceil(u.counter),w*.5,y-(u.ghost?55:30)*k,18,'#ffd880')
   for(let j=0;j<3;j++)box(w*.5+(j-1)*16*k-6*k,h*(s.tide?.53:.43)+23*k,12*k,3*k,u.combo>j&&s.time<u.chainUntil?'#ffe4a2':'#1d2834')
   if(u.ghost)font((u.mog?'MOGKAISER   ':'SHADE   /   ASCEND IN   ')+(u.mog||u.ascend).toFixed(1)+'s',w*.5,y-30*k,21,'#ffe3a1')
  }
  if(!u.dead&&(u.glider||u.fury)){
   const power=u.glider?'SPACEGLIDER':u.ghost?'BOUND SOUL':'GEM ALARM',t=u.glider||u.ghost||u.fury
   const y=h-118*k,col=u.glider?'#a0ecff':u.ghost?'#66ffcb':'#ffce80'
   font(power+'    '+t.toFixed(1),w*.5,y,23,col)
   if(u.glider&&u.fury)font('GEM ALARM   '+u.fury.toFixed(1),w*.5,y-21*k,18,'#ffda7a')
   if(u.glider){box(w*.5-92*k,y+6*k,184*k,3*k,'#122028');box(w*.5-92*k,y+6*k,184*k*t/7,3*k,col)}
  }
  if(training&&!tour.active){
   if(u.hero==='kaiser')font('G    FILL SOUL',18*k,185*k,17,'#83ffdb','left')
   if(u.hero==='pickle'&&!u.broc)font('G    FILL RAGE',18*k,185*k,17,'#ffc868','left')
   font('1–5   SWITCH CHAMPION      T   RESET',18*k,32*k,17,'#fff','left')
   for(let i=0;i<ids.length;i++)font((i+1)+'   '+KITS[ids[i]].name,18*k,(59+23*i)*k,16,ids[i]===u.hero?'#ffc868':'#deddda','left')
  }
  let bar=min(w*.31,322*k)
  if(u.hero==='crab'){
   const gold='#ffda52',green='#75ec9d'
   const row=(label,life,total,y,color,active)=>{
    box(16*k,y-18*k,bar+16*k,42*k,'#0b0f17ed')
    if(active)box(16*k,y-18*k,3*k,42*k,color)
    font(label,26*k,y,17,color,'left')
    font(Math.ceil(life)+' / '+total,bar+21*k,y,16,'#fff','right')
    box(25*k,y+6*k,bar-2*k,11*k,'#30333c')
    box(25*k,y+6*k,(bar-2*k)*life/total,11*k,color)
   }
   row('CAT',u.human?0:u.hp,u.human?u.catMax:u.maxHp,h-81*k,gold,!u.human)
   row('KACPER',u.human?u.hp:u.kaspHP,u.human?u.maxHp:u.kaspMax,h-38*k,green,u.human)
   if(!u.dead&&u.human){
    const ready=u.bookCharge>=100
    font(ready?'R   •   REMOUNT':'BOOK POWER    '+Math.floor(u.bookCharge)+' / 100    •    LAND HITS',w*.5,h-137*k,18,ready?green:gold)
    for(let j=0;j<10;j++){
     const x=w*.5+(j-5)*22*k
     box(x,h-130*k,21*k,9*k,'#111621')
     box(x+k,h-129*k,19*k,7*k,'#45505c')
     box(x+k,h-129*k,19*k*clamp((u.bookCharge-10*j)/10,0,1),7*k,ready?green:gold)
    }
    font('Q   Pin     E   Slam     C   Heal     R   Remount',w*.5,h-103*k,16)
   }else if(training)font('L   TEST ON FOOT',24*k,h-106*k,15,'#fff','left')
  }else{
  box(16*k,h-76*k,bar+16*k,62*k)
  font((u.username||KITS[u.hero].name)+(u.human?' / FOOT':''),26*k,h-49*k,21,'#fff','left')
  font(Math.ceil(u.hp)+' / '+u.maxHp,bar+20*k,h-49*k,18,'#fff','right')
  box(24*k,h-39*k,bar,15*k,'#4b2831');box(24*k,h-39*k,bar*u.hp/u.maxHp,15*k,'#80dc8c')
  }
  if(!u.dead){
   const shield=(u.shield||0)+(u.brocShield||0)+(u.guard||0),Y=h-(u.hero==='crab'?135:s.mode==='siege'?118:94)*k
   const buffs=[shield?'SHIELD +'+Math.ceil(shield):'',u.healUntil>s.time?'HEAL +'+u.healGain:'',u.invincible?'IMMUNE':'',u.power?'POWER':'',u.haste||u.paws||u.snack?'HASTE':'',u.mog?'ASCENDED':''].filter(Boolean)
   if(buffs.length){
    box(16*k,Y-13*k,bar+16*k,27*k,'#081119ed')
    font(buffs.join('   ·   '),24*k,Y,buffs.join('').length>29?12:16,shield?'#9eefff':'#bdffca','left')
    if(shield)box(16*k,Y+10*k,(bar+16*k)*min(1,shield/u.maxHp),4*k,'#79dfff')
   }
   if(u.hero!=='crab')for(let j=250;j<u.maxHp;j+=250)box(23*k+bar*j/u.maxHp,h-39*k,k,8*k,'#112835a0')
  }
  const barId=u.human?'human':u.broc?'broc':u.hero
  if($('hud').dataset.id!==barId){
    $('hud').dataset.id=barId
    $('hud').innerHTML=keys.map((key,i)=>`<div class="skill"><img src="${skillURL(barId,i)}"><b></b><kbd>${key}</kbd></div>`).join('')
  }
  Array.from($('hud').children).forEach((el,i)=>{
   const gated=u.bag&&i===3&&u.level<6
   const locked=!!(u.nic&&i>=2)||gated||i===3&&((u.human&&u.bookCharge<100)||(barId==='pickle'&&u.rage<100))
   const timer=i===2&&u.drag?0:u.broc>16?u.broc-16:u.shrink||u.cd[i]
   const gauge=i===2&&barId==='kaiser'
   el.classList.toggle('charged',!!(u.hero==='rat'&&(!i&&u.nicotine||i===1&&u.nic||i===2&&u.drag||i===3&&u.nic)||gauge&&u.drain||i===3&&u.mog||i===1&&u.ward&&barId==='kaiser'))
   const spent=el.classList.contains('spent')
   el.classList.toggle('spent',timer>.01||locked||gauge&&!u.drain&&u.souls<30)
   if(spent!==el.classList.contains('spent'))el.classList.toggle('readyFlash',spent)
   el.querySelector('b').textContent=(u.nic||u.channel)&&i===2?'LOCK':gated?'LV 6':!i&&u.hero==='rat'&&u.whips&&timer<=0?'×'+u.whips:gauge&&u.drain?'ON':gauge&&!timer&&u.souls<30?'30':timer>.01?timer.toFixed(1):locked?(u.human?Math.floor(u.bookCharge)+'%':'RAGE'):''
  })
  if(u.duck)font('CROUCH',w*.5,h*(s.tide?.53:.43)+38*k,15,'#ffd67c')
  if(!coop&&s.wells&&w>580&&!tour.active){
   const boss=s.units.find(v=>v.neutral)
   font(boss.dead?'CHUDDLE   '+Math.ceil(boss.respawn)+'s':'◆   CHUDDLE   +35%',82*k,164*k,15,'#ffd36e')
   font('+   SPRING   +14%',82*k,182*k,15,'#83f7c5')
   for(const well of s.wells){
    if(hypot(well.x-u.x,well.z-u.z)>11)continue
    const [px,py,ok]=project(well.x,2.18,well.z)
    if(ok)font(well.cd?Math.ceil(well.cd)+'s':'+14% HP',px,py,16,'#91ffce')
   }
  }
  if(u.danger)font(s.units.some(t=>t.kind==='tower'&&t.target===u.id&&!t.dead)?'TOWER LOCKED ON':'IN TOWER RANGE',w/2,119*k,32,'#ff6954')
  if(u.sleep)g.drawImage(sleepBadge,w/2-58*k,h*.68-142*k,116*k,113*k)
  if(u.status&&!['SPACEGLIDER','Plucking','Furious'].includes(u.status))font(u.status,w/2,h*.68,25,'#ffcc77')
  if(u.choices.length&&!tour.active&&!shop&&u.bag?.length){
    u.choices.forEach((a,i)=>{let x=w-315*k,y=h*.28+i*79*k;box(x,y,306*k,74*k);font((i+1)+'   '+AUGMENTS[a].name,x+12*k,y+26*k,21,'#ffce61','left');font(AUGMENTS[a].desc,x+12*k,y+53*k,14,'white','left')})
  }
  if(u.dead&&s.mode==='siege')font('RESPAWN IN '+Math.ceil(u.respawn),w/2,h*.35,36)
  else if(count>0||ttl>0)font(count>0?Math.ceil(count):msg,w/2,h*.33,count>0?54:34,'#ffde93')
  if(u.bag&&!tour.active&&(shop||!u.bag.length)){
   const x=w*.5-293*k,y=h*.44-199*k,open=u.dead||!u.out
   box(x,y,586*k,404*k,'#081318fa');box(x,y,586*k,3*k,'#d4ad68')
   font(['GRIDDLE MARKET','RELICS','CROWN VAULT'][shelf],x+24*k,y+37*k,26,'#fff2c8','left')
   font(Math.floor(u.gold)+' G     /     '+u.bag.length+' OF 6',x+560*k,y+36*k,21,'#ffd371','right')
   font(!open?'Browse only   /   Buy on death or next spawn':u.bag.length?'1–6   Buy       TAB   Next shelf       B   Close':'Choose your first item to move    /    Press 1–6    /    TAB   Next shelf',x+24*k,y+64*k,17,'#82e3db','left')
   items.slice(shelf*6,shelf*6+6).forEach(([name,cost,desc],i)=>{
    const top=y+(78+i*44)*k,owned=u.bag.includes(6*shelf+i),color=owned?'#77dfc9':u.gold>=cost&&open?'#ffd576':'#88949a'
    box(x+16*k,top,554*k,41*k,i%2?'#13222a':'#182d34')
    font((i+1)+'   '+name,x+26*k,top+18*k,18,color,'left')
    font(desc,x+48*k,top+35*k,14,'#c6d4dc','left')
    font(owned?'OWNED':cost+' G',x+552*k,top+26*k,18,color,'right')
   })
   font('TAB   /   '+(shelf+1)+' OF 3     ·     '+(u.out?'FOUNTAIN CLOSED':'NO FOUNTAIN HEALING')+'     ·     R AT LEVEL 6',w/2,y+366*k,16,'#f3cf86')
   font(u.augments.map(i=>AUGMENTS[i].name).join('  ·  ')||'Choose an augment with 1–3 after shopping',w/2,y+390*k,14,'#aaaebe')
  }
  if(s.time<6&&!coop&&w>720&&!tour.active)font('WASD  Move     Shift  Sprint    X  Crouch    Space  Jump     LMB  Attack',w-16*k,h-30*k,16,'white','right')
 }
 const measure=meter(view,opts)
 let last=performance.now()
 function frame(now){
  measure(now)
  if(view.lost){last=now;requestAnimationFrame(frame);return}
  let dt=clamp((now-last)*.001,0,.12);last=now
  if(app.state==='lobby')view.lobby(min(dt,.05))
  else if(!tour.paused&&(playing()||(app.net&&app.state==='pause'))){
   if(!team){
    acc+=dt
    while(acc>=1/60){
     acc-=1/60
     if(count>0){count-=1/60;if(count<=0)say('FIGHT')}
     else {sim.step(1/60,tour.active?tour.input(sim,1/60):input(1/60),app.net?remote:null);for(const i of remote){i.cast=-1;i.jump=i.dodge=false}}
    }
   }
   if(app.net&&(netTime+=dt)>=(s.mode==='ffa'&&s.units.length>8?.05:.033)){
    netTime=0
    if(team)app.net.send({epoch,input:input(.033)})
    else{app.net.send({snapshot:s,count,events,epoch});events=[]}
   }
   if(tour.active)tour.camera(dt,s)
   const watching=['ffa'].includes(s.mode)&&me().dead?s.units.find(t=>!t.dead&&!t.neutral):null
   view.render(dt,s,watching||me(),watching?{yaw:watching.yaw,pitch:.23}:aim,me());draw(dt)
   if(s.mode==='hub'||s.mode==='coop'){
    if(playing())hub.update(s,team,app.net?.code||null,completed)
    else hub.hide()
    if(s.mode==='coop'&&s.winner!==null){
     stageResult()
     if(performance.now()-delay>3200&&!team)backToHub()
    }
   }else if(tour.active){if(tour.done||s.winner!==null&&(delay+=dt)>2.2)tour.advance()}
   else if(s.winner!==null&&(delay+=dt)>.78){
    app.state='over';release();fx.sound(s.winner===me().team?'win':'lose');ui.finish(s,team)
   }
  }
  const active=s?.tide&&app.state!=='lobby'?s:null
  tideOverlay(active,playing())
  tideAudio(active?.winner===null?active:null,opts,!playing()&&!app.net)
  score(soundtrack(app.state==='lobby'?null:s),opts,(!playing()&&!app.net)||tour.paused)
  requestAnimationFrame(frame)
 }
 fx.mute(opts.mute);ui.enter();front(app,ui);resize();identify(app,ui)
 if(__DEV__)window.app=Object.assign(app,{drawHud:draw,readControls:input,sim:()=>sim,s:()=>s,aim,frame,tour})
 frame(last);$('boot').hidden=true
 if(location.hash==='#demo')tour.begin()
}
run().catch(e=>{console.error(e);$('loading').textContent='Could not start. Use a browser with WebGL 2 enabled. '+e.message})

