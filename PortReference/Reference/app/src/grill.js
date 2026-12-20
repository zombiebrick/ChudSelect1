import * as THREE from 'three';

// Blender-authored pivots are in their local bind frames. Every pose below
// is computed anew, including animated scale, so repeated attacks never drift.
const rigs = new WeakMap();
const {sin,cos,PI,atan2,acos,hypot,max,min}=Math;
const clamp = THREE.MathUtils.clamp;
const ease=(x,a,b)=>THREE.MathUtils.smoothstep(x,a,b);
const pulse=(x,a,b,c,d)=>ease(x,a,b)*(1-ease(x,c,d));
const bellTemplate=new THREE.Group()
const gold=new THREE.MeshStandardMaterial({color:0xe2ab58,metalness:.67,roughness:.27,emissive:0x432008})
const ice=new THREE.MeshStandardMaterial({color:0x9ddaff,emissive:0x4974dd,flatShading:true})
const rim=new THREE.Mesh(new THREE.LatheGeometry([[.018,-.045],[.095,-.078],[.125,-.143],[.143,-.24],[.192,-.284],[.186,-.305],[.155,-.288],[.103,-.2],[.02,-.108]].map(v=>new THREE.Vector2(...v)),20),gold)
const gem=new THREE.Mesh(new THREE.OctahedronGeometry(.094),ice);gem.position.y=.073
const clapper=new THREE.Mesh(new THREE.SphereGeometry(.047,12,8),ice);clapper.position.y=-.316
bellTemplate.add(gem,rim,clapper)
const getRig = model => {
    let r=rigs.get(model);
    if(r) return r;
    r={phase:0, pace:0, beam:0, forward:1, strafe:0, bones:{}};
    model.traverse(p=>{if(p.isMesh)r.bones[p.name]=p;});
    if(r.bones.Head){r.bell=bellTemplate.clone();r.bones.Fist1.add(r.bell)}
    rigs.set(model,r);
    return r;
};

