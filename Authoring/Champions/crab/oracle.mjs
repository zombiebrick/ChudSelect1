import {Battle} from '../../../PortReference/Reference/app/src/combat.js'
import assert from 'node:assert/strict'
for (const [skill,expected] of [['q',300],['e',330],['c',368],['r',480],['qr',600],['aaa',351]]) {
 const b=new Battle('sandbox','crab','rat'),s=b.state,[u,t]=s.units
 Object.assign(u,{x:0,z:0,slope:0,invincible:0})
 Object.assign(t,{x:0,z:skill==='c'?2:9,hp:2000,invincible:0})
 for(const k of skill) k==='a'?b.attack(u,0,1):b.cast(u,'qecr'.indexOf(k),{dist:9},0,1)
 let trace=[]
 for(let i=1;i<=180;i++){
  let hp=t.hp
  s.time+=1/60
  s.shots=s.shots.filter(p=>b.stepShot(p,1/60))
  s.zones=s.zones.filter(z=>b.stepZone(z,1/60))
  if(t.hp!==hp)trace.push([i,hp-t.hp])
 }
 console.log(skill,trace)
 assert.equal(2000-t.hp,expected)
}

// As in mayhemTest, drive Battle directly with a fixed clock and no bot decisions.
{
 const b=new Battle('duel','crab','rat'),s=b.state,[u,t]=s.units
 Object.assign(u,{x:0,z:0,invincible:0})
 Object.assign(t,{x:0,z:9,invincible:0})
 let casts=[],attacks=[]
 for(let i=0;i<=301;i++){
  const before=u.attackCd
  b.step(1/60,{cast:i===0||i>=290?0:-1,attack:true,fx:0,fz:1},{})
  if(u.attackCd>before)attacks.push(i)
  if(u.cd[0]===5)casts.push(i)
 }
 assert.deepEqual(attacks.slice(0,4),[1,24,47,70])
 assert.deepEqual(casts,[0,301])
 console.log('duel Q ticks',casts)
}
{
 const b=new Battle('sandbox','crab','rat'),s=b.state,[u,t]=s.units
 Object.assign(u,{x:0,z:0,invincible:0})
 Object.assign(t,{x:0,z:9,invincible:0})
 b.hit(t,u,1500,'attack')
 assert.equal(u.hp,550)
 assert.equal(u.human,true)
 b.cast(u,3,{},0,1)
 assert.equal(u.human,true)
 b.cast(u,0,{},0,1)
 b.hit(t,u,200,'attack')
 b.cast(u,2,{},0,1)
 assert.equal(u.hp,440)
 for(let j=0;j<8;j++)b.hit(u,t,48,'ink')
 assert.equal(u.bookCharge,100)
 b.cast(u,3,{},0,1)
 assert.equal(u.hp,575)
 assert.equal(u.kaspHP,440)
 console.log('human carry',u.kaspHP,'mount',u.hp)
}

