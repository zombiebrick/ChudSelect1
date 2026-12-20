const fs=require('node:fs'),assert=require('node:assert/strict')
const source=fs.readFileSync(__dirname+'/verify.cjs','utf8')
const decodeFn=Function('fs','assert','__dirname',source.slice(source.indexOf('function decode'),source.indexOf('const before='))+';return decode')(fs,assert,__dirname)
const bank=decodeFn('RoyalDivine.bytes'),normal=decodeFn('RoyalMotion.bytes')
assert.deepEqual(bank.bones,normal.bones)
assert.deepEqual(Object.keys(bank.takes),['DivineL','DivineR','DivineQ'])
const after={bones:bank.bones,takes:{SweepL:bank.takes.DivineL,SweepR:bank.takes.DivineR,Fault:bank.takes.DivineQ}}
const changed=Object.keys(after.takes)
const tests=source.slice(source.indexOf('function pose(')).replace("assert(pose('Fault',.45,'Bell')[2]>6)","assert(pose('Fault',.475,'Bell')[2]>5.9)").replace('22 unmodified clips, lower','Divine lower')
const pose=Function('after','changed','assert',tests+';return pose')(after,changed,assert)
for(const take of changed){
 const data=after.takes[take]
 const count=take=="Fault"?41:81
 assert.equal(data.length,count*60*28)
 assert(!data.equals(normal.takes[take]))
 const read=(i,name)=>Array.from({length:7},(_,j)=>data.readFloatLE((i*60+bank.bones.indexOf(name))*28+j*4))
 let worst=0
 for(let i=0;i<count;i++){
  for(const name of bank.bones){
   const p=read(i,name)
   assert(p.every(Number.isFinite))
   assert(Math.abs(Math.hypot(...p.slice(3))-1)<1e-5)
  }
  const xyz=k=>read(i,k).slice(0,3)
  const delta=(a,b)=>xyz(a).map((v,k)=>v-xyz(b)[k])
  const axis=delta('Bell','Mace').map(v=>v/1.8)
  for(const tag of ['1','-1']){
   const h='Hand'+tag,e='Elbow'+tag
   const v=delta(h,'Mace'),d=axis.reduce((a,x,j)=>a+x*v[j],0)
   assert(Math.hypot(...v.map((x,j)=>x-d*axis[j]))<1e-5,take+i+' grip')
   assert(Math.abs(Math.hypot(...delta(e,'Arm'+tag))-.62)<1e-4,take+i+' bicep')
   assert(Math.abs(Math.hypot(...delta(e,h))-.6)<1e-4,take+i+' forearm')
   for(const j of [h,e])if(i){
    const a=read(i,j).slice(3),b=read(i-1,j).slice(3)
    worst=Math.max(worst,360/Math.PI*Math.acos(Math.min(1,Math.abs(a.reduce((s,x,k)=>s+x*b[k],0)))))
   }
  }
 }
 console.log(take,'peak angular step',worst)
 assert(worst<65)
}

