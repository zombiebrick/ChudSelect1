import {fingers} from './digits.js'
import {simulateTail} from './tail.js'
import * as THREE from 'three'

// The GLBs carry the actual pivots, including the skinned tail chain.
// Pose these directly in local space. Only the gait and directional blend weights carry over between frames.
const rigs = new WeakMap()
const { sin, cos, PI, min, max, abs } = Math
const ease = THREE.MathUtils.smoothstep
const pulse = (p,a,b,c,d) => ease(p,a,b)*(1-ease(p,c,d))
const axes = new THREE.Euler()
const rot = new THREE.Quaternion(), inv = new THREE.Quaternion(), tmp = new THREE.Vector3()
const chain=new THREE.Matrix4(),foot=new THREE.Matrix4()
const sides = [[-1,'L'],[1,'R']]
const tau = 2*PI

function bind(model) {
    const joints = {}
    const expressions=[]
    model.traverse(n=>{
        if(!n.isMesh&&!n.isBone)return
        joints[n.name]=n
        if(n.morphTargetDictionary?.Blink!=null){
            expressions.push(n)
            // The base photograph already receives the full scene lighting.
            // Emissive maps bypass the vertex color that feathers the temples.
            if(n.material.map)n.material.emissive.setScalar(0)
        }
    })
    const rig = {joints,expressions,phase:.65,sprint:0,inertia:0,accel:0,bank:0,turnLag:0}
    if(joints.SocketMouth){
      rig.clips={}
      for(const c of model.animations)rig.clips[c.name.slice(4)]=c.tracks.map(t=>[joints[t.name.split('.')[0]],t.createInterpolant(),c.duration])
      rig.fur=[]
      model.traverse(o=>{if(o.morphTargetDictionary?.Frazzled!=null)rig.fur.push(o)})
    }
    rigs.set(model,rig)
    return rig
}

// A plant pivots around the front edge as the foot leaves the ground. During
// recovery the knee comes up before the boot swings under it. Compensating the
// hip twist here lets Daniel punch while he keeps his footing.
function stepLeg(n, side, label, phase, run, haste, air, brace, fall, forward, strafe) {
    const hip = n['Leg'+label], boot = n['Boot'+label]
    const body = n.Body
    const reach = sin(phase)*side, swing = max(0,cos(phase)*side)
    const toe = max(0,-reach)*swing
    const contact = run*(1-air)*(1-fall)
    const lift = contact*(.182+.058*haste)*swing
    const angle = contact*(-.837*reach*forward-.354*swing) + air*(-.458*side-.31)
    const pitch = contact*(1.24*toe-.286*max(0,reach)*swing)*forward + air*(.4-.27*side)
    const stance = .06*brace+.08*run+.25*air
    const roll = side*(stance+.154*abs(strafe)*run)-.654*reach*strafe*contact
    const yaw = side*(.094*brace+.056)-.212*strafe*contact
    rot.setFromEuler(axes.set(angle,yaw,roll,'YXZ'))
    inv.copy(body.quaternion).invert()
    hip.quaternion.copy(inv).multiply(rot)
    // Rotation and translation are solved independently to keep the shoe
    // level for side steps and to tip it off the toe during a forward stride.
    boot.rotation.set(pitch,yaw,-.152*strafe*toe*contact,'YXZ')
    boot.quaternion.premultiply(rot.invert())
    boot.position.set(side*.072,-.284,-.005)
    if(air>=1 || fall>=1)return
    hip.updateMatrix()
    boot.updateMatrix()
    chain.multiplyMatrices(body.matrix,hip.matrix)
    foot.multiplyMatrices(chain,boot.matrix)
    // Support of the rounded sole along the vertical axis. Calculate in
    // character space, independent of avatar scale and camera orientation.
    const m=foot.elements,points=boot.geometry.attributes.position.array
    let bottom=Infinity
    for(let i=0;i<points.length;i+=3){
        const h=m[1]*points[i]+m[5]*points[i+1]+m[9]*points[i+2]
        if(h<bottom)bottom=h
    }
    const dy=THREE.MathUtils.clamp(lift-bottom-m[13],-.117,.154)*(1-max(air,fall))
    const c=chain.elements
    tmp.set(c[1],c[5],c[9])
    boot.position.addScaledVector(tmp,dy/tmp.lengthSq())
}

// Derive the flight direction and a short landing spring from the replicated
// height. World translation is already applied by the renderer.
function jumpPose(rig,height,dt) {
    const jump=rig.jump||(rig.jump={previous:0,velocity:0,peak:0,elapsed:1,weight:0})
    const y=Math.max(0,height||0), d=Math.min(.08,Math.max(.001,dt||.016))
    if(y>.001) {
        jump.peak=Math.max(y,jump.peak)
        jump.elapsed=1
    } else if(jump.previous>.001) {
        jump.weight=ease(jump.peak,.04,1.15)
        jump.peak=0
        jump.elapsed=0
    }
    jump.velocity=THREE.MathUtils.damp(jump.velocity,THREE.MathUtils.clamp((y-jump.previous)/(d*5.6),-1,1),26,d)
    jump.previous=y
    jump.flight=ease(y,.008,.51)
    jump.rise=jump.flight*jump.velocity
    jump.tuck=jump.flight*(1-.61*Math.abs(jump.velocity))
    const u=jump.elapsed
    jump.land=jump.weight*(pulse(u,0,.053,.062,.19)-.217*pulse(u,.117,.195,.222,.34))
    jump.elapsed+=d
    return jump
}

