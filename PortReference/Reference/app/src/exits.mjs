import {Battle} from './combat.js'
import assert from 'node:assert/strict'
for (const method of ['land','jump','quiet','wait','escape','smoke']){
 const events=[],g=new Battle('duel','rat','burger',e=>events.push(e)),[a,b]=g.state.units
 a.z=4;a.x=b.x=9;b.z=method==='land'?0:-3.5;a.invincible=b.invincible=0
 const tick=(n,input={})=>{while(n--)g.step(1/60,{fx:0,fz:-1,...input},{})}
 if(method==='escape'){a.hp=500;g.cast(a,3,{},0,-1);tick(120);assert(a.nic&&a.hp>750);continue}
 if(method==='smoke'){
  g.cast(a,2,{},0,-1);assert.equal(a.cd[2],12);tick(78);tick(1,{cast:2});tick(42);assert(a.nicotine&&!("fog" in a)&&!("hidden" in a));continue

 }
 g.cast(a,1,{},0,-1);tick(13);assert(a.y>2);tick(14)
 if(method==='land'){assert(!a.dig&&b.buried>.9&&b.stun>.9);tick(61);assert(!b.stun&&!b.buried)}
 else {assert(a.dig);tick(1,method==='jump'?{jump:true}:method==='quiet'?{cast:1}:{})
 if(method==='wait')tick(119)
 assert(!a.dig)
 if(method==='quiet')assert(!b.baited&&b.hp===b.maxHp)
 else assert(b.air&&b.baited)}
 assert.equal(events.some(e=>e.impact),method!=='quiet')
 console.log(method,'OK')
}
