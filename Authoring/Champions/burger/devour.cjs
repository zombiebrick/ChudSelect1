// Burger Bulk close-up, seconds from pickup. Reproducible mono Foley at 44.1 kHz.
// Run node Authoring/Champions/burger/devour.cjs to regenerate Devour.wav.
const fs=require('fs'),path=require('path');
const {sin,cos,exp,log,min,max,abs,round,PI,tanh}=Math,TAU=PI*2,rate=44100;
const mix=new Float64Array(round(1.65*rate));
let seed=1390552;
function noise(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/2147483648-1}
function rand(lo,hi){return lo+(noise()+1)*.5*(hi-lo)}
function add(start,len,voice){
 const a=round(rate*start),n=round(rate*len);
 for(let i=0;i<n && a+i<mix.length;i++){
  const t=i/rate;
  mix[a+i]+=voice(t,i/n)*min(1,(n-i)/90);
 }
}
function resonator(){
 let y=0,prev=0;
 return (x,f,bw)=>{
  const r=exp(-PI*bw/rate),a=TAU*f/rate;
  const value=2*r*cos(a)*y-r*r*prev+2*(1-r)*sin(a)*x;
  prev=y;y=value;
  return value;
 }
}
function plop(start,d,f0,f1,gain){
 let phase=0;
 add(start,d,(t,u)=>{
  phase+=TAU*f0*(f1/f0)**u/rate;
  return gain*min(1,1200*t)*exp(-4*u)*(sin(phase)+.18*sin(phase*2));
 });
}
// Opening zipper-like suction: airy upper rush and two moving oral resonances.
{
 const low=resonator(),high=resonator();
 let rumble=0,phase=0;
 add(0,.591,(t,u)=>{
  const x=noise(),w=u*u,wave=sin(TAU*(8*t+12*t*t));
  rumble+=.072*(x-rumble);
  const f=195+608*w+19*wave;
  phase+=TAU*f/rate;
  return min(1,t*14,(.591-t)*58)*(.21+.79*u)*(1+.15*wave)*
   (.036*x+.35*rumble+1.4*low(x,f,126)+.85*high(x,1090+1350*w,430)+.064*sin(phase));
 });
 for(let i=0;i<12;i++)plop(.049+i*.044,.048,rand(240,460)+i*22,rand(670,1370),.063+.01*i);
}
// Brittle bread and layered crackle. Isolated microcracks have distinct pitches and decays.
function crunch(at,power,pitch){
 let soft=0,air=0;
 const bite=resonator();
 add(at,.155,(t,u)=>{
  const x=noise();
  soft+=.088*(x-soft);air+=.73*(x-air);
  const pressure=exp(-31*t)*min(1,2100*t);
  return power*pressure*(.47*air+.36*soft+1.36*bite(x,1720*pitch,840));
 });
 plop(at,.108,258*pitch,62,.73*power);
 for(let j=0;j<67;j++){
  const when=at+.129*rand(0,1)**2;
  const d=rand(.003,.016);
  const f=rand(740,7900)*pitch;
  const a=rand(.08,.29)*power*exp(-10*(when-at));
  add(when,d,(t,u)=>a*exp(-5*u)*(sin(TAU*t*f)+.51*noise()));
 }
}
crunch(.62,1.2,.93);
crunch(.65,.74,1.22);
// Lip seal, chewy formant sweep, bubble squeaks, then another little crackle.
for(const [at,pitch,level] of [[.759,1,.75],[.92,.85,.7],[1.105,1.16,.61]]){
 const wet=resonator();
 add(at,.157,(t,u)=>{
  const x=noise();
  return level*sin(PI*u)**.7*(.07*x+2.28*wet(x,(310+560*(1-u)+75*sin(9*u))*pitch,155));
 });
 plop(at,.086,177*pitch,695*pitch,level*.64);
 crunch(at+.022,.45*level,pitch);
 for(let i=0;i<13;i++){
  const f=rand(260,840)*pitch;
  plop(at+rand(.041,.129),rand(.018,.055),f,f*rand(1.3,3.4),rand(.059,.16)*level);
 }
 plop(at+.124,.045,610*pitch,202*pitch,.26*level);
}
// Swallow. Hollow downward glug, throat closure and a tiny rebound.
plop(1.305,.097,136,495,.31);
plop(1.37,.126,414,81,.56);
plop(1.388,.096,191,58,.61);
plop(1.437,.043,265,760,.18);
// Pleased nasal 'mmm' with a rising pitch contour and a bell-like harmonic.
{
 let phase=0;
 add(1.437,.213,(t,u)=>{
  const f=146+73*sin(2.74*u)**2+4*sin(47*t)+noise()*6;
  phase+=TAU*f/rate;
  return sin(PI*u)**.72*(.26*sin(phase)+.128*sin(phase*2)+.049*sin(phase*3)+.026*sin(phase*5)+.008*noise());
 });
 for(const [at,hz] of [[1.482,1046.5],[1.542,1568]]){
  add(at,1.65-at,(t,u)=>.126*min(1,t*750)*exp(-4*u)*(sin(TAU*t*hz)+.32*sin(TAU*t*hz*2.01)));
 }
}
const wav=Buffer.alloc(44+mix.length*2);
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);
for(const [offset,v] of [[16,16],[24,rate],[28,rate*2],[40,mix.length*2]])wav.writeUInt32LE(v,offset);
for(const [offset,v] of [[20,1],[22,1],[32,2],[34,16]])wav.writeUInt16LE(v,offset);
wav.write('data',36);
let mean=0;
for(let i=0;i<mix.length;i++){
 const v=mix[i]+.085*(mix[i-987]||0)+.036*(mix[i-1999]||0);
 mean+=.005*(v-mean);
 wav.writeInt16LE(round(29200*min(1,(mix.length-i)/810)*tanh((v-mean)*1.74)),44+i*2);
}
for(const [a,b] of [[0,.58],[.62,.74],[.75,1.25],[1.31,1.46],[1.46,1.65]]){
 let peak=0,squares=0;
 for(let i=round(a*rate);i<round(b*rate);i++){
  const v=wav.readInt16LE(44+i*2)/32768;
  peak=max(peak,abs(v));squares+=v*v;
 }
 console.log(a,'peak',peak.toFixed(2),'RMS dBFS',(10*Math.log10(squares/((b-a)*rate))).toFixed(1));
}
fs.writeFileSync(path.join(__dirname,'../../../Assets/ChudSelect/Champions/burger/Resources/Ben/Devour.wav'),wav);
