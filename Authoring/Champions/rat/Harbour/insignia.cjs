// Vector stamps for the Daniel overlay. Each cell spans [-1,1] on each axis.
const fs=require('fs'), z=require('zlib')
const {abs,max,min,hypot,sqrt,pow}=Math
function stroke(x,y,width,...path){
 for(let i=2;i<path.length;i+=2){
  const a=path[i-2],b=path[i-1],u=path[i]-a,v=path[i+1]-b
  const t=min(1,max(0,((x-a)*u+(y-b)*v)/(u*u+v*v)))
  if(hypot(x-a-u*t,y-b-v*t)<width)return 1
 }
 return 0
}
function mask(i,x,y){
 const a=abs(x), b=abs(y), d=a+b, r=hypot(x,y)
 const line=(...args)=>stroke(x,y,...args)
 switch(i){
 case 0:return max(0,1-x**4)**2*max(0,1-y**4)**2
 case 1:return +(d<.965)
 case 2:return +(d<.955&&d>.905 || d<.84&&d>.815&&max(a,b)>.5 || d<.88&&max(a,b)>.765)
 case 3:return +(b<.83&&a+.15*b<.96)
 case 4:return max(0,1-r)**2
 case 5:return +(r<.96)
 case 6:return +(r<.96&&r>.89 || r>.8&&r<.835&&b<.5)
 case 7:return +(a+sqrt(b)*.96<.98 || r<.18)
 // Chomp, dive, match and rush
 case 8:return stroke(a,y,.067,.065,-.36,.065,.28,.18,.5,.41,-.19,.065,-.36)
   ||stroke(a,y,.037,.02,-.59,.56,-.34,.62,.02)||stroke(a,y,.04,.54,.28,.34,.51,.02,.63)
 case 9:return stroke(a,y,.06,0,.58,.43,.13)||stroke(a,y,.046,0,.24,.63,-.31)
   || +(a+abs(y+.32)<.26)||stroke(a,y,.035,.27,.53,.68,.36)
 case 10:return line(.072,-.55,.52,.14,-.17)||line(.049,.21,-.24,.28,-.31)
   ||line(.036,.42,-.24,.52,-.39,.38,-.62,.44,-.81)
   ||line(.04,.22,-.42,.13,-.59,.18,-.72)
 case 11:return line(.079,.25,-.73,-.31,.06,.19,-.08,-.24,.7)
   || +(r>.5&&r<.57&&b<.38)|| +(abs(a-.72)+b<.1)
 case 12:return +(abs(y+.57-.64*x*x)<.032&&a<.94)
 case 13:return +(abs(y+.57-.64*x*x)<.105&&a<.94)
 case 14:{
   // Split rays with an empty centre so the incisors stay readable.
   const angle=Math.atan2(y,x), q=angle*6.37+.17*Math.sin(7*angle)
   const sector=Math.round(q), cycle=abs(q-sector)
   const seed=.5+.5*Math.sin(sector*19.73)
   const start=.29+.17*seed, end=.61+.33*Math.cos(sector*3.88)**2
   const u=(r-start)/(end-start)
   return +(u>0&&u<1&&cycle<(1-u)*(.13+.31*seed))
 }
 case 15:return +(d<.96&&d>.76)
 }
}
const n=128,w=n*4,raw=Buffer.alloc((w*4+1)*w)
for(let v=0;v<w;v++)for(let u=0;u<w;u++){
 let j=v*(w*4+1)+u*4+1,m=0
 for(let sy=0;sy<3;sy++)for(let sx=0;sx<3;sx++)
 m+=mask((v>>7)*4+(u>>7),((u%n)+(sx+.5)/3)/64-1,((v%n)+(sy+.5)/3)/64-1)
 raw[j]=raw[j+1]=raw[j+2]=255; raw[j+3]=Math.round(m*255/9)
}
function chunk(name,buf){
 const b=Buffer.alloc(buf.length+12); b.writeUInt32BE(buf.length);b.write(name,4);buf.copy(b,8)
 b.writeUInt32BE(z.crc32(b.subarray(4,-4)),b.length-4);return b
}
const header=Buffer.alloc(13);header.writeUInt32BE(w);header.writeUInt32BE(w,4);header[8]=8;header[9]=6
fs.writeFileSync('Assets/ChudSelect/Champions/rat/Resources/DanielHarbour/Insignia.png',
 Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('IDAT',z.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]))