export function animate(model,state) {
    const r=rigs.get(model)||bind(model)
    jumpPose(r,state.air,state.dt)
    motion(r,state)
    pose(model,state)
    if(r.joints.Tome)flyBook(r.joints,state,r)
    if(r.expressions.length)expression(r,state)
}
// Torso, whisker and tail follow-through when a player stops or changes
// direction. Keep the response continuous across network snapshot rates.
function motion(r,state){
    const dt=THREE.MathUtils.clamp(state.dt||1/60,.001,.08)
    const pace=(state.move||0)*(state.sprint?1.32:1)
    const side=pace*(state.strafe||0)
    r.inertia=THREE.MathUtils.damp(r.inertia,pace,6.82,dt)
    r.accel=THREE.MathUtils.damp(r.accel,pace-r.inertia,14.4,dt)
    r.bank=THREE.MathUtils.damp(r.bank,side,5.23,dt)
    r.turnLag=THREE.MathUtils.damp(r.turnLag,side-r.bank,12.4,dt)
}
function expression(r,state){
    const n=r.joints,cat=!!n.CatArmL
    const {time:t=0,hit=0,attack=1,cast=1,dead=0}=state
    const q=(t+(cat?1.04:0))%6.73
    const blink=max(pulse(q,.426,.489,.521,.623),
       pulse(q,3.49,3.57,3.604,3.702),pulse(q,3.754,3.81,3.841,3.951))
    const bite=pulse(attack,.036,.206,.376,.711)
    const cry=pulse(cast,.085,.271,.435,.86)
    const earMovement=sin(t*8.317)+.65*sin(12.61*t)
    const sniff=cat?.046+.031*sin(t*3.1):.088+.077*sin(t*11.13)
    for(const mesh of r.expressions){
        const dict=mesh.morphTargetDictionary
        const keys=mesh.morphTargetInfluences
        keys[dict.Blink]=min(1,max(blink,.84*hit,dead))
        keys[dict.Snarl]=min(1,sniff+(cat?.36:.92)*bite+.76*cry)
    }
    for(const [s,key] of sides){
        const whisker=n['Whiskers'+key]
        if(!whisker)continue
        whisker.rotation.set(-.139*bite+.043*earMovement+.131*hit,
            s*(.045*sin(6.2*t+s)+.139*r.inertia-.185*bite)-.128*r.turnLag,
            s*(.063*earMovement+.081*cry-.126*hit))
    }
}

