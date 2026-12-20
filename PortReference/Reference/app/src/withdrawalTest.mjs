import {Battle} from './combat.js'
import assert from 'node:assert/strict'
const events=[],g=new Battle('duel','rat','burger',e=>events.push(e)),[a,b]=g.state.units
a.invincible=b.invincible=0
const tick=(n,i={})=>{while(n--)g.stepHero(a,1/60,{fx:0,fz:-1,...i})}
tick(839);assert(!a.withdrawal)
tick(61);assert(a.withdrawal);assert(Math.abs(a.hp-a.maxHp*.985)<.01)
tick(3600);assert(Math.abs(a.hp-a.maxHp*.15)<.01)
a.hp=80;tick(120);assert.equal(a.hp,80)
g.cast(a,2,{},0,-1)
const x=a.x
tick(78,{dx:1});assert(a.x>x+8);tick(1,{cast:2})
assert(!a.withdrawal&&a.hp>80&&a.nicotine===7)
tick(421);assert(!a.nicotine&&!a.withdrawal)
tick(420);assert(a.withdrawal)
g.cast(a,3,{},0,-1);tick(120);assert(!a.withdrawal&&a.nic)
tick(600);assert(!a.nic&&a.composure>=8)
for(const state of ['steady','buff','rush','withdrawal']){
 const hits=[],battle=new Battle('sandbox','rat','burger',e=>{if(e.type==='hit'&&e.target===t.id)hits.push(e.amount)})
 const [r,t]=battle.state.units
 r.x=t.x=7;r.z=3;t.z=1;r.invincible=t.invincible=0
 r.nicotine=state==='buff'?6:0;r.nic=state==='rush'?10:0;r.withdrawal=state==='withdrawal'
 for(let j=0;j<3;j++)battle.cast(r,0,{},0,-1)
 battle.attack(r,0,-1)
 const n=hits.reduce((sum,d)=>sum+d,0)
 console.log(state,n)
 assert.equal(n,({steady:541,buff:687,rush:687,withdrawal:352})[state])
}
console.log('Withdrawal, floor, reset and rush passed')
