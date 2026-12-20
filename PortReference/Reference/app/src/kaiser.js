import {Euler,Quaternion,MathUtils,Vector3} from 'three'

const actors=new WeakMap()
const {sin,cos,PI,min,max,hypot,atan2,acos}=Math
const {clamp,damp,smoothstep:step}=MathUtils
const envelope=(t,a,b,c,d)=>step(t,a,b)*(1-step(t,c,d))
const bind=new Quaternion().setFromEuler(new Euler(11*PI/180,0,26*PI/180,'ZXY')).invert()

function rig(model){
  if(actors.has(model))return actors.get(model)
  const nodes={}
  model.traverse(n=>{if(n.isBone)nodes[n.name]=n})
  for(const side of [-1,1])for(const part of ['Elbow','Hand']){
    const bone=nodes[part+side];bone.rest=bone.position.clone()
  }
  const r={nodes,
    step:0,pace:0,forward:1,strafe:0,air:0,landing:0,tail:0,action:new Euler(),q:new Quaternion()}
  actors.set(model,r)
  return r
}

// Hip and knee solve leg length from ground contact. The two bind angles
// match the slight knee bend in the Blender rest pose.
const upper=hypot(.43,.058),lower=hypot(.428,.058)
const topBind=atan2(.058,.43),bottomBind=atan2(-.058,.428)
function plant(n,s,hipHeight,x,z,lift,pitch) {
  const hip=n['Hip'+s],knee=n['Knee'+s],foot=n['Foot'+s]
  const down=hipHeight-.174-lift,vertical=hypot(down,x)
  const distance=clamp(hypot(vertical,z),.085,upper+lower-.00001)
  const first=acos(clamp((upper*upper+distance*distance-lower*lower)/(2*upper*distance),-1,1))
  const second=acos(clamp((lower*lower+distance*distance-upper*upper)/(2*lower*distance),-1,1))
  const roll=atan2(x,down),theta=atan2(z,vertical)
  hip.position.y=hipHeight
  hip.rotation.set(topBind-theta-first,0,roll,'ZXY')
  knee.rotation.x=bottomBind-theta+second-hip.rotation.x
  foot.rotation.set(pitch-knee.rotation.x-hip.rotation.x,.118*s,-roll,'XZY')
}