function pose(model,state) {
    const {time:t=0,dt=.016,move=0,sprint=false,attack=1,combo=0,cast=1,slot=-1,
        hit=0,dead=0,air=0,menu=false}=state
    const r=rigs.get(model)||bind(model)
    const n=r.joints,body=n.Body,head=n.Head
    if(!body||!head)return
    if(n.ForeL)return naturalRat(model,state,r)
    if(n.CatArmL)return naturalCat(model,state,r)
    const cat=!!n.Halo
    const delta=min(.08,dt),fall=ease(dead,0,.9)
    r.sprint=THREE.MathUtils.damp(r.sprint,sprint?1:0,12,delta)
    const {flight:hop,rise:climb,tuck,land}=r.jump
    const run=move*(1-fall)*(1-.81*hop),haste=run*r.sprint
    // Filter abrupt key changes so the hips do not pop when reversing.
    const strafeTarget=state.strafe||0
    const forwardTarget=Number.isFinite(state.forward)?state.forward:1
    const strafe=r.strafe=THREE.MathUtils.damp(r.strafe??strafeTarget,strafeTarget,22,delta)
    const forward=r.forward=THREE.MathUtils.damp(r.forward??forwardTarget,forwardTarget,22,delta)
    const lateral=strafe*run, travel=forward*run
    const phase=r.phase=state.gait?.phase??(r.phase+delta*(15+haste*4.6)*(.41+.59*run))%tau
    const stride=sin(phase),sway=cos(phase),breath=sin(t*(cat?2.18:3.84))
    const free=1-run
    const mt=menu?t%7.4:0
    const look=menu?pulse(mt,2.61,3.08,3.47,4.13):0
    const wave=menu?pulse(mt,4.28,4.63,5.32,5.74):0
    const blink=max(pulse(t%4.82,3.36,3.409,3.437,3.54),pulse(t%4.82,3.59,3.63,3.66,3.74),.61*hit,fall)

    // Casts layer over basic attacks, which themselves override only the
    // striking arm. Time is normalized so haste and menu previews stay in sync.
    const anticipation=pulse(cast,0,.128,.159,.31)
    const release=pulse(cast,.135,.337,.496,.961)
    const q=slot===0?release:0,e=slot===1?release:0,ult=slot===3?release:0
    const surge=slot===2?pulse(cast,0,.198,.48,.94):0
    const whip=(!cat&&slot===0)?ease(cast,.079,.82):0
    const casting=max(anticipation,release,surge)
    const alternate=combo%2?-1:1,heavy=combo%3===0?1:0
    const coil=pulse(attack,0,.096,.126,.249)*(1-casting)
    const strike=pulse(attack,.084,.292,.406,.949)*(1-casting)
    const punch=alternate*(strike-.39*coil)
    const freeArm=1-max(strike,coil,casting,wave)
    const swayIdle=sin(1.83*t+.43)*free
    const recoil=(hit*(1-fall)),idle=free*(1-casting)
    const lean=travel*(cat?.19:.151)+.041*run+haste*.155*forward
    const nod=cat?.036*breath:.054*breath
    const turn=-.198*lateral+(cat?-.17:-.406)*punch + .086*swayIdle + .164*run*stride
        + (cat?.147*e:.35*e) - .22*look + .172*wave + .152*anticipation
    const bend=lean-(cat?.128:.052)*breath*idle-.213*recoil+.17*anticipation
        + (cat?-.127*strike-.196*ult+.152*q:.129*strike+.186*e+.095*ult)
        - .201*surge-.161*climb+.128*tuck+.148*land
    const tilt=(cat?.283:.157)*lateral+.047*swayIdle+.072*run*sway+.062*punch-.11*recoil-.091*look+.124*wave
    const bounce=cat?.104*breath+.061*sin(t*4.93)*run:
        -.071*run*stride*stride+.025*run*cos(phase*2+.184)+.021*abs(lateral)*stride*stride
    const crush=.074*anticipation+.05*coil+.093*recoil-.043*surge+.161*land
    const spring=(.018*idle*breath+.036*strike+.074*ult)-crush
    body.position.set(-.054*lateral+.025*swayIdle+.054*run*sway+.055*punch,
        (cat?1.006+.033*run:.66)+bounce+.33*spring+(cat?.176*ult+.084*e:.198*q+.065*ult),
        (cat?-.074:.109)*strike+.066*run-.034*surge+.083*e)
    body.rotation.set(bend,turn+tau*whip,tilt,'YXZ')
    body.scale.set(1-.32*spring,1+spring,1-.29*spring)
    body.updateMatrix()
    // Eyes track the opponent while shoulders rotate beneath the head.
    head.rotation.set(-.59*bend+nod+.072*recoil-.081*ult-.049*wave,
        -.63*turn+.055*sin(2.61*t)*idle-.16*look,
        -.53*tilt+.105*look-.058*wave+.025*sin(t*3.4)*idle,'YXZ')
    if(cat) {
        const halo=n.Halo
        halo.rotation.set(-.45*bend+.03*breath,.069*swayIdle,
            .118*sin(t*1.33)+.25*strike+.653*q-.414*e+1.196*ult-.41*surge,'ZXY')
        halo.scale.setScalar(1+.024*breath+.104*q+.132*e+.314*ult-.077*anticipation)
    }

    for(const [s,k] of sides){
        const eye=n['Eye'+k]
        if(eye)eye.scale.y=1-.944*blink
        const ear=n['Ear'+k],ribbon=n['Ribbon'+k]
        const flick=pulse((t+.735*s+5.29)%5.29,1.15,1.238,1.261,1.456)
        ear.rotation.set(-.12*run+.087*sin(2.5*t+s)+.238*flick-.23*recoil-.283*surge-.248*climb+.174*land,
            .108*sin(t*2.8+s),s*(.057*breath-.267*flick+.175*recoil-.138*ult))
        ribbon.rotation.set(.117*sin(4.9*t+s)+.31*run+.26*haste+.143*run*sin(2*phase+s)
                -.236*recoil+.278*surge-.387*climb+.143*strike,
            -.36*lateral-.39*turn+.142*sin(4.15*t+s)+.188*stride*run,
            .087*sin(5.55*t+s)-s*.093*run)
        const arm=n['Arm'+k],palm=n['Fist'+k]
        const hand=s===alternate?strike:0,wind=s===alternate?coil:0,other=strike-hand
        const show=s<0?wave:0, pump=s*stride*run*freeArm*(forward+.32*abs(strafe))
        const fidget=.081*breath+.064*sin(t*2.87+s)*free
        if(cat){
            const aim=hand+.754*q+.839*ult
            const fling=.941*e+.645*ult
            arm.rotation.set(.29*run+fidget-.527*aim+.24*wind-.248*fling+.16*pump-.54*show-.695*surge,
                s*(-.473*aim+.194*wind+.42*fling-.232*surge-.214*show),
                -.266*lateral+s*(.183+.098*breath+.36*surge+.54*fling+.236*recoil+.368*hop+.81*show+.374*fall),'ZYX')
            palm.rotation.set(.27*run-.116*aim-.2*fling+.273*show*sin(t*17),
                s*(-.154*aim+.161*fling+.264*show*cos(t*17)),s*(.11*breath+.257*aim+.314*fling))
            arm.scale.setScalar(1+.16*aim)
            palm.scale.setScalar(1+.116*aim+.163*fling)
            n['Leg'+k].rotation.set(.472*travel+.127*haste+.116*sin(t*2.58+s)+.16*ult+.33*surge,
                s*.144,s*(.049*breath+.058*run+.073*e)+.226*lateral)
            n['Boot'+k].rotation.x=.091*sin(t*3.1+s)+.349*run+.265*e+.346*hop
        } else {
            const lob=s<0?e:0
            const drive=hand+.832*lob+.731*ult
            const upper=hand*heavy
            arm.rotation.set(-.194+fidget+.912*pump-.418*drive-.243*upper+.346*wind+.174*other
                    + .29*q-.695*surge-.41*show-.264*recoil,
                s*(-.438*drive+.238*wind+.171*other+.379*q-.232*surge+.178*show),
                -.185*lateral+s*(.052+.133*run+.573*surge+.471*q+.286*ult+.242*hop+.798*show+.328*fall),'ZYX')
            palm.rotation.set(-.094-.231*pump+.194*drive+.231*upper-.146*wind-.147*other
                    -.166*show+.21*show*sin(t*18),
                s*(-.124*drive+.22*q-.579*show),s*(-.401*hand+.38*q+.106*ult))
            arm.scale.setScalar(1+.212*drive+.118*upper)
            palm.scale.setScalar(1+.173*drive+.146*upper+.13*show)
            stepLeg(n,s,k,phase,run,haste,max(hop,q),max(strike,casting),fall,forward,strafe)
        }
    }

    // Lag propagates along the tail instead of moving it as a single rod.
    for(let i=0;i<6;i++){
        const lag=.67*i,base=i===0
        const link=n['Tail'+i]
        link.rotation.set((base?-.38*bend:.046*sin(t*3.6-lag))+.069*run*sin(phase*2-lag)
                +.135*recoil*cos(lag)+.093*ult,
            (base?-.25*lateral-.61*turn:0)+.086*sin(t*3.26-lag)+.124*run*sin(phase-lag)+.179*q,
            .044*sin(4.19*t-lag)+.034*run*sin(phase-lag)+.122*surge)
    }
    model.rotation.set(-1.414*fall,.113*fall,.274*fall)
    model.position.y=.824*fall+.213*sin(PI*dead)
}

