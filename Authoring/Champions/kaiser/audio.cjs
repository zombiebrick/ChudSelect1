const fs=require('node:fs'),path=require('node:path');
const voices=require('../../../PortReference/Reference/app/src/ironvoice.json');
function save(name,pcm){
 const h=Buffer.alloc(44);
 h.write('RIFF'); h.writeUInt32LE(pcm.length+36,4);
 h.write('WAVEfmt ',8); h.writeUInt32LE(16,16);
 h.writeUInt16LE(1,20); h.writeUInt16LE(1,22);
 h.writeUInt32LE(24000,24); h.writeUInt32LE(48000,28);
 h.writeUInt16LE(2,32); h.writeUInt16LE(16,34);
 h.write('data',36); h.writeUInt32LE(pcm.length,40);
 if(!pcm.length||pcm.length%2)throw Error(name);
 fs.writeFileSync(path.resolve(__dirname,'../../../Assets/ChudSelect/Champions/kaiser/Resources/Kaiser',name+'.wav'),Buffer.concat([h,pcm]));
 console.log(name,pcm.length/48000);
}
for(const [name,[voice]] of Object.entries(voices))save(name,Buffer.from(voice,'base64'));
// Layer a falling fundamental, inharmonic steel partials and a filtered noise transient.
let seed=73;
for(const [name,f,d,noise,fall] of [['strike',59,.68,.35,2],['sweep',112,.32,.84,.65],['ward',384,.48,.18,.1],['soul',283,.34,.09,-.5]]){
 const data=Buffer.alloc(2*Math.round(24000*d));
 let air=0;
 for(let i=0;i<data.length/2;i++){
  const t=i/24000,x=t/d,w=2*Math.PI*f*t;
  air=.72*air+.28*((seed=seed*16807%2147483647)/1073741824-1);
  const a=name==='sweep'?Math.sin(Math.PI*x)**2:Math.min(1,500*t)*Math.exp(-5*x)*(1-x);
  const metal=.28*Math.sin(w*2.78)+.15*Math.sin(w*4.18);
  const sample=(noise*air+(1-noise)*(.58*Math.sin(w*(1+fall/(1+18*x)))+metal))*a;
  data.writeInt16LE(Math.round(sample*29800),2*i);
 }
 save(name,data);
}
