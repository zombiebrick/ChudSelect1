// Rubber shoe chirp with pitch slip, tread chatter and a fading grit scrape.
const fs=require('fs'),path=require('path');
const rate=44100,n=Math.floor(rate*.39),wav=Buffer.alloc(44+2*n);
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);
for(const [offset,v] of [[16,16],[24,rate],[28,rate*2],[40,n*2]])wav.writeUInt32LE(v,offset);
for(const [offset,v] of [[20,1],[22,1],[32,2],[34,16]])wav.writeUInt16LE(v,offset);
let seed=8417,phase=0,air=0,body=0,peak=0;
const {sin,exp,min,round,abs}=Math;
for(let i=0;i<n;i++){
 const t=i/rate;
 seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 const noise=seed/2147483648-1;
 air+=.44*(noise-air);body+=.065*(air-body);
 const bump=(when,width)=>exp(-(((t-when)/width)**2));
 const slip=bump(.054,.029)+.81*bump(.132,.037)+.34*bump(.211,.019);
 phase+=6.283185*(661+410*slip-534*t+31*sin(226*t)+143*body)/rate;
 const chirp=slip*(.26*sin(phase)+.13*sin(phase*2.02)+.09*sin(phase*3));
 const grit=(.79*(air-body)+1.3*body)*(1+.24*sin(401*t))*exp(-6*t);
 const v=round(28600*Math.tanh(grit+chirp)*min(1,t*180,(n-i)/2200));
 peak=Math.max(peak,abs(v));
 wav.writeInt16LE(v,44+i*2);
}
console.log('Skid peak',peak);
fs.writeFileSync(path.join(__dirname,'../../../Assets/ChudSelect/Champions/burger/Resources/Ben/Skid.wav'),wav);
