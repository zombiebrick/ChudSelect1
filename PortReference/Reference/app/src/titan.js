import * as T from 'three'
const rigs=new WeakMap(),{sin,cos,PI}=Math
const ease=(a,b,x)=>T.MathUtils.smoothstep(x,a,b)
export function titan(model,u,t=0){
 let r=rigs.get(model)
 if(!r){
  r={}
  model.traverse(n=>{
    if(!n.isMesh)return
    r[n.name]=n
    if(n.name==='Heart'||n.name.startsWith('Wing'))n.material=n.material.clone()
  })
  rigs.set(model,r)
 }
 const a=u.act,p=u.progress||0
 const intro=a==='entry',dead=a==='death',grow=a==='molt'
 const rise=intro?ease(.04,.55,p):1,fall=dead?ease(.18,.96,p):0
 const wings=grow?ease(.22,.71,p):u.phase===2?1:0
 const breath=sin(t*2.4),chant=(intro||grow||a==='roar'||dead)?sin(PI*p):0
 const attack=!dead&&!intro&&!grow&&a!=='idle'
 const wind=attack?ease(0,.41,p)*(1-ease(.43,.6,p)):0
 const strike=attack?ease(.42,.6,p)*(1-ease(.73,1,p)):0
 const sweep=a==='sweep'?wind-strike:0,smash=a==='slam'||a==='dive',jet=a==='jet'
 const lifting=(smash?1:jet?.62:.45)*wind
 const float=wings*(1.17+.74*sin(4*t))*(1-fall)+(a==='dive'?12*wind:0)
 const open=+!!u.exposed,beat=.5+.5*sin(t*6)
 const drop=18*(rise-1)-23*fall
 r.Hull.position.y=13+drop+float+.32*breath+2*chant-(smash?2.2:1)*strike
 r.Hull.rotation.set(.031*breath-.25*chant-.15*wind+.27*strike+.74*fall,sweep*.58,.035*sin(t)+fall*.16)
 r.Crown.rotation.set(-.19*chant+.09*strike+.047*breath,.11*sin(t*1.6),.04*cos(t*1.2))
 r.Heart.scale.setScalar(.95+.09*beat+open*.25)
 r.Heart.material.emissive.setHex(0xff5707)
 r.Heart.material.emissiveIntensity=open?.7+beat*.51:.03
 for(const s of [-1,1]){
  const id=s===1?'R':'L'
  const wing=r['Wing'+id]
  wing.visible=wings>.002
  wing.scale.setScalar(Math.max(.001,wings))
  wing.rotation.set(.04*sin(6*t),s*(.34+.55*sin(4*t)+fall),s*(.11*sin(4*t+.83)-.69*(1-wings)-.45*fall))
  wing.material.emissive.setHex(0x075858)
  wing.material.emissiveIntensity=.36+.27*beat
  r['Hip'+id].position.y=13+drop+float
  r['Hip'+id].rotation.x=.2*chant+.34*wings+.32*fall+.09*strike
  r['Shin'+id].rotation.x=-.25*wings-.6*fall
  r['Jaw'+id].rotation.y=s*(.14+.13*sin(21*t)+.24*chant+.31*strike)
  r['Arm'+id].rotation.set(-.14-.12*breath-1.94*lifting-.77*chant-(jet?.95:.1)*strike+.22*fall,-.16*s+.32*sweep,s*(.09+.36*wind+.6*chant-.35*strike-.36*fall))
  r['Claw'+id].rotation.set(.16+.09*sin(2.1*t+s)-.61*lifting-.21*chant,.21*s*sin(1.4*t),s*(.13*sin(2*t)+.16*strike))
  if(u.swipe&&s===u.clawSide){
   const age=u.swipeLength-u.swipe,windup=u.swipeLength-.36
   const swing=ease(windup-.145,windup+.07,age)
   const w=ease(0,.105,age)*(1-ease(windup+.08,u.swipeLength,age))
   const arm=r['Arm'+id],claw=r['Claw'+id]
   arm.rotation.set(arm.rotation.x*(1-w)+w*(-.74+1.12*swing),arm.rotation.y*(1-w)+s*w*(.58-2.02*swing),s*w*(.6-1.36*swing))
   claw.rotation.set(.38*w,-s*.81*w,-s*.55*w)
  }
  r['Finger'+id].rotation.z=s*(-.19-.15*sin(4*t+s)-.54*wind+.36*strike)
  r['Shutter'+id].rotation.y=-s*(open?1.32:.04+.03*beat)
 }
}
