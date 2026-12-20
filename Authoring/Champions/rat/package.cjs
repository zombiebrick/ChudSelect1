// Package the original Cycles PNG scanlines without a second encode.
const fs=require('node:fs'), z=require('node:zlib')
const u=n=>{const b=Buffer.alloc(4); b.writeUInt32BE(n); return b}
function chunk(type,data=Buffer.alloc(0)){
  const body=Buffer.concat([Buffer.from(type),data])
  return Buffer.concat([u(data.length),body,u(z.crc32(body))])
}
const wind=process.argv.includes('--wind')
const bite=process.argv.includes('--bite')
const creep=process.argv.includes('--creep')
const frames=creep?22:bite?19:wind?40:24
for(const rate of (creep?[60,20]:bite?[60,15]:wind?[16]:[60,15])){
  let seq=0, output=[], header
  for(let i=1;i<=frames;i++){
    const png=fs.readFileSync(__dirname+(creep?'/Harbour/Creep':bite?'/Harbour/Snap':wind?'/Harbour/Wind/frame':'/flow_run')+String(i).padStart(2,'0')+'.png')
    for(let j=8;j<png.length;){
      const size=png.readUInt32BE(j), name=png.toString('ascii',j+4,j+8)
      const data=png.subarray(j+8,j+8+size)
      if(name==='IHDR'){
        if(i===1){
          header=data
          output.push(png.subarray(0,8),chunk(name,data),chunk('acTL',Buffer.concat([u(frames),u(0)])))
        }
        if(!header.equals(data)) throw Error('Inconsistent renders')
        output.push(chunk('fcTL',Buffer.concat([u(seq++),data.subarray(0,8),u(0),u(0),Buffer.from([0,bite&&i===frames?19:1,0,rate,0,0])])))
      }
      if(name==='IDAT') output.push(i===1?chunk(name,data):chunk('fdAT',Buffer.concat([u(seq++),data])))
      j+=12+size
    }
  }
  fs.writeFileSync(__dirname+(creep?'/Harbour/Crouch'+rate+'.png':bite?'/Harbour/Bite'+rate+'.png':wind?'/Harbour/Wind.png':'/Run'+rate+'.png'),Buffer.concat([...output,chunk('IEND')]))
}
