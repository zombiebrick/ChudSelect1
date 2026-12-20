// Host owns every decision. Guests render the same attack clocks and film cuts.
const {hypot,sin,cos,atan2,PI,max,min,round,random,abs}=Math
const d=(a,b)=>hypot(a.x-b.x,a.z-b.z), limit=x=>max(-51,min(51,x))
const length={entry:8,molt:7,death:8,jet:2.25,sweep:3.2,slam:2.45,rain:2.85,brood:3.15,dive:2.5,roar:2.75,weak:5.2}
const names={jet:'Pressure lance',sweep:'Cross current',slam:'Breaker fist',rain:'Needle rain',brood:'Egg clutch',dive:'Skyfall',roar:'Call the brood',weak:'Shell broken',idle:'Recovering'}
const hp=n=>round(25500*n**.84)
function say(q,k){q.line=k;q.serial++}
function change(s,k){
 const q=s.tide,b=s.units.find(v=>v.titan)
 q.act=b.act=k;q.progress=b.progress=0;q.clock=0;q.struck=false
 q.film=['entry','molt','death'].includes(k)
 q.duration=length[k]||.88
 if(!q.film&&k!=='weak')q.duration*=b.phase===1?.78:b.hp>b.maxHp*.25?.67:.59
 if(k!=='idle')say(q,k)
 s.bossMove=names[k]||''
 if(q.film){
  b.swipe=0;q.clawCD=0;q.hazards=[];q.pads=[];q.eggs=[];q.shell=0;b.exposed=0
  b.locked=true
  for(const v of s.units)if(v.egg)v.dead=true
 }
}
export function beginTide(g){
 const s=g.state,n=s.units.length
 g.bounds={x:54,z:54}
 Object.assign(s,{bossName:'The Chuddle Leviathan',wave:1,waves:2,nextWave:0,loot:[],hazards:[],defeated:0,
 tide:{serial:0,shell:0,hazards:[],heals:[],eggs:[],pads:[],count:n,history:[],adds:14,volley:0}})
 for(const u of s.units){u.cove=true;u.z+=14;u.vx=u.vz=0}
 const b=g.unit('core',99999,0,-18,hp(n),8.2)
 Object.assign(b,{titan:true,boss:1,phase:1,size:1,exposed:0,yaw:0,name:s.bossName})
 change(s,'entry')
}
export function titanDamage(s,a,b,n,skill){
 const q=s.tide
 if(q.film)return 0
 const air=a.vault>0&&a.y>10&&d(a,b)<16&&cos(atan2(a.x-b.x,a.z-b.z)-b.yaw)>.55
 const weak=air&&b.exposed>0&&!['plague','soul','siphon'].includes(skill)
 if(a.riposte>s.time&&d(a,b)<15)n*=1.5
 if(weak)a.criticalUntil=s.time+.38
 n*=weak?4.25:b.exposed?.85:.71
 if(!b.exposed)q.shell=min(1,q.shell+n/(b.maxHp*.15))
 if(b.phase===1&&round(n)>=b.hp-b.maxHp/2){
  n=b.hp-Math.ceil(b.maxHp/2)
  change(s,'molt')
 }else if(b.phase===2&&round(n)>=b.hp){
  change(s,'death');n=b.hp-1
 }
 return max(0,n)
}
export function tideKill(g,u){
 const q=g.state.tide
 if(u.party){say(q,'kill');u.vault=0;return}
 if(u.egg)return
 q.kills=(q.kills||0)+1
 if(q.kills%4!==0)return
 q.heals.push({x:u.x,z:u.z,id:++g.uid,time:10,amount:.09})
 if(q.heals.length>min(4,q.count+1))q.heals.shift()
}
function spawn(g,count,heavy=false,egg=null){
 const s=g.state,q=s.tide,b=s.units.find(v=>v.titan)
 let room=7+3*q.count-s.units.filter(v=>v.kind==='minion'&&!v.dead&&!v.egg).length
 for(let i=0;i<min(room,count);i++){
  const a=b.yaw+(i-(count-1)/2)*.49,r=12+random()*3
  const x=egg?egg.x+sin(i*3)*2:sin(a)*r,z=egg?egg.z+cos(i*3)*2:-18+cos(a)*r
  const elite=egg?egg.breed===0:heavy&&i%4===0
  g.spawnCrab(x,z,i,q.count,elite)
  const v=s.units.at(-1)
  v.x=x;v.z=z
  if(egg){
    v.ranged=egg.breed===1;v.range=v.ranged?16:elite?2.6:1.45
    if(egg.breed===2){v.speed=10;v.size=.94;v.maxHp=v.hp=105}
  }
  v.damage*=heavy?2.55:2.05;v.speed*=heavy?1.32:1.12
  v.flank=i%2?1:-1
  g.event('spawn',v)
 }
}
function hazard(g,type,x,z,r,wait,power,linger=.32,X=x,Z=z){
 const q=g.state.tide
 q.hazards.push({id:++g.uid,x,z,X,Z,r,left:wait,duration:wait,linger,type,power,hit:[]})
}
function choose(g,b,living){
 const s=g.state,q=s.tide,p=b.phase===2
 const rank=living.map(u=>({u,w:random()+(u.id!==q.last?.48:0)+min(.42,d(b,u)/100)})).sort((a,b)=>b.w-a.w)
 const u=rank[0].u
 q.last=u.id
 const near=d(u,b)<16,far=d(u,b)>30
 const opts=['slam','rain','jet','sweep',near?'slam':'jet',...(p?['brood','dive','dive','rain']:[])]
 if(far)opts.push('rain',p?'dive':'jet')
 const available=opts.filter(k=>!q.history.includes(k))
 let k=q.adds<=0?(p?'brood':'roar'):available[Math.floor(random()*available.length)]
 if(!p&&!q.history.length)k='jet'
 if(k==='brood'||k==='roar')q.adds=p?11:14
 q.history=[k,...q.history.slice(0,1)]
 if(p&&b.hp<b.maxHp*.28&&['jet','sweep','slam'].includes(k)){
  for(const {u:v} of rank.slice(0,3))hazard(g,'rain',v.x,v.z,5.2,1.85,340)
 }
 change(s,k)
 const delay=q.duration*.6
 const lead=.36+random()*.44
 const x=limit(u.x+(u.vx||0)*lead),z=limit(u.z+(u.vz||0)*lead)
 const yaw=q.face=atan2(x,z+18)
 const jet=(angle,wait,r,power)=>hazard(g,k,0,-18,r,wait,power,.41,104*sin(angle),-18+104*cos(angle))
 if(k==='jet'){
  jet(yaw,delay,3.35,375)
  if(p){jet(yaw+.43,delay+.48,2.55,315);jet(yaw-.43,delay+.48,2.55,315)}
 }else if(k==='sweep'){
  const dir=random()<.5?-1:1
  for(let i=-3;i<=3;i++)jet(yaw+dir*i*.29,delay+i*.18,2.65,305)
 }else if(k==='slam'){
  hazard(g,k,x,z,7.1,delay,440)
  if(near||p)hazard(g,k,0,-18,13.8,delay+.64,305)
 }else if(k==='rain'){
  for(const {u:v} of rank.slice(0,5)){
   hazard(g,k,v.x,v.z,5.3,delay,310)
   for(let j=0;j<(p?5:3);j++){
    const a=2*PI*j/(p?5:3)+yaw
    hazard(g,k,limit(v.x+10*cos(a)),limit(v.z+10*sin(a)),3.9,delay+.27+j*.08,245)
   }
  }
 }else if(k==='dive'){
  hazard(g,k,x,z,8.25,delay,475)
  for(let i=0;i<6;i++)hazard(g,k,x+cos(yaw+i*PI/3)*13,z+sin(yaw+i*PI/3)*13,4.2,delay+.68,290)
 }else if(k==='roar')hazard(g,k,0,-18,16,delay,320)
 else if(k==='brood'){
  for(let i=0;i<min(6,2+q.count);i++){
   const a=yaw+(i-1)*.85
   hazard(g,k,limit(22*sin(a)),limit(-18+22*cos(a)),4,delay,275)
  }
 }
}
function eggs(g){
 const s=g.state,q=s.tide
 for(const [i,h] of q.hazards.filter(z=>z.type==='brood').entries()){
  const egg=g.unit('minion',99999,h.x,h.z,round(210*q.count**.25),1.65)
  Object.assign(egg,{egg:true,breed:(i+q.serial)%3,time:7.5,size:2.25})
  q.eggs.push(egg)
 }
}
// An independent close-range counter can overlap the main water pattern.
function punish(g,b,players,dt){
 const q=g.state.tide
 q.clawCD=max(0,(q.clawCD||0)-dt)
 if(b.swipe>0){
  b.swipe=max(0,b.swipe-dt)
  if(b.swipe)return
 }
 if(q.shell>=1||b.exposed||q.clawCD>0||b.act==='dive'&&b.progress<.6)return
 const v=players.filter(v=>!v.vault&&d(v,b)<14.8).sort((a,c)=>d(a,b)-d(c,b))[0]
 if(!v)return
 const second=b.phase===2,wind=.5
 const yaw=atan2(v.x+(v.vx||0)*wind*.6,v.z+18+(v.vz||0)*wind*.6)
 b.clawSide=b.clawSide===1?-1:1
 b.swipe=b.swipeLength=wind+.36
 b.clawAngle=yaw
 q.clawCD=(second?2.55:2.95)+random()*.22
 const x=11*sin(yaw),z=-18+11*cos(yaw)
 hazard(g,'claw',x,z,8.1,wind,second?510:435,.105)
 g.event('clawTell',b,v)
}
function resolve(g,b,players,dt){
 const s=g.state,q=s.tide
 q.hazards=q.hazards.filter(h=>{
  h.left-=dt
  if(h.left>0)return true
  if(h.type==='claw'&&!h.sounded){
   h.sounded=true
   g.event('impact',b,b,{skill:'claw',x:h.x,z:h.z,r:h.r})
  }
  if(h.left< -h.linger)return false
  const dx=h.X-h.x,dz=h.Z-h.z
  for(const u of players){
   if(h.type==='claw'&&u.evade&&u.invincible&&!u.dead&&!h.hit.includes(u.id)&&hypot(u.x-h.x,u.z-h.z)<=h.r+u.r){
    h.hit.push(u.id);u.riposte=s.time+1.5;say(q,'parry');continue
   }
   if(u.dead||h.hit.includes(u.id)||u.invincible||h.type!=='claw'&&u.wetUntil>s.time)continue
   const f=min(1,max(0,((u.x-h.x)*dx+(u.z-h.z)*dz)/(dx*dx+dz*dz||1)))
   if(hypot(u.x-h.x-f*dx,u.z-h.z-f*dz)>h.r+.28*u.r)continue
   if(u.y>5||u.y>1.25&&['sweep','roar','slam'].includes(h.type))continue
   h.hit.push(u.id);u.wetUntil=s.time+.62
   const soaked=u.brackish>s.time
   u.brackish=s.time+5
   g.hit(b,u,h.power*(b.phase===2?1.38:1.19)*(soaked?1.4:1),h.type)
   if(!u.dead&&h.type==='claw'&&!u.vault){
    const force=22/max(1,d(b,u))
    u.push=.33;u.pushX=u.x*force;u.pushZ=(u.z+18)*force
    g.launch(u,.48)
   }
   if(!u.dead&&h.type==='slam')g.launch(u,.43)
  }
  return true
 })
}
function launchPads(g,b,alive,dt){
 const s=g.state,q=s.tide
 for(const u of alive){
  if(!u.vault&&q.pads.some(p=>d(u,p)<2.6)&&!(u.padUntil>s.time)){
   u.vault=2.7;u.padUntil=s.time+3.35;u.jump=u.air=0;u.startX=u.x;u.startZ=u.z
   g.event('jump',u)
  }
 }
}
export function fly(u,b,dt){
 if(!u.vault)return
 u.vault=max(0,u.vault-dt)
 const f=1-u.vault/2.7,r=10.1+min(1,u.team*.22),a=b.yaw+.13*sin(2.4*u.team)
 const t=min(1,f*4),smooth=t*t*(3-2*t)
 u.x=u.startX+(r*sin(a)-u.startX)*smooth
 u.z=u.startZ+(-18+r*cos(a)-u.startZ)*smooth
 u.y=15.8*min(1,1-(1-min(1,f*3.65))**2,1-(1-min(1,(1-f)*3.65))**2)
 u.jump=0;u.air=0
}
export function stepTide(g,dt){
 const s=g.state,q=s.tide,b=s.units.find(u=>u.titan)
 const party=s.units.filter(u=>u.party&&!u.disconnected),living=party.filter(u=>!u.dead)
 if(!living.length){s.winner=-1;return true}
 if(q.count!==party.length){
  const next=hp(party.length)
  b.hp=Math.ceil(next*b.hp/b.maxHp);b.maxHp=next;q.count=party.length
 }
 q.clock+=dt;q.progress=b.progress=min(1,q.clock/q.duration)
 if(q.film){
  s.shots=[];s.zones=[]
  if(q.act==='molt'){
   b.hp=round(b.maxHp*(.5+.21*min(1,max(0,q.progress*2-.6))))
   if(q.progress>.45)b.phase=s.wave=2
  }
  if(q.progress>=1){
   if(q.act==='death'){b.dead=true;b.hp=0;s.winner=0;q.film=false;s.bossName='Leviathan slain';return true}
   b.locked=false;b.phase=s.wave
   const molt=q.act==='molt'
   if(molt)for(const u of party){
    if(u.dead)g.reviveHero(u);else g.heal(u,u.maxHp*.06,true)
    u.y=u.vault=u.jump=0;u.invincible=1
   }
   spawn(g,min(12,4+q.count+(molt?1:0)),molt)
   q.adds=12;change(s,'idle')
   if(molt)q.adds=0
  }
  return true
 }
 for(const u of party)if(u.dead){
  u.revive=min(1,max(0,u.revive+dt*(living.some(v=>d(u,v)<3.3)?.5:-.18)))
  if(u.revive>.999)g.reviveHero(u)
 }
 q.heals=q.heals.filter(h=>{
  if((h.time-=dt)<=0)return false
  const v=living.find(u=>!u.vault&&d(h,u)<2.4&&u.hp<u.maxHp)
  if(!v)return true
  g.heal(v,h.amount*v.maxHp,true);g.event('pickup',v,v,{item:'heal'});return false
 })
 q.eggs=q.eggs.filter(e=>{
  if(e.dead)return false
  if((e.time-=dt)>0)return true
  e.dead=true;spawn(g,e.breed===2?3:1,true,e)
  if(q.line!=='hatch')say(q,'hatch')
  return false
 })
 q.adds-=dt
 if(b.exposed>0){b.exposed=max(0,b.exposed-dt);if(!b.exposed)q.pads=[]}
 launchPads(g,b,living,dt)
 punish(g,b,living,dt)
 const face=b.swipe?b.clawAngle:q.face
 if(q.act!=='weak'&&face!=null)b.yaw+=atan2(sin(face-b.yaw),cos(face-b.yaw))*min(1,dt*(b.swipe?22:10))
 if(!q.struck&&q.progress>=.6){
  q.struck=true
  if(q.act==='roar')spawn(g,3+q.count)
  if(q.act==='brood')eggs(g)
 }
 // Mark a stagnant position with a delayed geyser. Moving away resets it.
 for(const v of living){
  // Catch sustained circles with a delayed shot led along the player's orbit.
  if(!v.vault&&q.act!=='weak'&&d(v,b)<34&&d(v,b)>7){
   const r=d(v,b),theta=atan2(v.x,v.z+18)
   const omega=((v.vx||0)*cos(theta)-(v.vz||0)*sin(theta))/r
   v.orbit=abs(omega)>.29?(v.orbit||0)+dt:0
   if(v.orbit>(b.phase===1?2.15:1.65)){
    v.orbit=0;say(q,'circle')
    const h=theta+omega*1.25
    hazard(g,'rain',r*sin(h),r*cos(h)-18,4.9,1.25,365,.35)
   }
  }
  if(!v.anchor||d(v,v.anchor)>4.8||v.vault||q.act==='weak'){
   v.anchor={x:v.x,z:v.z};v.still=0
  }else if((v.still+=dt)>(b.phase===2?1.85:2.55)){
   hazard(g,'rain',v.x,v.z,5.7,1.14,515,.42)
   v.still=0;say(q,'still')
  }
 }
 resolve(g,b,living,dt)
 if(q.progress>=1){
  if(q.shell>=1&&!b.exposed&&!b.swipe){
   change(s,'weak');q.shell=0;b.exposed=q.duration
   const v=living.reduce((a,v)=>d(v,b)<d(a,b)?v:a)
   b.yaw=q.face=atan2(v.x,v.z+18)
   q.pads=[-.8,0,.8].map(a=>({x:15*sin(a+b.yaw),z:-18+15*cos(a+b.yaw)}))
  }else if(q.act==='idle')choose(g,b,living)
  else{change(s,'idle');q.duration=(b.phase===1?.44:.22)+random()*.26}
 }
 return false
}