// Quadruped locomotion. Each elbow points back and each stifle points forward.
// The paw is planted in model space and the shoulder follows the curved spine.
const target=new THREE.Vector3(),pole=new THREE.Vector3(),upper=new THREE.Vector3()
const lower=new THREE.Vector3(),rest=new THREE.Vector3(),bodyInverse=new THREE.Matrix4()
function solveLimb(n,name,rear,x,y,z,roll,pitch,yaw,hang=0){
    const a=n[name], b=n[name+'Shin'], c=n[name+'Paw']
    const L=b.position.length(), M=c.position.length()
    target.set(x,y,z).applyMatrix4(bodyInverse).sub(a.position)
    const d=THREE.MathUtils.clamp(target.length(),abs(L-M)+.008,L+M-.001)
    target.normalize()
    pole.set(rear?0:Math.sign(a.position.x)*(.91-.61*hang),0,rear?1:-.64-.36*hang).transformDirection(bodyInverse)
    pole.addScaledVector(target,-pole.dot(target)).normalize()
    const mid=(L*L+d*d-M*M)/(2*d)
    upper.copy(target).multiplyScalar(mid).addScaledVector(pole,Math.sqrt(max(0,L*L-mid*mid)))
    lower.copy(target).multiplyScalar(d).sub(upper).normalize()
    a.quaternion.setFromUnitVectors(rest.copy(b.position).normalize(),upper.normalize())
    rot.setFromUnitVectors(rest.copy(c.position).normalize(),lower)
    b.quaternion.copy(a.quaternion).invert().multiply(rot)
    inv.copy(n.Body.quaternion).multiply(rot).invert()
    c.rotation.set(pitch,yaw,roll,'YXZ')
    c.quaternion.premultiply(inv)
}
function naturalRat(model,state,r){
    const {time:t=0,dt=.016,move=0,sprint=false,attack=1,combo=0,cast=1,slot=-1,
        hit=0,dead=0,air=0,menu=false}=state
    const n=r.joints,body=n.Body,head=n.Head
    const {flight:catchAir,rise:climb,tuck,land}=r.jump
    const delta=min(.08,dt),fall=ease(dead,0,.88),run=move*(1-fall)*(1-.92*catchAir)
    r.sprint=THREE.MathUtils.damp(r.sprint,sprint?1:0,11,delta)
    const gallop=r.sprint*run
    const strafe=r.strafe=THREE.MathUtils.damp(r.strafe??0,state.strafe||0,21,delta)
    const forward=r.forward=THREE.MathUtils.damp(r.forward??1,Number.isFinite(state.forward)?state.forward:1,21,delta)
    const p=r.phase=state.gait?.phase??(r.phase+delta*(13.22+gallop*3.33)*(.32+.68*run))%tau
    const breath=sin(3.66*t),inhale=sin(10.7*t),mt=menu?t%7.22:0
    const rise=0
    if(r.clips){
      const id=state.channel?'Inhale':state.drag?'Light':state.erupt?'Emerge':hit>.1?'Hit':attack<1?['BiteL','BiteR','Lunge'][combo%3]:menu&&state.packTime>21?'Victory':'Scurry'
      const f=THREE.MathUtils.clamp(({Inhale:1-state.channel/2,Light:1-state.drag/1.8,Emerge:1-state.erupt/.45,Hit:1-hit,Scurry:(p/tau)%1,Victory:((state.packTime||0)-21)/2})[id]??attack,0,1)
      for(const [bone,track,duration] of r.clips[id]||[])if(bone)bone.quaternion.slerp(rot.fromArray(track.evaluate(f*duration)),1-Math.exp(-dt*38))
      for(const m of r.fur){m.morphTargetInfluences[m.morphTargetDictionary.Frazzled]=state.nic?min(1,state.nic*3)*(.94+.06*sin(t*57)):0}
      n.Spine0.rotation.y=.082*run*sin(p)+.043*strafe
      if(state.nic)head.scale.setScalar(1.08+.025*sin(t*42))
      else head.scale.setScalar(1-.084*(state.inhale||0))
    }
    const up=r.stand=THREE.MathUtils.damp(r.stand??1,(state.dig||state.plunge||state.duck||state.nic&&!state.drag&&!state.channel||sprint&&move>.1)?0:1,19,delta)
    const stand=up*(1-fall)*(1-.84*snapAmount(attack))*(1-.82*(state.erupt||0)/.45)
    function snapAmount(t){return pulse(t,.02,.25,.43,.98)}
    const idling=state.propTime??0
    const pick=pulse(idling,1.05,1.42,1.64,1.99),drag=pulse(idling,1.66,2.12,3.08,3.72)
    const hold=state.hold||0
    const sniff=pulse(mt,1.36,1.89,2.272,2.77)
    const prep=pulse(cast,0,.131,.162,.317)
    const power=pulse(cast,.136,.335,.546,.97)
    const whip=slot===0?power:0,spit=slot===1?power:0,burst=slot===2?power:0,swarm=slot===3?power:0
    const twist=slot===0?tau*ease(cast,.043,.861):0
    const hand=combo%3===2?0:combo%2?1:-1
    const recoil=pulse(attack,0,.089,.117,.262)
    const snap=pulse(attack,.083,.293,.404,.934)*(1-max(prep,power))
    // Brief suspension between the rear push and forepaw plant in a gallop.
    const extension=sin(p-.31)
    const flight=max(0,-cos(p-.32))*gallop
    const dive=state.plunge?1-state.plunge/.45:0,emerge=(state.erupt||0)/.45
    const stretch=extension*(.52*run+.68*gallop)+.92*sin(dive*PI)+.86*emerge
    const pitch=-1.105*stand+(state.plunge?1.29*Math.tanh(6*(dive-.48)):state.dig?1.18:-.96*emerge)-(state.drag?.19:0)+.127*run*sin(2*p)*(.37-.37*gallop)+.115*stretch-.23*rise
        -.094*swarm+.138*prep-.11*snap+.13*sniff-.201*burst-.216*hit-.177*climb+.148*land+.117*r.accel-.094*flight
    const yaw=.135*run*stand*sin(p)+.038*sin(1.95*t)*(1-run)-.265*strafe*run+.183*run*cos(p)+.155*hand*snap-.116*spit
    const roll=.041*run*sin(p)+.062*strafe*run+.13*hand*snap+.108*hit+.139*r.turnLag
    body.position.set(.029*run*cos(p),.737+.017*breath-.052*run+.041*run*sin(2*p)+.068*flight-.061*abs(r.accel)
            +.163*rise-.089*prep-.068*recoil+.081*snap+.084*swarm+.156*whip+.073*burst-.111*land,
        .41*snap+.06*spit-.076*rise+.054*gallop)
    body.rotation.set(pitch,yaw+(slot===0?tau*ease(cast,.06,.78):0),roll,'YXZ')
    body.scale.set(1+.022*breath-.046*stretch+.093*burst+.055*land,1+.03*breath-.067*stretch+.063*prep,
        1+.214*stretch+.048*r.accel+.205*snap-.078*recoil+.039*spit)
    body.position.y+=stand*(.604+.071*run*sin(p*2-.5))
    body.position.x+=(state.nic?.035*sin(t*58):0)+.129*stand*run*sin(p)
    const wheeze=state.cough?pulse(1-state.cough,0,.108,.18,.49)+.61*pulse(1-state.cough,.38,.51,.56,.99):0
    body.rotation.x+=.32*wheeze
    body.position.y-=.088*wheeze
    body.position.z-=stand*.08
    // Weight settles onto one hip before the shoulder counter-rotates.
    const relaxed=stand*(1-catchAir)*(1-max(hold,state.lightGrip||0,state.inhale||0,whip,spit,swarm,burst))
    const shiftTime=t%13.6
    const drift=u=>pulse(u,1.3,2.44,4.48,5.96)-.78*pulse(u,7.31,8.19,10.66,12.81)
    const shift=drift(shiftTime)*relaxed*(1-run),chest=sin(1.94*t+.39*sin(.72*t))
    const idleWeight=stand*(1-run),turnHead=state.drawBack||0
    body.position.x+=.087*shift
    body.position.y-=.022*abs(shift)
    body.rotation.z+=.067*shift
    body.rotation.y+=.085*shift
    body.rotation.y+=idleWeight*(.123*sin(t*1.5)-.134*hold+.153*turnHead)
    body.rotation.z+=idleWeight*(.038*sin(t*2.08)+.054*turnHead)
    body.rotation.x+=idleWeight*(.045*breath+.11*hold-.075*(state.inhale||0))
    const prepareStep=menu?pulse(idling,19.09,19.59,20.13,20.63):0
    body.position.x-=.123*prepareStep
    body.position.y-=.09*(state.stamp||0)
    body.rotation.x+=.14*prepareStep-.069*(state.expel||0)
    body.scale.x*=1+.032*((state.inhale||0)-(state.expel||0))
    body.updateMatrix()
    bodyInverse.copy(body.matrix).invert()
    head.rotation.set((state.drag?.06*sin(state.drag*3.7):0)-.099-.42*pitch+.026*breath+.026*inhale-.071*rise-.199*swarm+.21*sniff
            -.121*recoil+.218*snap-.177*spit-.18*burst-.175*hit+.091*climb-.081*land,
        -.71*yaw-.193*r.turnLag+.092*(1-run)*sin(2.32*t)+.216*rise-.119*sniff+.115*hand*snap,
        (state.drag?.21:0)-.46*roll+.052*breath+.226*rise+.121*hit,'YXZ')
    head.rotation.x+=stand*(.635+.08*pick-.035*drag)
    head.rotation.z+=stand*.137*drag
    head.rotation.x+=.62*(state.crash||0)+.17*sin(t*31)*(state.crash||0)
    head.rotation.x-=.13*(state.inhale||0)+.22*(state.channel?1-state.channel/2:0)
    if(state.nic){head.rotation.y+=.093*sin(t*62);head.rotation.z+=.06*cos(t*43)}
    head.position.z=.539+.029*inhale+.167*snap+.096*spit-.068*recoil
    head.position.y=.156+.017*breath-.052*sniff+.035*swarm-.027*run*sin(2*p-.43)
    head.rotation.x+=menu?.41*pulse(idling,18.48,19.04,20.13,20.5)-.17*state.expel:0
    head.rotation.y-=(state.expel||0)*.35
    head.rotation.z-=.062*shift
    head.rotation.y+=idleWeight*(.18*turnHead-.17*hold+.1*sin(t*2.31))
    head.rotation.x+=idleWeight*(.16*hold-.14*turnHead)
    if(state.withdrawal&&!state.drag){
      head.rotation.z+=.046*sin(t*24)+.027*sin(t*42)
      head.rotation.x+=.12+.042*sin(t*15)
    }
    head.rotation.x+=.23*wheeze
    head.updateMatrix()
    const mouth=r.mouth??=new THREE.Vector3();mouth.copy(n.SocketMouth.position).applyMatrix4(head.matrix).applyMatrix4(body.matrix)
    const gripTarget=r.gripTarget??=new THREE.Vector3()
    for(const [s,k] of sides){
        const flick=pulse((t+4.58+s*.471)%4.58,.67,.741,.786,.917)
        n['Ear'+k].rotation.set(-.17*run-.31*gallop+.074*sin(t*4.3+s)-.283*flick+.109*rise
                -.273*snap-.32*hit-.294*burst-.231*climb+.251*land,.117*s*inhale,s*(.046*breath+.18*flick+.23*hit))
        for(const rear of [false,true]){
            const name=(rear?'Rear':'Fore')+k
            const a=p+(s<0?PI*(1-.858*gallop):0)+(rear?PI+.09+.34*gallop:0)
            const returnStroke=cos(a)
            const reach=returnStroke<0?Math.tanh(1.48*sin(a))*1.104:sin(a)
            const recovery=max(0,returnStroke)
            const stride=run*(.326+.163*gallop)*(1-whip)
            const swipe=rear?0:snap*(hand===s?1:.28)
            const lift=(rear?.181:.216)*run*recovery+.124*catchAir+.133*tuck+.236*whip+.065*flight
                +(rear?0:.332*rise+.24*swarm+.269*swipe+.16*spit+.213*burst)
            const x=(rear?.375:.305)*s-strafe*stride*reach*.733+s*(.076*whip+.091*swipe+.067*run*recovery+.129*burst)
            const z=(rear?-.813:.536)+forward*stride*reach+.48*swipe+(rear?-.162*catchAir+.242*tuck:.193*catchAir-.173*tuck)
                 + (rear?0:.073*swarm+.082*rise)
            const tip=run*recovery*(.34-.57*reach)+.352*rise+.367*tuck+.324*climb+.28*whip-.317*swipe
            const lock=state.gait?.legs[rear?2*s:s]
            const w=lock?state.gait.weight*(1-max(whip,swipe,swarm)):0
            const phase=p+(s<0?PI:0),swing=sin(phase)*run
            const freeX=lock?lock.px+lock.x*w:x
            const freeY=(rear?.105:.097)+(lock?lock.lift*w:lift)
            const freeZ=lock?(rear?-.813:.536)+lock.z*w:z
            const touch=state.floor?.[name]||0
            const arm=s<0?hold:state.lightGrip||0,scratch=s>0&&!rear?state.idleScratch||0:0
            const grip=state.grab||0
            const reachLip=state.toLip||0,fire=state.strike||0,reachPack=state.transfer||0
            const sway=sin(phase-.65)*run
            let hang=0
            let walkX=freeX,walkY=freeY,walkZ=freeZ+.493
            let rollW=.035*s,pitchW=-.15*swing,yawW=.05*s
            if(!rear){
              const shoulder=n[name],lead=stand*(.09*sway+.038*sin(t*2+s)+.107*arm)
              hang=stand*(1-max(arm,scratch))*(1-catchAir)*(1-max(whip,spit,burst,swarm))
              const lean=sin(t*1.55+s*.49),settle=.04*sin(t*2.3+s)
              shoulder.position.set(s*(.295+stand*(.069+.037*cos(phase)*run-.062*arm)+.069*hang),.07+lead-.036*hang,.481+stand*(.045*swing+.032*breath+.029*arm)+hang*(-.06+.025*chest-.038*s*shift))
              const anchor=tmp.copy(shoulder.position).applyMatrix4(body.matrix)
              const trail=drift((shiftTime+13.39)%13.6)
              const swingBack=.29*run*sin(phase-1.07)
              const offX=s*(.218+.025*lean+.027*s*trail+.025*run)
              const offZ=.121+.035*sin(t*1.71-.7*s)+.047*s*trail+swingBack
              const drop=Math.sqrt(max(.25,.858**2-offX**2-offZ**2))
              walkX=THREE.MathUtils.lerp(s*(.436+.047*cos(phase)*run+settle),anchor.x+offX,hang)
              walkY=THREE.MathUtils.lerp(1.29+.07*breath+.087*sin(phase-.95)*run+.18*max(0,swing)+.52*scratch,anchor.y-drop-.008*lean,hang)
              walkZ=THREE.MathUtils.lerp(.53+.265*sway+.045*sin(t*3.2+s)+.14*scratch,anchor.z+offZ,hang)
              pitchW=THREE.MathUtils.lerp(.51+.19*swing-.32*arm,1.36-.4*swingBack+.061*lean,hang)
              rollW=s*(.36+.12*sway)*(1-arm)+hang*s*1.04
              yawW=-s*(.33+.16*sway)*(1-arm)+hang*s*(.23+.08*chest)
              const aim=(x,y,z,w)=>{
                walkX+=(x-walkX)*w;walkY+=(y-walkY)*w;walkZ+=(z-walkZ)*w
              }
              if(s<0)aim(-.305,1.34+.026*breath,.593,hold)
              else{
                const transfer=pulse(idling,.27,.71,1.37,1.66)
                const lipX=mouth.x+.105,lipY=mouth.y-.125,lipZ=mouth.z-.018
                const handBack=turnHead*(1-reachLip)
                aim(-.121+(lipX+.121)*reachPack,1.54+.026*breath+(lipY-1.54)*reachPack+.12*sin(PI*reachPack),.69+(lipZ-.69)*reachPack,transfer)
                aim(mouth.x+.16,mouth.y-.388,mouth.z+.315,fire)
                aim(lipX,lipY,lipZ,turnHead)
                aim(.55+.064*sin(t*3),1.28+.086*breath,.61+.072*cos(2*t),handBack)
                if(menu){
                  const flick=pulse(idling,18.34,18.71,18.84,19.27)
                  aim(.51,1.04,.44,flick)
                  pitchW+=.76*flick
                }
                pitchW-=.22*fire+.24*transfer+.33*turnHead
                rollW+=.15*handBack
              }
            }
            if(menu&&rear&&s>0){
              const step=pulse(idling,19.39,19.75,20.17,20.52)
              const lift=pulse(idling,19.35,19.64,19.71,19.83)+.48*pulse(idling,20.16,20.29,20.31,20.54)
              walkX+=.076*step
              walkY+=.412*lift-.013*state.stamp
              walkZ+=.321*step
              pitchW-=.32*lift
              yawW+=.34*state.stamp*sin(22*(idling-19.81))
            }
            const pose=(a,b)=>a+(b-a)*stand
            solveLimb(n,name,rear,pose(freeX,walkX),pose(freeY,walkY)+(rear?1:1-stand)*touch,pose(freeZ,walkZ),rollW,pose(lock?lock.pitch*w*.5:tip,pitchW),yawW,hang)
        }
    }
    model.rotation.set(0,0,1.487*fall,'YXZ')
    model.position.y=(state.podium?.32:0)+.624*fall+.194*sin(PI*dead)
    if(state.cig?.visible){
      const cig=state.cig,q=state.propTime
      const inPaw=q<1.36?1-ease(q,1.13,1.36):menu?ease(q,4.29,4.55)*(1-state.toLip):0
      if(inPaw>0){
        n.SocketPalmR.updateWorldMatrix(true,false)
        n.SocketMouth.updateWorldMatrix(true,false)
        const matrix=r.contactMatrix??=new THREE.Matrix4();matrix.copy(n.SocketMouth.matrixWorld).invert().multiply(n.SocketPalmR.matrixWorld)
        const orient=r.contactRotation??=new THREE.Quaternion();orient.setFromEuler(axes.set(q<1.36?-.96+1.08*state.transfer:-.2,.26,0))
        gripTarget.set(0,0,-.092).applyQuaternion(orient).add(tmp.set(.06,-.043,.094)).applyMatrix4(matrix)
        cig.position.lerp(gripTarget,inPaw)
        cig.quaternion.slerp(orient.premultiply(rot.setFromRotationMatrix(matrix.extractRotation(matrix))).normalize(),inPaw)
      }
      // Solve the tip against the lighter after both IK chains have settled.
      const light=pulse(q,1.9,2.24,2.9,3.23)
      if(light>0&&state.fire){
        state.fire.updateWorldMatrix(true,false)
        n.SocketMouth.updateWorldMatrix(true,false)
        const flame=gripTarget.set(0,.264,0).applyMatrix4(state.fire.matrixWorld)
        n.SocketMouth.worldToLocal(flame)
        const len=THREE.MathUtils.clamp(flame.length()/.399,.84,1.36)
        cig.quaternion.slerp(rot.setFromUnitVectors(tmp.set(0,0,1),flame.normalize()),light)
        cig.scale.z+=(len-cig.scale.z)*light
        for(const {c} of state.extra)if(c.visible){
          c.rotation.x+=(cig.rotation.x-c.rotation.x)*light
          c.scale.z=cig.scale.z
        }
      }
      if(menu&&q>18){
        const origin=state.dropStart??=new THREE.Vector3()
        model.worldToLocal(cig.getWorldPosition(origin))
      }
    }
    simulateTail(model,r,state,delta,slot===0?ease(cast,.06,.78):0)
    fingers(model,state)
}

