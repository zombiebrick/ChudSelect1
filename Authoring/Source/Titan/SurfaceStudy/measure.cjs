const {execFileSync}=require('child_process'),fs=require('fs');
const f=process.env.LOCALAPPDATA+'/Programs/Stremio/ffmpeg.exe';
const rows=[]
for(const shot of ['entry','close','danger']){
for(let i=0;i<9;i++){
const path='Library/SurfaceTake/'+shot+i+'.png';
if(!fs.existsSync(path)) continue;
const b=execFileSync(f,['-loglevel','error','-i',path,'-f','rawvideo','-pix_fmt','gray','-'],{maxBuffer:4000000});
if(b.length!==1280*720)throw Error('size')
let n=0,s=0,a=0,l=0
// Two fixed strips on either side of Daniel. Avoid the silhouette and HUD.
for(let y=540;y<675;y++)for(let x=395;x<885;x++){
if(x>550&&x<730)continue;
const k=y*1280+x;
const delta=(Math.abs(b[k]-b[k-1])+Math.abs(b[k]-b[k-1280]))/2;
s+=delta;a+=delta>10?1:0;l+=b[k];n++
}
rows.push([shot,i,(s/n).toFixed(2),(100*a/n).toFixed(1),(l/n).toFixed(1)].join(','))
}}
console.log('view,style,mean_step,percent_above_10,mean_gray\n'+rows.join('\n'))