// Two-link IK keeps soles level through contact and lets the toes roll as
// each heel lifts. The 55 mm offsets are the bent-knee rest pose in Blender.
const thigh=hypot(.39405,.055), shin=hypot(.27895,.055);
const bind1=atan2(.055,.39405), bind2=atan2(-.055,.27895);
function plant(n,s,hipY,x,z,lift,pitch,splay) {
    const hip=n['Hip'+s],knee=n['Knee'+s],shoe=n['Foot'+s];
    const [l1,l2,y0]=n.Head?[.555,.526,.137]:[.407,.359,.109];
    const thigh=hypot(l1,.055),shin=hypot(l2,.055),bind1=atan2(.055,l1),bind2=atan2(-.055,l2);
    const height=hipY-y0-lift, side=x+s*splay*height, down=hypot(height,side);
    const d=clamp(hypot(down,z),.07,thigh+shin-.00001);
    const roll=atan2(side,height);
    const theta=atan2(z,down), a=acos(clamp((thigh*thigh+d*d-shin*shin)/(2*d*thigh),-1,1));
    const b=acos(clamp((shin*shin+d*d-thigh*thigh)/(2*d*shin),-1,1));
    hip.position.y=hipY;
    hip.rotation.set(bind1-theta-a,0,roll,'ZXY');
    knee.rotation.x=bind2-theta+b-hip.rotation.x;
    shoe.rotation.set(pitch-knee.rotation.x-hip.rotation.x,0,-roll,'XYZ');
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

export function animate(model,state){
    const {time:t=0,dt=.016,move=0,sprint=false,attack=1,combo=0,cast=1,slot=-1,hit=0,dead=0,air=0,hero,menu=false,ult=false}=state;
    const rig=getRig(model),n=rig.bones,body=n.Body;
    if(!body)return;
    const burger=!!n.Head;
    const d=min(.08,dt);
    rig.pace=THREE.MathUtils.damp(rig.pace,sprint?1:0,11,d);
    rig.beam=THREE.MathUtils.damp(rig.beam,ult?1:0,13,d);
    const {flight:hop,rise:climb,tuck,land}=jumpPose(rig,air,d);
    const run=move*(1-dead)*(1-.86*hop),haste=run*rig.pace,beam=rig.beam;
    const strafing=-(state.strafe||0), forward=Number.isFinite(state.forward)?state.forward:1;
    rig.forward=THREE.MathUtils.damp(rig.forward,forward,19,d);
    rig.strafe=THREE.MathUtils.damp(rig.strafe,strafing,19,d);
    const forwardStep=clamp(rig.forward,-1,1),sideStep=clamp(rig.strafe,-1,1);
    const phase=state.gait?.phase??(rig.phase+=d*(14.5+haste*4.4)*(.42+.58*run));
    const step=sin(phase),bounce=step*step;
    const breath=sin(t*(burger?4.3:3.1));
    const sway=sin(t*2.1+.4);

    const jab=pulse(attack,.085,.295,.422,1), backswing=pulse(attack,0,.09,.115,.24);
    const hand=combo%2===0?1:-1;
    const recoil=pulse(attack,0,.18,.219,.86);
    const castWind=pulse(cast,0,.127,.17,.32);
    const castRelease=pulse(cast,.123,.328,.51,1);
    const q=slot===0?castRelease:0, e=slot===1?castRelease:0;
    // Slam starts with a two-arm lift and compresses into the impact.
    // Rapid Bloom braces both shoulders and alternates sharp bursts of recoil.
    const special=slot===2?1:0, supercast=slot===3?castRelease:0;
    const windUp=burger?special*pulse(cast,0,.125,.158,.318):0;
    const smash=burger?special*pulse(cast,.15,.294,.41,.9):0;
    const bloom=burger?0:special*pulse(cast,0,.099,.788,1);
    const volley=bloom*max(0,sin(10*PI*cast));
    const fury=burger?beam:0,laser=burger?0:beam;
    // Idle champions bob on their guard and briefly pose on the selection screen.
    const mt=menu?t%7.9:0;
    const taunt=pulse(mt,4.2,4.72,5.1,5.59);
    const cock=pulse(mt,3.86,4.2,4.26,4.51);
    const excitement=(1-run)*(menu?.035:.023);
    const stride=run*(.323+.048*haste)*(1-.45*hop)*(1-.39*smash);
    const crouch=.27*(state.duck||0)+.05*castWind+.051*cock+.058*hit+.168*smash+.037*bloom+.035*backswing+.139*land;
    const dance=burger?beam:0;
    const slide=.69*sin(t*6.2)-.78*sideStep*run;
    const legY=(burger?1.218:.875)-run*(.047+.056*bounce)-crouch-.024*dead-.062*dance-(state.load||0);
    const lift=(1-dance)*run*(.024-.066*cos(2*phase-.4))+breath*.015+.031*tuck-.054*dance;
    const lean=run*(.094+.074*haste)*forwardStep;
    const reload=state.reload??1;
    const grab=pulse(reload,0,.321,.408,.743);
    const reset=pulse(reload,.52,.706,.842,1);
    const wind=pulse(cast,0,.178,.247,.416),throwing=pulse(cast,.229,.384,.46,.99);
    const grip=slot===0?throwing:0;
    const action=max(recoil,throwing);
    body.position.set(.02*sway+.033*run*cos(phase)+.062*sideStep*run+.047*slide*dance,
       (burger?1.218:1.48)+lift-crouch,.06*run*forwardStep-.031*recoil);
    body.rotation.set(.36*(state.duck||0)+lean-.139*hit-.052*recoil+.046*tuck-.113*climb+.072*land+.061*throwing-.159*dance,
        .038*sway+.133*step*run+.105*recoil-.241*throwing+.119*wind+.197*slide*dance+.129*grab,
        .021*sway+.044*run*cos(phase+.471)+.067*hit-.115*sideStep*run+.17*slide*dance,'YXZ');
    body.scale.set(1,1+.009*breath-.045*land,1);
    if(burger){
       n.Head.rotation.set(-body.rotation.x*.625+.033*breath,-body.rotation.y*.57+.05*sin(t*1.6),-.68*body.rotation.z);
       n.Hair.rotation.x=-.06*run+.034*sin(t*4);
       n.Hoodie.visible=n.Hair.visible=!ult;
       n.Coat.visible=n.Hat.visible=!!ult;
       rig.bell.visible=slot===2&&cast<1
       rig.bell.position.set(.08,-.05,.12)
       rig.bell.rotation.z=.72*sin(cast*21)
       rig.bell.scale.setScalar(1.26*pulse(cast,0,.11,.81,1))
       n.Hat.rotation.z=.099+.098*slide;
       n.Treat.visible=slot===0&&cast>.012&&cast<.37;
    }else{
       n.Crest.rotation.set(-.066*run+.077*hit+.117*grab+.043*land, .053*sin(3*t),.063*step*run-.137*grab);
       n.Crest.scale.y=1+.016*breath+.084*supercast-.047*castWind-.062*grab;
       n.ReloadBud.visible=reload>.286&&reload<.787;
       n.FloretCaster.scale.setScalar(1-.068*recoil-.046*volley+.18*reset);
    }
    for(const s of [-1,1]){
        const swing=s*step,heel=s*cos(phase);
        const stridePos=heel>0?swing:Math.tanh(swing*2.07)*1.033;
        const outside=ease(Math.abs(swing),.19,.91);
        const lifted=heel>0?.096+(.138+.033*haste)*heel:.096*outside;
        const lateral=sideStep*.49*stridePos*stride;
        const side=lateral*s>0?lateral:s*max(lateral*s,-.057);
        n['Hip'+s].position.x=s*((burger?.153:.198+(state.hipSpread||0))+.066*Math.abs(sideStep)*run);
        const tipping=max(0,s*cos(t*7.25))*dance;
    const lock=state.gait?.legs[s]
    if(lock){
       const w=state.gait.weight,h=n['Hip'+s]
       const lat=(lock.px-h.position.x+lock.x)*w,z=lock.z*w
       const reach=n.Head?1.084:n.Helm?.864:.771
       const floor=n.Head?.137:n.Helm?.174:.109
       const lift=lock.lift*w*(1+(state.stomp||0))
       const y=Math.min(legY,floor+lift+Math.sqrt(Math.max(.06,reach*reach-lat*lat-z*z)))
       plant(n,s,y,lat,z,lift,lock.pitch*w,0)
    }else plant(n,s,legY,side*(1-dance)+dance*(.093*s-.126*sideStep),forwardStep*stridePos*stride*(1-dance)+.021*s*(1-run)+hop*.192*s+.061*tuck-.269*s*slide*dance,
            run*lifted*(1-dance)+(.115+.063*s)*hop+.124*tuck+.074*tipping,
            run*max(0,heel)*(.583*max(0,-swing)-.31*max(0,swing))*forwardStep*(1-dance)+(.228-.211*s)*hop+.142*climb+.36*tipping,
             .032+.12*hop+.061*Math.abs(sideStep)*run);
        const arm=n['Arm'+s],elbow=n['Glove'+s],fist=n['Fist'+s];
        const pump=swing*run*(1-action)*(.27+.73*forwardStep);
        const guard=.027*breath+.018*s*sway;
        if(burger){
            n['ArmCloth'+s].visible=n['Sleeve'+s].visible=!ult;
            n['CoatArm'+s].visible=n['CoatSleeve'+s].visible=!!ult;
            if(s===-1){
                arm.rotation.set(-.17-.256*recoil-.341*q+guard+.098*pump+.169*grab,-.075,-.059-.174*hop);
                elbow.rotation.set(.215+.201*recoil-.132*run-.513*grab+.304*reset,.075,.032);
                fist.rotation.set(.11*grab-.2*reset,0,.026*breath);
                n.Vintage.rotation.x=.158*Number(menu)-.086*recoil+.238*run;
            }else{
                // Bring the griddled patty up over the shoulder, then release.
                const toss=slot===0?1:0;
                arm.rotation.set(.712*pump+guard+.415*wind*toss-1.528*grip-.39*e-1.15*smash-.37*taunt+.207*slide*dance,
                    -.247*grip-.141*wind,.031+.181*hop+.694*wind*toss+.42*e+.498*smash+.294*dance+.063*run+.264*taunt);
                elbow.rotation.set(-.107-.45*run-1.827*wind*toss-.493*grip-.91*e-.55*smash-.521*dance-.518*taunt,0,.04);
                fist.rotation.set(.521*wind+.422*throwing,0,-.217*grip);
            }
        }else if(s===-1){
            const kick=max(recoil,q,.55*volley);
            arm.rotation.set(-.139-.201*kick+guard+.113*pump+.087*grab,-.06,.054-.061*hop);
            elbow.rotation.set(.183+.061*kick-.06*run-.461*reset,.064+.355*reset,.023);
            fist.rotation.set(-.093*kick,0,.023*breath);
            n.FloretCaster.rotation.x=.11*Number(menu)-.089*kick;
        }else{
            // Elbow arcs out, hand rises into the crown, then returns to the
            // growing branch with a detached floret for the next volley.
            arm.rotation.set((.691*pump-.21-.77*e-.538*bloom+.232*volley+.227*hop)*(1-grab)-.641*reset,
                -.159*e-.333*reset,.052+.271*supercast+.276*hop+.336*e+1.646*grab-.566*reset);
            elbow.rotation.set(-.187*pump+.013+.643*e-.279*taunt+.44*bloom-.286*volley-1.184*grab+.511*reset,
                -.349*grab-.568*reset,-.378*grab-.376*reset);
            fist.rotation.set(-.127*q+.096*run-.427*grab,-.347*reset,.143+.126*e);
        }
    }
    if(burger&&n.Treat.visible){
        n.Meal.getWorldPosition(n.Treat.position);
        body.worldToLocal(n.Treat.position);
        n.Treat.position.y+=.064;
    }
    const fall=ease(dead,.017,.893);
    model.rotation.set(-1.43*fall,0,-.294*fall);
    model.position.y=(burger?.43:.936)*fall+.394*sin(PI*dead);
}