export function animate(model,state,u={}){
  const power=state.regalia||0
  const third=state.combo===3&&state.attack<1&&state.cast>=1
  if(third)state={...state,skill:'mace',slot:0,cast:state.attack,attack:1}

  const {time:t=0,dt=.016,move=0,sprint=false,attack=1,combo=0,cast=1,slot=-1,hit=0,
    dead=0,air=0,menu=false,duck=0}=state
  const r=rig(model),n=r.nodes,b=n.Body,d=clamp(dt,0,.08)
  r.pace=damp(r.pace,+sprint,10,d)
  r.forward=damp(r.forward,state.forward??1,19,d)
  r.strafe=damp(r.strafe,-(state.strafe||0),19,d)
  const jump=step(air,.01,.57)
  const flight=clamp((air-r.air)/max(.001,d*6),-1,1)
  if(air<.01&&r.air>=.01)r.landing=1
  r.air=air
  r.landing=max(0,r.landing-d*4.5)
  const land=sin(PI*r.landing)
  const run=move*(1-jump*.89)*(1-dead),haste=r.pace*run
  r.step=state.gait?.phase??r.step+d*(12.8+4.5*r.pace)*(.34+.66*run)
  const stride=sin(r.step),lift=cos(r.step),breath=sin(t*2.32),sway=sin(t*1.61+.53)
  const skill=['mace','shards','siphon','curse'].indexOf(state.skill)
  const current=skill>=0?skill:slot
  const slam=current===0,wind=slam?envelope(cast,0,.26,.327,.53):0
  const crush=slam?envelope(cast,.321,.547,.64,1):0
  const spin=current===1?envelope(cast,0,.247,.683,1):0
  const turn=0
  const scale=max(.0001,power)
  n.Eclipse.scale.setScalar(scale)
  n.Eclipse.rotation.z=t*.23
  for(const s of [-1,1]){
    n['Infernal'+s].scale.setScalar(scale)
    n['Mantle'+s].scale.setScalar(scale)
    n['Mantle'+s].rotation.z=s*power*.095*sin(t*2)
    n['Guard'+s].scale.setScalar(1+.47*power)
  }
  if(model.userData.cloak)model.userData.cloak.set(t,run,power,r.strafe*run)

  const pull=current===2?envelope(cast,0,.14,.34,.92):0
  const drain=current===2?envelope(cast,.32,.57,.69,1):0
  const curse=current===3?envelope(cast,0,.21,.6,1):0
  const casting=envelope(cast,0,.09,.8,1)
  const alternate=combo%2===0?-1:1
  const draw=envelope(attack,0,.157,.195,.383)*(1-casting)
  const strike=envelope(attack,.127,.37,.534,1)*(1-casting)
  const swing=envelope(attack,.036,.301,.689,1)*(1-casting)
  const arc=alternate*(step(attack,.10,.79)*2.62-1.31)
  const flourish=menu?envelope(t%8.3,4.12,4.79,5.434,6.29):0
  const recoil=hit*(1-.66*casting)
  const crouch=.229*duck+.063*recoil+.116*land+.171*crush+.078*spin+.045*strike+.043*drain
  const hipY=1.017-crouch-run*(.081+.066*stride*stride)-.045*jump-.41*dead
  const twist=.063*sway+.179*run*stride+turn+.08*wind+.04*crush+.14*draw
      +.44*alternate*strike-.42*pull+.116*drain-.22*curse-.13*flourish
  const tilt=.22*duck+.027*breath+(.154*run+.131*haste)*r.forward+.601*crush
       -.225*wind+.191*strike-.14*recoil+.08*spin+.128*pull-.102*curse-.093*flourish+.162*jump
  b.position.set(.025*sway+.037*run*lift+.127*r.strafe*run-.087*wind+.064*crush,
    hipY+.037+.021*breath+.031*wind+.03*curse,.102*run*r.forward+.126*strike+.11*crush-.07*wind)
  b.rotation.set(tilt-.81*dead,twist,.021*sway-.112*run*r.strafe+.104*wind+.129*recoil-.065*crush+.46*dead,'YXZ')
  n.Helm.rotation.set(-.68*tilt+.028*breath+.11*wind+.19*crush-.084*flourish-.18*recoil,
                      -.66*(twist-turn)+.049*sin(t*1.78),-.03*sway+.085*recoil)
  n.Gaze.scale.y=1+.155*sin(t*3.46)+.31*curse+.25*wind
  const strideLength=run*(.345+.055*haste)*(1-.51*crush)
  for(const s of [-1,1]){
    const heel=lift*s,stroke=stride*s
    const footForward=heel>0?stroke:Math.tanh(stroke*2)*1.038
    const lateral=r.strafe*strideLength*footForward*.69
    const spread=s*(.036+.058*spin+.07*crush+.055*wind+.08*jump)
    const lock=state.gait?.legs[s]
    if(lock){
       const w=state.gait.weight,h=n['Hip'+s]
       const lat=(lock.px-h.position.x+lock.x)*w,z=lock.z*w
       const reach=n.Head?1.084:n.Helm?.864:.771
       const floor=n.Head?.137:n.Helm?.174:.109
       const lift=lock.lift*w
       const y=Math.min(hipY,floor+lift+Math.sqrt(Math.max(.06,reach*reach-lat*lat-z*z)))
       plant(n,s,y,lat,z,lift,lock.pitch*w,0)
    }else plant(n,s,hipY,spread+s*max(-.106,lateral*s),.06*s*(1-run)+r.forward*strideLength*footForward+
      s*(.112*crush+.134*jump),run*(.076*stroke*stroke+.228*max(0,heel))+
      jump*(.14-.059*s)+.031*wind,(.53*max(0,-stroke)-.35*max(0,stroke))*max(0,heel)*run+.21*jump+.08*flight)
    const arm=n['Arm'+s],elbow=n['Elbow'+s],hand=n['Hand'+s],shoulder=n['Guard'+s]
    const guard=s===-1
    const pump=run*stroke*(1-.91*max(swing,casting))
    const raise=guard?2.11*wind+.71*crush+.77*curse+.57*flourish+.661*strike+.314*spin:
         1.17*pull+.31*drain+1.49*curse+.715*wind+.347*spin
    const out=guard?.294*draw+.226*wind+.66*spin:.25*strike+.37*wind+.64*spin+.182*curse+.197*drain
    arm.rotation.set(-raise+.06*breath+(guard?.281:.66)*pump+.19*recoil-.241*jump+(guard?.176*draw:.216*crush),
       guard?.285*strike+.73*crush+.346*wind:-.191*pull-.087*curse,
       s*(.096+.014*sway+out+.134*jump+.064*haste+.16*dead),'YXZ')
    elbow.rotation.set(-.113-.027*breath-.192*run+(guard?-.21*wind+.33*crush+.151*strike:
      -.429*drain+.427*pull+.357*curse+.164*pump),s*(.075+.081*recoil),-s*.05)
    shoulder.rotation.set(-.16*raise+.061*pump+.03*breath,s*.043*sway,s*(.217*out+.103*raise+.062*recoil))
    if(!guard)hand.rotation.set(.012*breath+.421*pull-.28*drain,.27*curse,.105*run*stroke-.051*jump)
  }
  // Cancel accumulated arm rotation to keep the mace head on its own arc.
  // The overhead strike reaches ground contact at 552 ms of the 920 ms cast.
  const pitch=.194+.051*breath+.242*run+.093*haste-.26*draw+1.267*swing
      -1.122*wind+1.91*crush+1.068*spin-.531*curse-.421*flourish-.18*jump+.72*dead
  const yaw=arc*swing+.094*crush-.57*spin-.19*flourish
  const cant=.472+.057*sway+.215*run-.434*swing+.242*pull+.369*spin
       -.514*crush-.411*wind-.272*curse-.222*flourish+.112*jump
  r.action.set(pitch,yaw,cant,'YXZ')
  // Carry the end of one sweep through the start of the opposite arc.
  if(!third&&combo&&combo!==3&&cast===1){
    const follow=attack<1?1:clamp(((u.chainUntil||0)-(state.clock||0)-.66)*3,0,1)
    const blend=follow*(combo===1?step(attack,0,.18):1)
    r.action.x+=(1.46+.24*sin(PI*attack)-pitch)*blend
    r.action.y+=(arc-yaw)*blend
    r.action.z+=(-cant+.11*alternate)*blend
    b.rotation.y+=.32*arc*blend
  }
  const palm=n['Hand-1']
  palm.quaternion.copy(b.quaternion).multiply(n['Arm-1'].quaternion)
      .multiply(n['Elbow-1'].quaternion).invert().multiply(r.q.setFromEuler(r.action)).multiply(bind)
  n.Mace.scale.setScalar(1+.062*strike+.085*curse)
  n.Cape.rotation.set(.035*breath-.091*run-.17*land,-.182*spin,.025*sway+.107*run*stride)
  // Both hands track the same rotating haft through the overhead arc.
  const weight=slam?envelope(cast,0,.24,.73,1):0
  for(const side of [-1,1]){
    const arm=n['Arm'+side],el=n['Elbow'+side],hand=n['Hand'+side]
    hand.position.copy(hand.rest);el.position.copy(el.rest)
    if(!weight)continue
    const down=step(cast,.36,.60)
    const q=new Quaternion().setFromAxisAngle(new Vector3(1,0,0),-1.26+3.01*down)
    const pos=new Vector3(-.12,2.22,.24).lerp(new Vector3(-.05,.84,1.02),down)
    pos.z+=.28*sin(PI*down)
    pos.add(new Vector3(0,side===1?.24:0,0).applyQuaternion(q))
    const delta=pos.sub(b.position).applyQuaternion(b.quaternion.clone().invert()).sub(arm.position)
    const axis=delta.clone().normalize(),bend=new Vector3(.65*side,-.5,-.42)
    bend.addScaledVector(axis,-axis.dot(bend)).setLength(Math.sqrt(max(.015,.41**2-delta.lengthSq()/4)))
    const segment=delta.clone().multiplyScalar(.5).add(bend)
    const upperQ=new Quaternion().setFromUnitVectors(el.rest.clone().normalize(),segment.clone().normalize())
    const distal=delta.sub(segment).applyQuaternion(upperQ.clone().invert())
    arm.quaternion.slerp(upperQ,weight)
    el.quaternion.slerp(new Quaternion().setFromUnitVectors(hand.rest.clone().normalize(),distal.clone().normalize()),weight)
    el.position.setLength(el.rest.length()*(1-weight)+segment.length()*weight)
    hand.position.setLength(hand.rest.length()*(1-weight)+distal.length()*weight)
    if(side===-1)hand.quaternion.copy(b.quaternion).multiply(arm.quaternion).multiply(el.quaternion).invert().multiply(r.q.slerp(q,weight)).multiply(bind)
  }
}
