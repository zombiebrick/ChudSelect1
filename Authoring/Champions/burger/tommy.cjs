// Short dry blast, low pressure tail, bolt return and two early reflections.
const fs=require("fs"),path=require("path");
const rate=44100,n=Math.floor(rate*.31);
for(let take=0;take<4;take++){
 const heavy=take===3, data=new Float32Array(n), wav=Buffer.alloc(44+2*n);
 wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);
 for(const [offset,v] of [[16,16],[24,rate],[28,rate*2],[40,n*2]])wav.writeUInt32LE(v,offset);
 for(const [offset,v] of [[20,1],[22,1],[32,2],[34,16]])wav.writeUInt16LE(v,offset);
 wav.write('data',36);
 let state=2377+take*173,air=0,body=0,prev=0;
 for(let i=0;i<n;i++){
   const t=i/rate,s=t*(heavy?.78:1+take*.027),e=Math.exp;
   state=(Math.imul(state,1664525)+1013904223)>>>0;
   const noise=state/2147483648-1;
   air+=.43*(noise-air);body+=.062*(air-body);
   const snap=(noise-prev)*e(-320*s)*.51+air*e(-89*s)*1.8;
   const thump=.73*Math.sin(6.283*(89*s+1.9*(1-e(-118*s))))*e(-42*s);
   const bolt=s-.041;
   const metal=bolt<0?0:(air*.68+Math.sin(13220*bolt)*.062)*e(-143*bolt);
   data[i]=Math.tanh((snap+thump+body*e(-21*s)*2.35+metal)*Math.min(1,t*9000));
   prev=noise;
   const mix=data[i]+.19*(data[i-1031]||0)+.10*(data[i-2879]||0);
   wav.writeInt16LE(Math.round(mix*23900*Math.min(1,(n-i)/500)),44+i*2);
 }
 fs.writeFileSync(path.join(__dirname,'../../../Assets/ChudSelect/Champions/burger/Resources/Ben/Tommy'+take+'.wav'),wav);
}
