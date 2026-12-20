// Two weighted joints per digit. Grip/Cradle/Pinch define contact surfaces;
// this layer moves the free fingers and staggers the approach and release.
const rigs=new WeakMap()
function rig(model){
 const joints=[]
 for(const side of ['L','R'])for(let i=0;i<4;i++){
  const name='Digit'+side+i,base=model.getObjectByName(name),tip=model.getObjectByName(name+'End')
  if(base&&tip)joints.push({base,tip,right:side==='R',i,n:side==='R'?i:3-i})
 }
 rigs.set(model,joints)
 return joints
}
function ease(x){
 const a=Math.min(1,Math.max(0,x))
 return a*a*(3-2*a)
}
function pulse(t,start,peak,end){
 return ease((t-start)/(peak-start))*ease((end-t)/(end-peak))
}
export function fingers(model,state){
 const t=state.time||0,dt=Math.min(.08,state.dt||1/60),q=state.propTime??8
 const relax=(state.sprint||state.nic||state.duck||state.dig||state.plunge)?0:1
 const fade=1-Math.exp(-dt*(state.drag?54:24))
 for(const {base,tip,right,i,n} of rigs.get(model)||rig(model)){
  const side=right?1:-1,d=i-1.5,outer=n===0||n===3
  const grip=right?Math.min(1,state.lightGrip||0):state.hold||0
  const loose=1-grip,phase=t*2.65+side*.86-.44*n
  const flex=pulse((t+side*.8-.064*n+6.2)%6.2,1,1.41,2.26)
  const sway=Math.sin(phase)+.35*Math.sin(phase*1.84)
  let curl=relax*(.14+.036*n+.067*sway+.31*flex)*loose
  let roll=relax*(.12+.026*n+.08*sway+.28*flex)*loose
  let spread=relax*d*(.021+.026*Math.sin(phase+.8)-.053*flex)*loose
  if(right){
   const flick=pulse(q,1.89,2.11,2.25)-.55*pulse(q,2.11,2.25,2.43)
   if(n===0){curl-=.43*flick;roll+=.47*flick;spread+=.12*flick}
   const paper=Math.max(0,grip-(state.strike||0))
   if(outer){
    const flexion=paper*(.18+.13*Math.sin(phase*1.7)+.115*(state.inhale||0))
    curl+=flexion;roll+=.95*flexion;spread+=.034*d*paper
   }else{
    curl+=.022*paper*sway
    roll+=.045*paper*Math.cos(phase)
   }
   const reach=pulse(q,.24+.035*n,.5+.026*n,.76)+pulse(q,1.34+.026*n,1.58+.025*n,1.87)
   const release=pulse(q,3+.04*n,3.34+.04*n,3.88+.04*n)+(state.menu?pulse(q,18.56+.027*n,18.77+.02*n,19.29+.03*n):0)
   curl-=.26*reach+.29*release;roll-=.19*reach+.21*release;spread+=.054*d*(reach+release)
  }else{
   const open=pulse(q,.19,.37,.59)-.68*pulse(q,1.2,1.34,1.51)
   if(n===0){curl+=.24*open;roll+=.32*open;spread+=.075*open}
   const settle=pulse(q,.29+.049*n,.53+.042*n,.77+.042*n)
   const release=pulse(q,1.38+.048*n,1.69+.048*n,2.08+.048*n)
   curl+=.105*settle-.275*release;roll+=.105*settle-.195*release;spread+=.045*d*release
  }
  base.rotation.x+=(-curl-base.rotation.x)*fade
  base.rotation.y+=(spread-base.rotation.y)*fade
  tip.rotation.x+=(-roll-tip.rotation.x)*fade
 }
}
