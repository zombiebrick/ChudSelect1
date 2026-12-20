// Keep the original portrait. Shade the exposed smile as a closed muzzle
// using neighbouring fur in the existing UV projection.
export function muzzle(m){
 if(m.name!=='Facial projection')return
 m.customProgramCacheKey=()=> 'rat-lip'
 m.onBeforeCompile=sh=>{
  sh.fragmentShader=sh.fragmentShader.replace('#include <map_fragment>',`
   #include <map_fragment>
   vec2 d=vMapUv-vec2(.584,.813);
   float v=d.y+1.36*d.x*d.x;
   float mask=1.-smoothstep(.084,.132,length(vec2(d.x,v*1.92)));
   vec3 hair=texture2D(map,vec2(.402+d.x*.47,.735+v)).rgb;
   float seam=smoothstep(.003,.021,abs(v-.009));
   diffuseColor.rgb=mix(diffuseColor.rgb,hair*vec3(.71,.58,.49)*(.35+seam*.65),mask);
  `)
 }
}
