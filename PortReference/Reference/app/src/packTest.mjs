import {Battle} from './combat.js'
import assert from 'node:assert/strict'
const events=[],g=new Battle('sandbox','rat','burger',e=>events.push(e)),u=g.state.units[0]
const tick=(n,i={})=>{while(n--)g.stepHero(u,1/60,{fx:0,fz:-1,...i})}
function light(hit=true){
 g.cast(u,2,{stack:10},0,-1)
 assert(u.drag&&u.batch===1)
 if(hit)tick(78,{stack:8})
 tick(1,{cast:2})
 assert(!u.drag)
}
u.hp=600
light(false);assert.equal(u.pack,20);assert.equal(u.hp,600)
light();assert.equal(u.pack,19);assert.equal(u.meter,20);assert(u.hp>730)
tick(70);g.cast(u,3,{},0,-1);assert(u.channel);tick(120)
assert.equal(u.nic,10);g.cast(u,2,{},0,-1);assert(!u.drag);tick(601)
assert.equal(u.pack,19);assert.equal(u.meter,20)
for(let j=2;j<=40;j++){
 light();assert.equal(u.pack,20-j%20)
 assert.equal(u.lungs,Math.floor(j/20))
 assert.equal(u.meter,j%5*20)
 if(j%5===0){
  assert.equal(u.nic,5);g.cast(u,2,{},0,-1);assert(!u.drag);tick(301)
 }else tick(62)
}
g.clearHero(u);assert.equal(u.lungs,2)
tick(544,{sprint:true,dx:1})
assert(u.cough&&!u.sprinting);tick(61);assert(!u.cough);assert.equal(u.breath,1)
assert.equal(events.filter(e=>e.type==='cough').length,1)
console.log('40 lights, 2 packs, 8 frenzies, heal, R, persistence, stamina and cough passed')