// A levitating cat leads with the shoulders. Hind paws hang behind and
// the last tail segments keep moving after a sudden stop.
function naturalCat(model,state,r){
    const {time:t=0,dt=.016,move=0,sprint=false,attack=1,combo=0,cast=1,slot=-1,
        hit=0,dead=0,air=0,menu=false}=state
    const n=r.joints,body=n.Body,head=n.Head
    const {flight:hop,rise:climb,tuck,land}=r.jump
    const delta=min(.08,dt),fall=ease(dead,0,.89),run=move*(1-fall)*(1-.69*hop)
    r.sprint=THREE.MathUtils.damp(r.sprint,sprint?1:0,11,delta)
    const strafe=r.strafe=THREE.MathUtils.damp(r.strafe??0,state.strafe||0,17,delta)
    const forward=r.forward=THREE.MathUtils.damp(r.forward??1,Number.isFinite(state.forward)?state.forward:1,17,delta)
    const slow=sin(2.12*t),breath=sin(3.14*t),mt=menu?t%8.31:0
    const lick=pulse(mt,3.03,3.59,4.416,4.993)
    const glance=pulse(mt,5.721,6.35,6.714,7.27)
    const prep=pulse(cast,0,.149,.169,.307)
    const release=pulse(cast,.124,.34,.55,.988)
    const q=slot===0?release:0,e=slot===1?release:0,surge=slot===2?release:0,ult=slot===3?release:0
    const hand=combo%3===2?0:combo%2?1:-1
    const wind=pulse(attack,0,.1,.126,.235)
    const snap=pulse(attack,.085,.28,.422,.953)*(1-max(release,prep))
    const drift=(.204+.155*r.sprint)*run
    const tilt=drift*strafe+.063*slow+.093*hit+.116*hand*snap-.173*lick
    const lean=drift*forward-.061*breath-.183*hit+.134*prep+.089*snap-.211*ult+.153*r.accel+.141*lick-.081*q-.114*surge-.121*climb+.091*land
    const yaw=.081*sin(2.3*t)-.294*hand*snap+.163*wind*hand-.171*run*strafe-.22*glance
    body.rotation.set(lean,yaw,tilt,'YXZ')
    body.position.set(.03*slow-.06*run*strafe,1.032+.094*slow+.054*run+.173*ult-.105*prep-.043*wind+.121*e,
        .081*snap-.074*q+.071*surge)
    body.scale.set(1+.013*breath,1+.026*breath+.055*ult-.059*prep-.098*hit,1-.018*breath+.032*surge)
    head.rotation.set(-.043-.67*lean+.041*breath+.138*lick+.031*lick*sin(22*t)-.078*ult,
        -.694*yaw-.126*r.turnLag+.217*glance-.127*lick,-.466*tilt+.171*glance+.183*lick+.029*sin(3.747*t),'YXZ')
    for(const [s,k] of sides){
        const flick=pulse((t+4.92+.674*s)%4.92,1.78,1.898,1.925,2.046)
        n['Ear'+k].rotation.set(-.133*run-.171*hit-.176*surge-.227*climb+.184*land+.104*ult-.232*flick,
            .089*sin(3.03*t+s),s*(.033*breath-.267*flick-.19*hit-.092*ult))
        const swipe=hand===s?snap:0,other=hand===s?0:snap
        const reach=swipe+.791*q+.436*e+.89*ult+.984*surge
        const rub=s<0?lick:0, swing=sin(4.4*t+s)*run
        n['CatArm'+k].rotation.set(.126+drift*.31-.987*reach-.537*ult+.312*other+.263*wind
                -.89*rub+.136*swing+.2*prep-.21*hop,
            s*(-.249*reach+.413*e+.086*ult-.446*rub-.241*surge),
            s*(.069+.081*slow+.252*e+.344*ult+.258*surge+.117*hit+.225*hop),'YXZ')
        n['CatWrist'+k].rotation.set(-.19+.919*reach+.179*ult+.073*sin(t*4.3+s)+.201*rub*sin(15*t)+.17*prep,
            s*(-.166*swipe+.08*e-.618*rub),s*(.216*swipe+.233*ult+.082*breath))
        const fold=(menu?1-pulse(mt,2.25,2.94,5.28,6):.86)*(1-run)*(1-max(release,prep,snap,wind,hop,hit,dead))
        const arm=n['CatArm'+k].rotation,wrist=n['CatWrist'+k].rotation
        arm.x+=(-.49-arm.x)*fold
        arm.z+=(-.22*s-arm.z)*fold
        wrist.y+=(-1.13*s-wrist.y)*fold
        wrist.x+=(-.13+.21*s-wrist.x)*fold
        n['CatLeg'+k].rotation.set(.154*breath+.32*drift+.083*swing+.294*surge+.21*ult,
            s*(.069+.118*e),s*(.083+.045*slow+.188*hop)+.211*strafe*run)
        n['CatBoot'+k].rotation.x=.173*sin(2.58*t+s)+.335*run+.454*surge
    }
    for(let i=0;i<7;i++){
        const joint=n['CatTail'+i],lag=.584*i
        joint.rotation.set(i? .052*sin(3.9*t-lag):-.69*lean+.092*slow+.163*ult,
            i?.091*sin(2.943*t-lag)+.079*run*sin(4.671*t-lag):-.466*yaw+.204*strafe*run-.307*r.turnLag,
            .037*sin(2.89*t-lag)+.023*run*sin(5.368*t-lag)+.072*ult)
    }
    model.rotation.set(-1.457*fall,0,.413*fall,'YXZ')
    model.position.y=.627*fall+.213*sin(PI*dead)
}

