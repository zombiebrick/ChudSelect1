const fs=require("fs"),path=require("path"),assert=require("node:assert/strict")
const base=__dirname
const file=n=>fs.readFileSync(path.join(base,n))
const bytes=file("WardenMotion.bytes")
assert(bytes.equals(file("MogMotion.bytes")))
let pos=0
function n(){let i=bytes.readInt32LE(pos);pos+=4;return i}
function label(){let len=bytes[pos++];pos+=len;return bytes.toString('utf8',pos-len,pos)}
const count=n(),takes=n(),names=Array.from({length:count},label)
assert.equal(count,60);assert.equal(takes,24);assert.equal(new Set(names).size,count)
const dist=(a,b)=>Math.hypot(...a.slice(0,3).map((v,i)=>v-b[i]))
const clips={}
for(let j=0;j<takes;j++){
 const id=label(),frames=n(),clip=clips[id]=[]
 for(let i=0;i<frames;i++){
  const pose={}
  for(let joint of names){
   const data=Array.from({length:7},()=>{pos+=4;return bytes.readFloatLE(pos-4)})
   assert(data.every(Number.isFinite))
   assert(Math.abs(Math.hypot(...data.slice(3))-1)<1e-5)
   pose[joint]=data
  }
  assert(dist(pose.Mace,pose['Hand-1'])<1e-5)
  clip.push(pose)
 }
}
assert.equal(pos,bytes.length)
for(let k of ['Walk','Vigil','Crouch','Creep','Retreat','Sprint','Left','Right','Masked']){
 const a=clips[k][0],b=clips[k].at(-1)
 for(const key of names){
  assert(dist(a[key],b[key])<.0001,k+' '+key)
  assert(Math.abs(Math.abs(a[key].slice(3).reduce((s,v,i)=>s+v*b[key][3+i],0))-1)<1e-5)
 }
}
for(let k of ['Fault','Crush','Leap','Stomp']){
 let clip=clips[k],frame=k==='Stomp'?42:Math.round((clip.length-1)*.6)
 let pin=clip[frame]
 for(let pose of clip.slice(frame,frame+3)){
  for(let foot of ['Foot1','Foot-1'])assert(dist(pose[foot],pin[foot])<1e-5)
  assert(Math.abs(dist(pose.Hand1,pose.Mace)-.255)<.0001)
 }
}
console.log(count+' joints, '+takes+' clips. Finite poses, grip, loops and contact checks passed.')
