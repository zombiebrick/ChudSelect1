const fs=require('node:fs'),assert=require('node:assert/strict')
for(const [name,count] of [['crabPhoto',30],['kacper',31],['bober',12]]){
 const data=require('node:zlib').gunzipSync(fs.readFileSync(__dirname+'/stage/'+name+'.bytes'))
 let i=0,triangles=0,colors=0,images=0
 const int=()=>data.readInt32LE((i+=4)-4)
 const float=()=>data.readFloatLE((i+=4)-4)
 const str=()=>{const n=data[i++];return data.toString('utf8',i,i+=n)}
 const seen=new Set()
 assert.equal(int(),count)
 for(let j=0;j<count;j++){
  let key=str(),parent=str()
  assert(!seen.has(key)&&(!parent||seen.has(parent)))
  seen.add(key)
  for(let k=0;k<10;k++)assert(Number.isFinite(float()))
  const n=int()
  if(!n)continue
  for(let k=0;k<n;k++){
   for(let a=0;a<8;a++)assert(Number.isFinite(float()))
   colors+=float()+float()+float()
  }
  for(let k=int();k>0;k--){
   if(data[i++])images++
   let length=int()
   assert.equal(length%3,0)
   triangles+=length/3
   while(length--){let ix=int();assert(ix>=0&&ix<n)}
  }
 }
 assert.equal(i,data.length)
 assert(colors>0&&triangles>0&&Number.isFinite(colors))
 if(name!='bober')assert(images&&fs.statSync(__dirname+'/stage/'+name+'.jpg').size>1000)
 console.log(name,count,triangles,images)
}