// The grimoire carries both versions of the rider. The outer pages are bound
// at the spine, and their bend increases smoothly towards the fore-edge.
function flyBook(n,state,rig) {
    const {time:t,move,wave=0,air,hit,attack,cast,slot,sprint,dead,menu}=state
    const {Tome:book,Body:rider}=n
    const {flight:hop,rise:climb,tuck,land}=rig.jump
    const speed=move*(sprint?1.42:1)
    const castWave=pulse(cast,.03,.29,.49,.995)
    const ult=slot===3?castWave:0
    const ward=slot===2&&!state.human?pulse(cast,0,.22,.63,1):0
    const shot=pulse(attack,.05,.25,.41,.93)
    const drift=sin(t*2.16)
    const pitch=.119*speed*(state.forward||0)-.074*shot-.094*ult-.079*ward-.217*climb+.112*land-.181*rig.accel
    const bank=(state.strafe||0)*speed*.144+.193*rig.turnLag
    const wind=.47+.39*speed+1.18*castWave+.38*shot+.745*hop
    const bob=.069*drift+.011*sin(t*4.26+.58)+.059*rig.accel
    const sway=.024*sin(t*1.32+.6)
    book.position.set(.034*sin(t*1.37),.577+bob+.058*move+.132*ult-.049*hit+.061*ward-.094*land,0)
    book.rotation.set(.018*sin(2.42*t)+pitch-(menu?.064:0),.035*sin(t*1.83),sway+bank-.053*hit,'YXZ')
    // Counterbalance around the seated hips, keeping the hind paws planted.
    const natural=!!n.CatArmL
    rider.position.y=(natural?.824:.687)+.015*drift+.021*shot+.036*castWave-.018*hit+.059*tuck-.031*land
    rider.position.x*=.72
    const look=state.local&&!state.human&&!dead?Math.max(pulse(t%7.6,1,1.67,2.75,3.42)*(1-speed*.5)*(attack>.94?1:0),ward):0
    rig.look=THREE.MathUtils.damp(rig.look||0,look,9,state.dt)
    state.cute=Math.max((menu?pulse(t%6,1,1.34,2.6,3.1):rig.look),ward)
    rider.rotation.y-=rig.look*2.54+ult*PI*.24+shot*.14
    n.Head.rotation.z+=rig.look*.29+ward*.19
    n.Head.rotation.y-=rig.look*.13
    const reveal=slot===0&&!state.human?castWave:0
    const literature=slot===1&&!state.human?castWave:0
    rider.position.y+=.14*reveal+.16*literature
    book.rotation.x+=.26*reveal+.13*literature
    if(natural){
        for(const [s,k] of sides){
          n['CatArm'+k].rotation.z+=s*(.73*reveal+.42*literature+.26*ward)
          n['CatArm'+k].rotation.x-=.67*ward+.33*literature
        }
    }
    book.rotation.z+=.28*ward*sin(cast*PI*2)+.17*shot
    book.rotation.x+=.42*ult-.17*castWave
    rider.position.y+=.24*ult+.1*rig.look
    rider.rotation.x-=pitch*.69
    rider.rotation.z-=bank*.69
    if(natural){
        for(let [s,k] of sides){
            n['CatLeg'+k].rotation.x*=.4
            n['CatLeg'+k].rotation.z*=.37
            n['CatBoot'+k].rotation.x*=.38
        }
        n.CatTail0.rotation.x+=.22
    }
    for(const [s,k] of sides){
        const flutter=.021+.017*sin(4.3*t+1.3*s)+.014*sin(6.48*t+s)+.047*abs(rig.accel)+.009*speed*sin(17.73*t+s)
        const flap=menu?.088*pulse((t+(s>0?1.2:4.24))%6.74,.1,.64,.7,1.61):0
        n['Folio'+k].rotation.z=s*(.013+wind*flutter*.54+flap*.29)
        n['Leaf'+k].rotation.z=s*(.026+wind*flutter+.33*castWave+.52*ult+.29*ward-.07*climb+flap)
        const marker=n['Marker'+k]
        marker.rotation.set(.175*sin(t*3.44+s)+speed*.81*(state.forward||0)+.24*castWave-.389*climb+.151*land,
            .096*sin(t*5+s),.131*sin(t*3.06-s)+bank*2.5)
    }
}
