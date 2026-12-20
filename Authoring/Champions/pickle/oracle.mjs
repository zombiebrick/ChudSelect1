import {Battle} from '../../../PortReference/Reference/app/src/combat.js'
for (const cast of [-1,0,1,2,3,4,5,6,7]) {
 const b=new Battle('duel','pickle','rat')
 const [u,v]=b.state.units
 b.state.units=[u,v]
 Object.assign(u,{x:0,z:0,yaw:0,invincible:0})
 Object.assign(v,{x:0,z:cast===0?18:cast===1?7:cast===6?10:3,r:.8,hp:5000,invincible:0})
 if(cast===3) u.rage=100
 if(cast>=4) Object.assign(u,{broc:16,florets:6,brocShield:650,r:1.99,range:7})
 let hp=v.hp, result=[]
 for(let tick=1;tick<=115;tick++){
   b.state.time+=1/60
   b.status(v,1/60)
   b.stepHero(u,1/60,{fz:1,cast:tick===1?cast%4:-1,attack:cast===-1,dx:0,dz:0})
   b.state.shots=b.state.shots.filter(p=>b.stepShot(p,1/60))
   if(v.hp!==hp) result.push(tick+'-'+(hp-v.hp))
   hp=v.hp
 }
 console.log(cast,result.join(','),u.z.toFixed(3),v.z.toFixed(3),u.florets)
}
