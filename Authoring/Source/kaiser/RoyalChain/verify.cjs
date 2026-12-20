const original=require('fs').readFileSync(__dirname+'/../testRoyal.cjs','utf8')
eval(original.replace("assert.equal(takes,26)","assert.equal(takes,27)").replace('file("RoyalWardenMotion.bytes")','file("RoyalMotion.bytes")').replace('assert(bytes.equals(file("RoyalMogMotion.bytes")))',''))
// Check that the solved chain affects only these five clips in the 60-joint bank.
const fs=require('node:fs'),assert=require('node:assert/strict')
function decode(file) {
 const data=fs.readFileSync(__dirname+'/'+file)
 let offset=0
 function readInt(){offset+=4;return data.readInt32LE(offset-4)}
 function label(){const n=data[offset++];offset+=n;return data.toString('ascii',offset-n,offset)}
 const count=readInt(),n=readInt(),bones=Array.from({length:count},label),takes={}
 for(let i=0;i<n;i++) {
  const name=label(),frames=readInt(),length=frames*count*28
  takes[name]=data.subarray(offset,offset+length)
  offset+=length
 }
 assert.equal(data.length,offset)
 return {bones,takes}
}
const before=decode('../RoyalWardenMotion.bytes'),after=decode('RoyalMotion.bytes')
assert.deepEqual(before.bones,after.bones)
assert.deepEqual([...Object.keys(before.takes),"Guard"],Object.keys(after.takes))
const changed=Object.keys(after.takes).filter(k=>!before.takes[k]?.equals(after.takes[k]))
assert.deepEqual(changed.sort(),['Ascend','Fault','Guard','SweepL','SweepR'])
function pose(clip,t,bone){
 const data=after.takes[clip],size=28*after.bones.length
 const u=t*(data.length/size-1),i=Math.floor(u)
 const j=after.bones.indexOf(bone)
 assert(j>=0)
 return Array.from({length:7},(_,k)=>{
  const a=i*size+j*28+k*4
  return data.readFloatLE(a)*(1-u+i)+data.readFloatLE(a+size)*(u-i)
 })
}
for(const [left,a,right,b] of [['SweepL',.655,'SweepR',.206],['SweepR',.725,'SweepL',.175]]){
 for(const joint of after.bones){
  const p=pose(left,a,joint),q=pose(right,b,joint)
  assert(Math.hypot(...p.slice(0,3).map((x,i)=>x-q[i]))<1e-5,joint)
  const dot=p.slice(3).reduce((acc,x,i)=>acc+x*q[i+3],0)
  assert(Math.abs(Math.abs(dot)-1)<1e-5,joint)
 }
}
assert(pose('SweepR',.45,'Bell')[2]<pose('SweepL',.45,'Bell')[2]-.30)
console.log('22 unmodified clips, lower countercut and both full-pose junctions verified.')

// Sample the nominal 60 Hz link clocks used by KaiserView across the first handoff.
function track(revised){
 const points=[]
 for(let frame=34;frame<=44;frame++){
  const end=revised?.586:.631
  if(frame<=36)points.push(pose('SweepL',.45+(end-.45)*(frame-18)/18,'Bell'))
  else if(frame<41){
   const u=(frame-36)/(revised?5:5.16)
   points.push(pose('SweepL',end+(.655-end)*(revised?u:u*u*(3-2*u)),'Bell'))
  }else{
   const u=(frame-41)/18
   points.push(pose('SweepR',.206+.244*(u+(revised?.92:0)*u*(1-u)**2),'Bell'))
  }
 }
 const ds=points.slice(1).map((p,j)=>Math.hypot(...p.slice(0,3).map((x,i)=>x-points[j][i])))
 return [ds.map(d=>Math.round(1000*d)),ds.reduce((a,b)=>a+b)]
}
console.log('60 Hz authored mace travel, frames 34–44. Step mm and total m',track(false),track(true))
assert(track(true)[0].every(step=>step>0),'stationary Bell during the handoff')

// Validate the planted knee, overhead draw and lateral travel against the Royal rig.
for(const take of changed) {
 const frames=after.takes[take].length/(28*after.bones.length)
 const hits=[]
 for(let i=0;i<frames-1;i++){
  const p=k=>pose(take,i/(frames-1),k).slice(0,3)
  const span=(a,b)=>Math.hypot(...p(a).map((x,j)=>x-p(b)[j]))
  for(const s of ['-1','1']){
   assert(Math.abs(span('Hip'+s,'Knee'+s)-Math.hypot(.812,.081))<.0001,take+' thigh length '+i)
   assert(Math.abs(span('Knee'+s,'Foot'+s)-Math.hypot(.788,.081))<.0001,take+' shin length '+i)
  }
  hits.push(p('Bell'))
 }
 if(take.startsWith('Sweep')){
  const lateral=hits.map(p=>p[0])
  const width=Math.max(...lateral)-Math.min(...lateral)
  assert(width>5.8,take+' lateral reach')
  console.log(take,'total sweep width',width.toFixed(3))
 }
}
assert(pose('Fault',.4,'Bell')[1]>1.2)
assert(pose('Fault',.625,'Knee-1')[2]<.35)
console.log('Leg lengths, Q overhead draw and planted knee verified.')

// The hit and the entire sustained hold share the same ground socket.
const planted=pose('Fault',.60,'Bell')
for(let i=24;i<=29;i++){
 const p=k=>pose('Fault',i/40,k).slice(0,3)
 assert(Math.hypot(...p('Root'))<1e-5)
 assert(Math.hypot(...p('Bell').map((x,j)=>x-planted[j]))<1e-5)
 assert(Math.abs(p('Mace')[2]-p('Bell')[2])<1e-5)
 assert(p('Helm')[1]<-1.35)
}
assert(Math.abs(planted[1]+4.783)<.001)
assert(pose('Fault',.45,'Bell')[2]>6)
console.log('Root lock, upward extension, forward pitch, horizontal shaft and pinned Bell verified',planted.slice(0,3))


