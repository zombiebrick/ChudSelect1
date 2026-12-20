import {Battle} from '../../../PortReference/Reference/app/src/combat.js'
import assert from 'node:assert/strict'

function near(a,b){assert.ok(Math.abs(a-b)<1e-7,[a,b].join(" vs "))}
function duel(){
 const g=new Battle('duel','kaiser','kaiser',()=>{}),[a,b]=g.state.units
 a.x=b.x=12;a.z=2;b.z=5;a.invincible=b.invincible=0
 return {g,a,b,step:(input={})=>g.step(1/60,{dist:6,fx:0,fz:1,...input},{})}
}
{
 const {a,b,step}=duel(), hits=[]
 for(let i=1;i<=140;i++){
  const hp=b.hp
  step({attack:i<70,cast:i===70?0:-1})
  if(hp!==b.hp)hits.push([i,hp-b.hp,a.souls])
 }
 assert.deepEqual(hits,[[13,74,14],[40,74,28],[80,137,42],[113,444,64]])
 console.log('Duel hit ticks, damage, souls',hits)
}
{
 const {g,a,b,step}=duel()
 step({cast:1})
 g.hit(b,a,250/.74,'attack')
 near(a.shield,200)
 near(a.souls,30)
 near(a.counter,162.5)
 a.hp=1500
 for(let i=0;i<28;i++)step()
 step({cast:2})
 for(let i=0;i<20;i++)step()
 near(a.shield,218)
 near(a.hp,1538.518)
 assert.equal(b.hp,3547)
 console.log('Ward and siphon',a.shield,a.hp,b.hp)
}
{
 const {a,b,step}=duel()
 step({cast:3})
 for(let i=0;i<50;i++)step()
 assert.equal(b.hp,3585)
 let n=50
 while(!a.mog&&n<700){step();n++}
 near(a.souls,100)
 const ghost=a.ghost
 for(let i=0;i<66;i++)step()
 near(a.ghost,ghost)
 near(a.mog,10)
 console.log('Throne tick after cast',n,'ghost time',ghost)
}

