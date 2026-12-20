// Twin ridges flank a flooded floor. Fade out under the titan and its pads.
const {sin,cos,hypot,exp}=Math
export function ground(x,z){
 const f=Math.min(1,Math.max(0,(hypot(x,z+18)-16)/13))
 const mound=(X,Z,width,depth)=>exp(-(((x-X)/width)**2+((z-Z)/depth)**2))
 return f*f*(3-2*f)*(
   2.48*mound(-32,19,14,21)+2.41*mound(35,6,15,20)+
   1.73*mound(-21,-39,18,11)+1.89*mound(34,-38,11,17)+
   1.47*mound(9,42,19,10)+.13*(1+cos((x+z)*.25))*(1+sin(z*.31-x*.12))
 )
}
