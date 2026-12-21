// Modal bell strike with beating partials and two room reflections.
const fs=require('fs'),path=require('path');
const rate=44100,frames=rate*3,out=Buffer.alloc(44+frames*2);
out.write("RIFF");out.writeUInt32LE(out.length-8,4);out.write("WAVEfmt ",8);
out.writeUInt32LE(16,16);out.writeUInt16LE(1,20);out.writeUInt16LE(1,22);
out.writeUInt32LE(rate,24);out.writeUInt32LE(rate*2,28);out.writeUInt16LE(2,32);
out.writeUInt16LE(16,34);out.write("data",36);out.writeUInt32LE(frames*2,40);
function strike(t){
 if(t<0)return 0;
 let v=0;
 for(const [f,g,d] of [[146,.35,2],[293,.68,1.6],[351,.48,2.2],[441,.28,2],[587,.54,2.9],[783,.25,3.6],[1176,.4,4],[1582,.25,7],[2380,.22,13],[3900,.15,17],[83,.9,19]]){
  const a=Math.PI*2*t*f;
  v+=g*Math.exp(-t*d)*(.7*Math.sin(a)+.3*Math.sin(a*1.0027));
 }
 return v*Math.min(1,t*300);
}
for(let i=0;i<frames;i++){
 const t=i/rate,v=strike(t)+.17*strike(t-.073)+.09*strike(t-.155);
 out.writeInt16LE(Math.round(29000*Math.tanh(.63*v)*Math.min(1,(3-t)*5)),44+i*2);
}
fs.writeFileSync(path.join(__dirname,'../../../Assets/ChudSelect/Champions/burger/Resources/Ben/Toll.wav'),out);
