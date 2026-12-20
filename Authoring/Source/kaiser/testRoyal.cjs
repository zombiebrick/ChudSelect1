const fs=require("fs"),path=require("path"),assert=require("node:assert/strict")
const base=__dirname
const file=n=>fs.readFileSync(path.join(base,n))
const bytes=file("RoyalWardenMotion.bytes")
assert(bytes.equals(file("RoyalMogMotion.bytes")))
let pos=0
function n(){let i=bytes.readInt32LE(pos);pos+=4;return i}
function label(){let len=bytes[pos++];pos+=len;return bytes.toString('utf8',pos-len,pos)}
const count=n(),takes=n(),names=Array.from({length:count},label)
assert.equal(count,60);assert.equal(takes,26);assert.equal(new Set(names).size,count)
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
  for (let suffix of ['-1','1']){
   const hand=pose['Hand'+suffix], elbow=pose['Elbow'+suffix]
   assert(Math.abs(dist(pose['Arm'+suffix],elbow)-.62)<1e-4,id)
   assert(Math.abs(dist(hand,elbow)-.60)<1e-4,id)
   if(suffix=='-1'||['Fault','Leap','Stomp','Crush','Vigil','Masked','SweepL','SweepR'].includes(id)){
    const axis=pose.Bell.slice(0,3).map((v,k)=>(v-pose.Mace[k])/1.8)
    const grip=axis.reduce((s,v,k)=>s+v*(hand[k]-pose.Mace[k]),0)
    assert(dist(hand,axis.map((v,k)=>pose.Mace[k]+v*grip))<1e-5,id)
   }
  }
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
  assert(Math.abs(dist(pose.Hand1,pose["Hand-1"])-.497)<.0001)
 }
}
console.log(count+' joints, '+takes+' clips. Finite poses, grip, loops and contact checks passed.')

for (let k of Object.keys(clips)){
 const clip=clips[k]
 for (let joint of ['Hand-1','Hand1','Elbow-1','Elbow1']){
 const angles=clip.slice(1).map((v,i)=>360/Math.PI*Math.acos(Math.min(1,Math.abs(v[joint].slice(3).reduce((s,u,j)=>s+u*clip[i][joint][j+3],0)))))
 let peak=Math.max(...angles)
 assert(peak<65,k+' '+joint+' discontinuity '+peak)
 if(k==='Fault')console.log(k,joint,peak.toFixed(1),angles.indexOf(peak)+1)
 }
}

// Alignment between the gauntlet's heel (+Y in the Blender mesh) and forearm.
for(const take of ['Fault','SweepL','SweepR','Walk']){
 let peak=0
 for(const p of clips[take])for(const side of ['-1','1']){
  let h=p['Hand'+side],e=p['Elbow'+side]
  let [x,y,z,w]=h.slice(3)
  let heel=[2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w)]
  let cos=heel.reduce((v,a,i)=>v+a*(e[i]-h[i]),0)/dist(h,e)
  peak=Math.max(peak,Math.acos(Math.min(1,Math.max(-1,cos)))*180/Math.PI)
 }
 console.log(take,'maximum palm/forearm deviation',peak.toFixed(2))
 assert(peak<(take==='Walk'?10:48),take+' grip deviation')
}
