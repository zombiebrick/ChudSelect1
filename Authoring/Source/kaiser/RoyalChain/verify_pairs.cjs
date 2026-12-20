const fs=require('node:fs'),assert=require('node:assert/strict')
const src=fs.readFileSync(__dirname+'/verify.cjs','utf8')
const decode=Function('fs','assert','__dirname',src.slice(src.indexOf('function decode'),src.indexOf('const before='))+';return decode')(fs,assert,__dirname)
const w=decode('RoyalMotion.bytes'),mog=decode('RoyalDivine.bytes')
const a=decode('RoyalMotionPair.bytes'),b=decode('RoyalDivinePair.bytes')
const head=8+w.bones.reduce((n,s)=>n+Buffer.byteLength(s)+1,0)
const x=fs.readFileSync(__dirname+'/RoyalMotionPair.bytes'),y=fs.readFileSync(__dirname+'/RoyalDivinePair.bytes')
assert(x.subarray(0,head).equals(y.subarray(0,head)))
const combined=Buffer.concat([x,y.subarray(head)])
combined.writeInt32LE(4,4)
for(let bank of [a,b,mog,w])assert.deepEqual(bank.bones,w.bones)
for(let [prefix,base,extra] of [['Sweep',w,a],['Divine',mog,b]]){
 for(let side of ['L','R']){
  const name=prefix+side
  const ref=base.takes[name],alt=extra.takes[name+'2']
  assert(!ref.equals(alt))
  const frame=60*28
  for(let i of [14,16,17,18,52,53,54,58])
   assert(ref.subarray(frame*i,frame*(i+1)).equals(alt.subarray(frame*i,frame*(i+1))))
  for(let data of [ref,alt]){
   const p=(i,k)=>Array.from({length:7},(_,j)=>data.readFloatLE(i*frame+w.bones.indexOf(k)*28+j*4))
   const vec=(i,k,l)=>p(i,k).slice(0,3).map((v,j)=>v-p(i,l)[j])
   let peak=0
   for(let i=0;i<=80;i++){
    const bell=p(i,'Bell'),axis=vec(i,'Bell','Mace').map(v=>v/1.8)
    peak=Math.max(peak,bell[2])
    const toeZ=k=>{const f=p(i,k),[x,y,z,w]=f.slice(3);return f[2]-.55*2*(y*z+w*x)-.171*(1-2*(x*x+y*y))}
    assert(Math.min(toeZ('Foot1'),toeZ('Foot-1'))<.0091,name+' unsupported '+i)
    for(let sign of ['1','-1']){
     const h='Hand'+sign,e='Elbow'+sign
     for(const [j,k,dist] of [['Arm'+sign,e,.62],[e,h,.60],['Hip'+sign,'Knee'+sign,Math.hypot(.812,.081)],['Knee'+sign,'Foot'+sign,Math.hypot(.788,.081)]])
      assert(Math.abs(Math.hypot(...vec(i,j,k))-dist)<1e-4)
     const v=vec(i,h,'Mace'),d=v.reduce((s,x,j)=>s+x*axis[j],0)
     assert(Math.hypot(...v.map((x,j)=>x-axis[j]*d))<1e-5)
     if(i)for(let joint of [h,e]){
      let q=p(i,joint).slice(3),r=p(i-1,joint).slice(3)
      assert(Math.abs(q.reduce((s,x,j)=>s+x*r[j],0))>Math.cos(65*Math.PI/360))
     }
    }
   }
   assert(peak<2.2)
   console.log(name+(data===alt?'2':''),'max Z',peak.toFixed(2),'turn Y',p(side=='L'?52:58,'Bell')[1].toFixed(2),'hit',p(36,'Bell').slice(0,3).map(v=>v.toFixed(3)))
  }
 }
}
fs.writeFileSync(__dirname+'/RoyalVariation.bytes',combined)
assert.deepEqual(Object.keys(decode('RoyalVariation.bytes').takes),['SweepL2','SweepR2','DivineL2','DivineR2'])

