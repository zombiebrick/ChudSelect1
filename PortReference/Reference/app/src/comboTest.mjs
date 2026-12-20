import {Battle} from './combat.js'
import assert from 'node:assert/strict'
function setup(){
 const events=[],g=new Battle('duel','rat','burger',e=>events.push(e)),[a,b]=g.state.units
 a.x=b.x=6;a.z=4;b.z=2;a.invincible=b.invincible=0
 const tick=n=>{while(n--)g.step(1/60,{fx:0,fz:-1},{})}
 return {a,b,events,g,tick,cast:()=>g.cast(a,0,{},0,-1),bite:()=>g.attack(a,0,-1)}
}
for(let count=0;count<=3;count++){
 const {a,b,g,events,tick,cast,bite}=setup()
 for(let i=0;i<count;i++){
  cast();cast()
  assert.equal(a.whips,2-i);assert.equal(b.cheeseBy[a.id].count,i+1)
  assert.equal(b.cheeseBy[a.id].time,4)
  tick(15)
 }
 bite()
 const e=events.findLast(e=>e.type==='hit'&&e.skill==='attack')
 assert.equal(e.cheese||0,count);assert.equal(e.impact,count===3)
 assert.equal(e.amount,Math.round(.74*(76+[0,45,125,300][count])))
 assert(!b.cheeseBy?.[a.id])
 if(count===3){
  assert(Math.abs(a.restock-3.25)<.001);tick(194);assert.equal(a.whips,0);tick(1);assert.equal(a.whips,3)
 }
}
{
 const {a,b,cast,tick}=setup()
 cast();tick(240);assert(!b.cheeseBy);tick(60);assert.equal(a.whips,3)
}
{
 const {a,b,g,events,cast,bite}=setup()
 cast();b.cheeseBy={32:b.cheeseBy[a.id]};bite();assert.equal(b.cheeseBy[32].count,1)
 assert(!events.at(-1).cheese)
}
console.log('Cheese tiers, lockout, expiry, ownership and refund passed')
