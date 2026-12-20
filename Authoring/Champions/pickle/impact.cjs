// Run from project root with node. Seeded stone contact, deep Warden impacts and crumbling debris.
const fs=require("node:fs"), rate=44100, dir="Assets/ChudSelect/Champions/pickle/Resources/";
let seed=24119;
function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;}
function render(name,length,wood){
    const mix=new Float64Array(Math.round(rate*length));
    function knock(delay,hz,decay,amp,rough){
        let phase=0,low=0,body=0,shard=0;
        for(let i=Math.round(delay*rate);i<mix.length;i++){
            const t=i/rate-delay, env=Math.exp(-t/decay)*Math.min(1,Math.max(0,t*2700));
            phase+=6.283185*hz*(1+1.4*Math.exp(-130*t))/rate;
            low+=(rand()*2-1-low)*Math.min(.88,hz*9/rate);
            body+=(low-body)*Math.min(.4,hz*3/rate);
            shard+=(low-shard)*Math.min(.7,hz*19/rate);
            // Pitch only the sub-bass thump. Let the gravel and body be
            // broadband, with no tuned partials that could ring out.
            const thump=hz<100?Math.sin(phase)*Math.exp(-t*9):0;
            mix[i]+=amp*env*(thump+rough*(shard-body)*Math.min(4,Math.sqrt(750/hz)));
        }
    }
    knock(.004,wood?48:84,wood?.287:.092,.67,4);
    knock(0,wood?143:232,.053,.41,2.7);
    knock(0,1150,.015,.24,3);
    if(wood){
        knock(.048,66,.196,.43,6);
        knock(.13,118,.225,.16,8);
    }
    for(let i=0;i<(wood?72:12);i++){
        const t=rand()**2*length*.81;
        knock(t,210+rand()**2*2210,.006+rand()*.033,(.035+.12*rand())*Math.exp(-3*t/length),2.4);
    }
    // Close chips bounce after the main thump in the short contact clip.
    if(!wood){
        knock(.091,910,.014,.08,3);
        knock(.124,1725,.008,.054,3);
        knock(.182,1170,.012,.042,3);
    }
    const bytes=mix.length*2,buf=Buffer.alloc(44+bytes);
    buf.write('RIFF');buf.writeUInt32LE(bytes+36,4);buf.write('WAVEfmt ',8);
    [16,65537,rate,rate*2,1048578].forEach((x,i)=>buf.writeUInt32LE(x,16+i*4));
    buf.write('data',36);buf.writeUInt32LE(bytes,40);
    let power=0;
    mix.forEach((x,i)=>{
        const y=.87*Math.tanh(.94*x)*Math.min(1,(mix.length-i)/1700);
        buf.writeInt16LE(Math.round(y*32767),44+i*2);power+=y*y;
    });
    console.log(name,length,10*Math.log10(power/mix.length),'dBFS RMS');
    fs.writeFileSync(dir+name+'.wav',buf);
}
render('BriarFracture',1.45,true);
render('BriarContact',.394,false);
