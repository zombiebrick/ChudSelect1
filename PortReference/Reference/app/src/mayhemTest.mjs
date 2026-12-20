import {Battle,KITS,AUGMENTS} from './combat.js'
import assert from 'node:assert/strict'
import {items} from './mayhem.js'
const b=new Battle('siege','rat','burger',()=>{},['rat','burger','crab','kaiser'])
let s=b.state,[u,t,a,c]=s.units
const cast=k=>b.cast(u,k,{},0,-1)
const tick=n=>{for(let j=0;j<n;j++)b.step(1/60,{},[{}, {},{},{}])}
assert.equal(u.team,a.team)
assert.equal(c.team,t.team)
for(let i=0;i<4;i++){
 assert(!b.buy(i,9))
 assert(b.buy(i,0))
 assert(!b.buy(i,0))
}
u.z=2;u.x=t.x=0;t.z=0
tick(1);assert(u.out)
u.gold=3000;assert(!b.buy(0,3))
u.hp=350;cast(3);assert(!u.channel)
u.level=6;u.z=6;t.z=10;cast(1);tick(27);assert.equal(u.dig,2);t.z=0
tick(119);assert(u.dig>0&&t.hp===t.maxHp)
tick(1);assert(!u.dig&&t.hp<t.maxHp&&t.air&&t.baited)
let pre=t.hp;cast(0);assert.equal(u.whips,2);assert(pre-t.hp>0&&pre-t.hp<150);assert.equal(t.cheeseBy[u.id].count,1)
tick(15);cast(0);assert.equal(u.whips,1);tick(15);cast(0);assert.equal(u.whips,0);assert.equal(t.cheeseBy[u.id].count,3)
tick(21);cast(2);tick(78);b.step(1/60,{cast:2},[{}, {},{},{}]);tick(42);assert(u.nicotine)
cast(3);tick(120);assert(u.hp>750&&u.nic)
tick(540);assert.equal(u.whips,3)
u.z=104;assert(!b.buy(0,1))
u.invincible=0;b.hit(t,u,1e6,'attack');assert(u.dead&&u.respawn>=13);assert(b.buy(0,1));tick(1200);assert(!u.dead&&!u.out&&u.z===104)
console.log('Rat, shop, teams, respawn passed')
for(let i=0;i<AUGMENTS.length;i++){
 const g=new Battle('siege','rat','burger'),[u,v]=g.state.units
 u.choices=[i];assert(g.choose(0,i));u.gold=9999;assert(g.buy(0,i%items.length))
 for(let j=0;j<3;j++)g.hit(u,v,70,'attack')
 assert(Number.isFinite(v.hp)&&v.hp<v.maxHp)
}
console.log('all augments & items passed')
for(let hero of Object.keys(KITS)){
 let game=new Battle('siege',hero,'rat')
 for(let i=0;i<60*320&&game.state.winner==null;i++)game.step(1/60,null,null)
 const s=game.state
 assert(s.units.every(v=>[v.hp,v.x,v.z].every(Number.isFinite)))
 console.log(hero,s.time|0,s.winner,s.scores,s.units[0].level)
}
