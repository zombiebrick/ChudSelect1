import {Battle} from '../../../PortReference/Reference/app/src/combat.js'
for(const [cast,d,ticks,attack] of [[-1,5,60,true],[0,5,45,false],[1,6,45,false],[2,5,60,false],[2,5,14,true],[3,5,61,true],[2,5,86,true]]){
 const g=new Battle('duel','burger','burger',()=>{}), [a,b]=g.state.units
 a.x=b.x=6;a.z=4;b.z=4-d;a.invincible=b.invincible=0
 b.hp=b.maxHp=10000
 const changes=[]
 for(let i=1;i<=ticks;i++){
  const hp=b.hp
  g.step(1/60,{fx:0,fz:-1,cast:i===1?cast:i===27&&ticks===86?3:-1,attack},{})
  if(hp!==b.hp) changes.push(i+'='+Math.round(hp-b.hp))
 }
 console.log(changes.join(','))
}
for (let slot=0;slot<4;slot++){
 const g=new Battle('duel','burger','burger',()=>{}),[a]=g.state.units
 g.step(1/60,{cast:slot},{})
 let ticks=0, buff=0
 while(a.cd[slot]>0 && ticks<1500){
  if(a.fury || a.glider) buff++
  g.step(1/60,{},{}); ticks++
 }
 console.log(ticks+' '+buff)
}
