import * as T from 'three'

// Work in linear light. The camera depth buffer keeps the background lens blur
// off the subject and gives the silhouettes contact shading at close range.
export function makeFinish(renderer,opts,queue){
 const buffer=new T.WebGLRenderTarget(2,2,{
  depthTexture:new T.DepthTexture(2,2),colorSpace:T.SRGBColorSpace,
  depthBuffer:true, samples:renderer.capabilities.maxSamples>=2?2:0
 })
 const size=new T.Vector2()
 const pass=new T.Scene(),eye=new T.OrthographicCamera(-1,1,1,-1,0,1)
 const u={
  pixels:{value:buffer.texture},depthMap:{value:buffer.depthTexture},
  resolution:{value:size},menu:{value:0},distanceToFocus:{value:6.5},
  clip:{value:new T.Vector2(.08,260)}
 }
 const mat=new T.ShaderMaterial({depthTest:false,depthWrite:false,uniforms:u,
 vertexShader:`varying vec2 v; void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}`,
 fragmentShader:`
 varying vec2 v;
 uniform vec2 resolution,clip;
 uniform sampler2D pixels,depthMap;
 uniform float menu,distanceToFocus;
 float zAt(vec2 p){
   float d=texture2D(depthMap,p).x;
   return clip.x*clip.y/(clip.y-(clip.y-clip.x)*d);
 }
 void main(){
   float z=zAt(v),circle=menu*smoothstep(distanceToFocus+2.,distanceToFocus+13.,z);
   vec3 original=texture2D(pixels,v).rgb;
   vec3 col=original;
   float ao=0., weight=1.;
   vec2 dir=vec2(.817,.577);
   float radius=mix(clamp(17./z,1.8,4.),6.5,circle)*resolution.y/780.;
   for(int i=0;i<8;i++){
     dir=mat2(-.73737,.67549,-.67549,-.73737)*dir;
     float t=sqrt((float(i)+.5)/8.);
     vec2 p=v+radius*dir*t/resolution;
     float nz=zAt(p),gap=z-nz;
     float mask=smoothstep(.035,.19,gap)*(1.-smoothstep(.24,1.6,gap));
     ao+=mask;
     float w=step(distanceToFocus+1.6,nz)*circle;
     if(menu>.5)col+=texture2D(pixels,p).rgb*w;
     weight+=w;
   }
   col/=weight;
   col*=1.-min(.46,ao*.1125);
   float lum=dot(col,vec3(.24,.68,.08));
   col=mix(vec3(lum),col,.83);
   col*=mix(vec3(.89,1.01,1.09),vec3(1.12,1.03,.91),smoothstep(.03,.58,lum));
   col=pow(max(col,vec3(.0)),vec3(1.075))*1.064+vec3(.006,.008,.009);
   vec2 offset=v-vec2(.5+.12*menu,.5);
   col*=1.-.44*smoothstep(.085,.58,dot(offset,offset));
   gl_FragColor=vec4(col,1.);
   #include <colorspace_fragment>
 }`})
 pass.add(new T.Mesh(new T.PlaneGeometry(2,2),mat))
 let next=0
 renderer.shadowMap.autoUpdate=false
 return function draw(scene,camera,menu,lite){
  // Compile against the same output color space and shadow settings as the match.
  function prepare(){
   for(const root of queue)renderer.compile(root,camera,scene)
   queue.length=0
  }
  if(lite){prepare();renderer.render(scene,camera);return}
  renderer.getDrawingBufferSize(size)
  if(buffer.width!==size.x||buffer.height!==size.y)buffer.setSize(size.x,size.y)
  const now=performance.now()
  if(now>=next||renderer.shadowMap.needsUpdate){
    renderer.shadowMap.needsUpdate=true
    next=now+32
  }
  u.clip.value.set(camera.near,camera.far)
  u.menu.value=+menu
  u.distanceToFocus.value=menu?camera.position.z-6:6.5
  renderer.setRenderTarget(buffer)
  prepare()
  renderer.render(scene,camera)
  renderer.setRenderTarget(null)
  renderer.render(pass,eye)
 }
}
