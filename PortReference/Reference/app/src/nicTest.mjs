import {Battle} from './combat.js'
import assert from 'node:assert/strict'
for(const timing of [0,21,71,79,86,102,-1]){
 const ev=[],g=new Battle('duel','rat','kaiser',e=>ev.push(e)),[a,b]=g.state.units
 a.x=b.x=12;a.z=5;b.z=2;a.invincible=b.invincible=0
 function run(n,i={}){for(let k=0;k<n;k++)g.step(1/60,{fx:0,fz:-1,...i},{})}
 run(1,{cast:2});assert(a.drag)
 if(timing<0)a.stun=.6
 run(timing?timing-1:108,{dx:1});if(timing>1)assert(a.x>12);a.x=12
 if(timing)run(1,{cast:2})
 if(timing===79||timing===71||timing===86){
  assert.equal(a.nicotine,timing===79?7:6)
  run(1,{attack:true});assert.equal(b.plagueStacks,2)
  run(1,{cast:0});assert(b.burn>0);assert.equal(b.cheeseBy[a.id].count,1);assert.equal(a.whips,2)
  run(45);assert(a.nicotine)
 }else assert(!a.nicotine&&a.cd[2]<=7)
}
const g=new Battle('duel','rat','burger'),[u,t]=g.state.units
u.x=t.x=12;u.z=22;t.z=-16;u.hp=540;u.invincible=t.invincible=0
function go(n,i={}){while(n--)g.step(1/60,{fx:0,fz:-1,...i},{})}
go(1,{cast:3});go(119,{dx:1});assert(!u.nic&&u.x===12);go(1);assert.equal(u.nic,10)
go(1,{cast:1});go(27);assert(u.dig);go(12);assert(!u.dig&&t.air&&u.jump>0);assert(Math.abs(u.z-t.z-1.25-t.r)<.05);go(32);assert(t.plague)
console.log('QTE, interruption, poison, burn, channel, hyperburrow and poison OK')
for(const offset of [0,1.88,2.75]){
 const game=new Battle('duel','rat','burger'),[a,b]=game.state.units
 Object.assign(a,{x:0,z:10,dig:.2,hyper:1,nic:6,ex:0,ez:-1,invincible:.2})
 Object.assign(b,{x:offset,z:4,y:0,invincible:0})
 const near={...b,id:32,z:7}
 game.state.units.push(near)
 game.stepHero(a,.05,{fx:0,fz:-1})
 const R=1.25+b.r
 if(offset>R){assert(a.dig);assert.equal(a.z,2)}
 else{assert(a.jump&&near.air&&b.air);assert(Math.abs(a.z-7-Math.sqrt(R*R-offset*offset))<.001)}
}
{
 const game=new Battle('duel','rat','burger'),a=game.state.units[0]
 game.cast(a,2,{stack:1},0,-1)
 game.stepHero(a,.016,{stack:4});assert.equal(a.batch,1);assert.equal(a.window,.19)
 for(let k=0;k<45;k++)game.stepHero(a,1/60,{stack:2})
 game.stepHero(a,.016,{stack:8});assert.equal(a.batch,1)
}
console.log('First contact, near miss, area knock-up and single light OK')
