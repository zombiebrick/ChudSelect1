// Sunmill Vale. All scenery is generated from a shared seed, including the breakable cover.
import * as T from 'three';

const {PI,cos,sin,abs,pow,min,max} = Math;
const TAU=2*PI, smooth=t=>t*t*(3-2*t);
const clamp=t=>min(1,max(0,t));
const v=(x,y,z)=>new T.Vector3(x,y,z);
const rgb=c=>new T.Color(c);
const lane=z=>3.7 + .42*sin(z*.45)+.22*cos(z*1.04)+.14*sin(z*1.84);
const shore=x=> .66*sin(x*.46) + .28*cos(x*1.27);
const width=x=>3.15+.32*cos(x*.74)+.13*sin(x*1.67);
const beach=(x,z)=>abs(z-shore(x))-width(x);

function canvas(w,h) {
  const c=document.createElement('canvas');
  c.width=w; c.height=h;
  return c.getContext('2d',{willReadFrequently:true});
}
function painter(g,r){
  const oval=(x,y,sx,sy,c,angle=0)=>{
    g.fillStyle=c;g.beginPath();g.ellipse(x,y,sx,sy,angle,0,TAU);g.fill();
  };
  const polygon=(pts,col)=>{
    g.fillStyle=col;g.beginPath();for(let [x,y] of pts) g.lineTo(x,y);g.closePath();g.fill();
  };
  return {oval,polygon};
}

// Broken paving, tiny fallen petals and paint-like flecks all baked once at load.
function meadow(r,L,menu,D ) {
  const W=31+D, H=L+16, scale=D?17:21;
  const g=canvas(2*W*scale,2*H*scale),{oval,polygon}=painter(g,r);
  const rand=(a,b)=>a+(b-a)*r(),pick=p=>p[Math.floor(r()*p.length)];
  g.scale(scale,scale);g.translate(W,H);
  g.fillStyle='#699c39';g.fillRect(-W,-H,2*W,2*H);
  function stroke(x,z,w,d,col){
    polygon([[x-w,z],[x-w*.65,z-d],[x+w,z-.65*d],[x+w*.77,z+.1*d],[x+.12*w,z+d]],col);
  }
  // Sun patches in open meadow, cooler greens under the pines
  for(let i=0;i<(D?6300:3900);i++){
    let x=rand(-W,W),z=rand(-H,H),a=abs(x), t=rand(.22,2.85);
    let c=a>(14+D) || abs(z)>L ? ['#21462e70','#48773d80','#29704e70']:a<9?['#d8d94850','#9dc63267','#cde64448','#92b93474']:['#2c916559','#33884a59','#95bf3977'];
    stroke(x,z,t*1.33,t*.94,pick(c));
  }
   if(D) {
    // Faint outrider tracks leave the centre lane and meet along the bank.
    for(let sign of [-1,1])for(let k of [-1,1]){
      for(let i=0;i<500;i++){
        const t=r(),x=sign*(3+24*sin(t*1.78)+rand(-1.1,1.1)),z=k*(4.5+23*cos(t*1.48)+rand(-1.1,1.1));
        stroke(x,z,rand(.08,.81),rand(.06,.79),pick(['#cf9d586c','#a978464f','#c7a57184','#a08d475a']));
      }
    }
    g.strokeStyle='#b4a377b0';g.lineWidth=.36;g.strokeRect(-34,-36,68,72);
    g.strokeStyle='#60533c80';g.lineWidth=.16;g.strokeRect(-33.65,-35.65,67.3,71.3);
  }
  const path=[[],[]];
  for (let side of [-1,1]){
    for(let z=-H;z<=H+.3;z+=.22)path[side>0?1:0].push([side*(lane(z)+rand(-.19,.19))+.33*cos(z*.65),z]);
  }
  const route=path[0].concat(path[1].reverse());
  if(!menu) {
    g.lineJoin='round';g.lineWidth=1.2;g.strokeStyle='#bfd63c90';
    polygon(route,'#debb74');g.stroke();
    g.lineWidth=.59;g.strokeStyle='#c9b15a';g.stroke();
    g.lineWidth=.24;g.strokeStyle='#dab467';g.stroke();
    g.save();g.clip();
    for(let i=0;i<H*19;i++){
      stroke(rand(-5,5),rand(-H,H),rand(.15,1.37),rand(.12,.62),pick(['#d89e6560','#bf8e4926','#ffe29366','#fff0b941']));
    }
    for(let z=-H;z<H;z+=1.28){
      let pos=-3.9+rand(-.5,.5);
      while(pos<3.45){
        let w=rand(1.05,2.26), h=rand(.85,1.26),x=pos;pos+=w;
        if(r()>.69 || abs(x+w/2)>lane(z)-.5) continue;
        w-=.10;
        const cut=()=>rand(.07,.35),c=pick(['#e6c483','#edd398','#eed195','#eec789','#e6bb7a','#eacb8e']);
        const slab=[[cut(),0],[w-cut(),.03],[w,cut()],[w-.03,h-cut()],[w-cut(),h],[cut(),h],[0,h-cut()],[0,cut()]];
        const face=(dx,dy,col)=>polygon(slab.map(([u,v])=>[x+dx+u,z+v+dy]),col);
        face(.025,.07,'#c79b62');face(-.018,-.045,'#ffe5ac');face(0,0,c);
        if(r()<.24) polygon([[x+w*.78,z+h],[x+w*.65,z+h*.72],[x+w*.64,z+h*.43],[x+w*.58,z+h*.76],[x+w*.7,z+h]],'#c79b62');
      }
    }
    g.restore();
  }
  for(let i=0;i<H*92;i++){
    let x=rand(-21-D,21+D),z=rand(-H,H),d=abs(x)-lane(z),grass=menu||d>rand(-.47,.75);
    const col=grass?pick(['#42612b63','#ecff6449','#d8d93057','#2673376e','#6c9d3257','#ddde418c']):pick(['#eca347a0','#bd854d64','#fff1b89c','#ffe9ae85']);
    for(let k=0,N=rand(2,7);k<N;k++){
      let sz=rand(.03,.19);stroke(x+rand(-.36,.36),z+rand(-.38,.38),sz,sz*rand(.27,.77),col);
    }
  }
  for(let i=0;i<H*30;i++){
    let x=rand(-18-D,18+D),z=rand(-H,H),d=abs(x)-lane(z);
    let t=rand(.03,.12);
    if(abs(d)<.8&&r()<.5) t*=2.2;
    let grass=menu||d>0;
    oval(x,z+.025,t,t*.6,grass?'#39492a65':'#90643895');
    oval(x-.01,z-.02,t*.96,t*.59,pick(grass?['#eed530','#f8eb6f','#ffe8be','#a3bd24']:['#f6dfac','#b98c47','#edd28c']));
  }
  // Gravel and shoals
  for(let i=0;i<1450;i++){
    const x=rand(-W,W), s=rand(.04,.41);
    stroke(x,shore(x)+(r()<.5?1:-1)*(width(x)+rand(-.45,.30)),s*1.58,s*.7,pick(['#e6e287a0','#ffe9b2bf','#93b585c4','#80bb81ae']));
  }
  const texture=new T.CanvasTexture(g.canvas);
  texture.colorSpace=T.SRGBColorSpace;
  texture.anisotropy=2;
  return texture;
}

// One seamless texture supplies mineral grain, mottling and rough bark.
// Pack different scales independently so distant detail can mip-filter cleanly.
function detailMap() {
  const n=256,N=n*n,data=new Uint8Array(N*4),field=new Float32Array(N);
  let seed=8736463;
  for(let i=0;i<N;i++){
    seed=Math.imul(seed,1664525)+1013904223|0;
    field[i]=(seed>>>0)/4294967296;
  }
  const sample=(x,y)=>field[(x&255)+((y&255)<<8)];
  const mix=(a,b,t)=>a+(b-a)*t;
  function noise(x,y,s){
    let i=Math.floor(x/s),j=Math.floor(y/s),a=smooth(x/s-i),b=smooth(y/s-j);
    return mix(mix(sample(i,j),sample(i+1,j),a),mix(sample(i,j+1),sample(i+1,j+1),a),b);
  }
  for(let i=0;i<N;i++){
    let x=i%256,y=i>>8;
    const a=noise(x,y,32),b=noise(x+124,y,16),c=noise(x,y,8),d=noise(x,y,4),e=noise(x,y,2);
    let rough=.22*a+.2*b+.18*c+.16*d+.12*e+.12*field[i];
    data[4*i]=255*clamp(2.25*(rough-.5)+.5);
    data[4*i+1]=255*clamp((.37*d+.34*e+.29*field[i]-.5)*1.47+.5);
    data[4*i+2]=255*clamp(1-6*abs(rough-.43));
    data[4*i+3]=255;
  }
  const tex=new T.DataTexture(data,n,n,T.RGBAFormat);
  tex.wrapS=tex.wrapT=T.RepeatWrapping;
  tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipMapLinearFilter;
  tex.generateMipmaps=true;tex.needsUpdate=true;
  return tex;
}

function leafMap() {
  let seed=97;
  const r=()=>((seed=Math.imul(seed,1664525)+1013904223|0)>>>0)/4294967296;
  const g=canvas(256,256);
  function twig(x,y,dx,dy,n) {
    let ex=x+dx,ey=y+dy;
    g.beginPath();g.moveTo(x,y);g.lineTo(ex,ey);
    g.lineWidth=n?3.8:1.8;g.strokeStyle='#6b533f';g.stroke();
    for(let i=1;i<=9;i++) {
      let u=i*.105,s=i%2===0?-1:1;
      let xx=x+dx*u, yy=y+dy*u,dir=Math.atan2(dy,dx)+s*(.66+r()*.66);
      if(n>0) {
        let d=(.6+r()*.37)*(1-u*.43)*104;
        twig(xx,yy,cos(dir)*d,sin(dir)*d,0);
      } else {
        let w=12+r()*15;
        g.beginPath();g.ellipse(xx+cos(dir)*w*.53,yy+sin(dir)*w*.53,w*.66,w*.26,dir,0,TAU);
        g.fillStyle=['#e7e9b6','#939995','#f8fc94','#c1dd94','#dbe8a8'][Math.floor(r()*5)];
        g.fill();
      }
    }
  }
  twig(128,252,5,-213,1);twig(128,252,-64,-182,1);twig(128,248,67,-170,1);
  const tex=new T.CanvasTexture(g.canvas);tex.colorSpace=T.SRGBColorSpace;
  return tex;
}

// Hand-built panorama of eroded ridges and distant scree slopes. This is
// a seamless layered matte behind the nearer real-time trees and ruins.
function atmosphere(r) {
  const W=3584,H=384,g=canvas(W,H);
  function ridge(k,c1,c2) {
    const col=g.createLinearGradient(0,H*.29,0,H);
    col.addColorStop(0,c1);col.addColorStop(1,c2);
    const heights=new Float32Array(W);
    for(let x=0;x<W;x++){
      let a=x*TAU/W,h=0;
      for(let n=0;n<7;n++) {
        let f=(7+n)*(1<<n);
        h+=(sin(a*f+3*n+k*8.94)+.54*cos(a*(f+3)+n+1.93*k))*(32/(1.90**n));
      }
      h=(h-16*cos(5*a+k))*[1,.81,.51,.27][k];
      heights[x]=Math.floor(H*(.60+.073*k)+h-r()*1.5);
    }
    for(let x=0;x<W;x++){
      let y=heights[x];
      g.fillStyle=col;g.fillRect(x,y,1,H-y);
      if(k<2) {
        let slope=heights[(x+1)%W]-heights[(x+W-1)%W];
        g.fillStyle=slope>0?'#5c71802c':'#ffebcb30';
        g.fillRect(x,y,1,10+r()*19);
        if(y<184&&slope<1) {
          g.fillStyle='#eeeadd88';g.fillRect(x,y,1,r()*(187-y)*.35);
        }
      }else if(x%3===0){
        let h=(r()*17+3)*(k===3?1.66:1);
        for(let t=0;t<h;t+=1.75){
          let w=(t*.21)*(.34+r()*.75);
          g.fillRect(x-w,y-h+t,1+2*w,2.5);
        }
      }
    }
  }
  ridge(0,'#81909a','#b5b7b0');
  ridge(1,'#536272','#aababc');
  ridge(2,'#3e5864','#9fac99');
  ridge(3,'#243538','#9eaead');
  let tex=new T.CanvasTexture(g.canvas);tex.wrapS=T.RepeatWrapping;
  tex.colorSpace=T.SRGBColorSpace;
  return tex;
}

// A tiny mesh builder. Bake the warm top light and cool occlusion at the vertex
// level, so the full forest renders in a handful of unlit batches.
const sun=v(-.49,.79,.36).normalize();
const palette=new Map();
function color(c){
  if(c.isColor) return c;
  if(!palette.has(c)) palette.set(c,rgb(c));
  return palette.get(c);
}
const norm=v(0,0,0), temp=v(0,0,0);
class Art {
  constructor(){ this.p=[];this.c=[];this.w=[]; }
  tri(a,b,c,col,wind=0,light=true){
    this.p.push(...a,...b,...c);
    let l=1;
    if(light) {
      norm.fromArray(b).sub(temp.fromArray(a));
      temp.set(c[0]-a[0],c[1]-a[1],c[2]-a[2]);norm.cross(temp).normalize();
      l=.72+.37*norm.dot(sun)+.19*norm.y;
    }
    for(let n=0;n<3;n++){
      let C=color(Array.isArray(col)? col[n]:col);
      this.c.push(C.r*l,C.g*(l*.88+.12),C.b*(l*.73+.27));
      this.w.push(Array.isArray(wind)?wind[n]:wind);
    }
    return this;
  }
  quad(a,b,c,d,col,wind=0,light=true){
    this.tri(a,b,c,col,wind,light);this.tri(a,c,d,col,wind,light);
    return this;
  }
  // Circular and angular profiles in world Y
  tube(x,y,z,rb,rt,h,col,n=8,dx=0,dz=0,phase=0,wind=0) {
    for(let i=0;i<n;i++){
      let a=i*TAU/n+phase,b=a+TAU/n;
      let p=[x+cos(a)*rb,y,z+sin(a)*rb], q=[x+cos(b)*rb,y,z+sin(b)*rb];
      let t=[x+dx+cos(a)*rt,y+h,z+dz+sin(a)*rt],u=[x+dx+cos(b)*rt,y+h,z+dz+sin(b)*rt];
      this.tri(p,t,q,col,wind);if(rt>0) {
        this.tri(t,u,q,col,wind);
        this.tri(t,[x+dx,y+h,z+dz],u,col,wind);
      }
    }
    return this;
  }
  oval(x,y,z,a,b,c,col,wind=0,detail=0,ang=0) {
    const data=ico[detail], S=sin(ang), C=cos(ang);
    const pt=i=>[x+a*(data[i]*C-data[i+2]*S),y+data[i+1]*b,z+c*(data[i]*S+data[i+2]*C)];
    for(let i=0;i<data.length;i+=9) this.tri(pt(i),pt(i+3),pt(i+6),col,wind);
    return this;
  }
  // Profile built over a line. Used for rails, hand-cut lumber, sails and trim.
  pole(A,B,w,col,d=w) {
    let a=new T.Vector3(...A),b=new T.Vector3(...B),u=b.clone().sub(a).normalize();
    let v0=(abs(u.z)>.9?v(1,0,0):v(0,0,1)).cross(u).normalize();
    let v1=u.clone().cross(v0);v0.multiplyScalar(w/2);v1.multiplyScalar(d/2);
    const ring=p=>[[-1,-1],[1,-1],[1,1],[-1,1]].map(([s,t])=>p.clone().addScaledVector(v0,s).addScaledVector(v1,t).toArray());
    let low=ring(a),hi=ring(b);
    for(let k=0;k<4;k++) this.quad(low[k],low[(k+1)%4],hi[(k+1)%4],hi[k],col);
    this.quad(...hi,col);this.quad(...low.reverse(),col);
    return this;
  }
  spray(x,y,z,azimuth,tilt,w,h,c){
    // Sprays grow along the crown profile. All cards share the parent
    // transform, so broken branches follow the direction of a falling tree.
    if(!this.uvs)this.uvs=[];
    this.uvs.length=this.p.length*2/3;
    const u=cos(azimuth),v=sin(azimuth);
    const roll=.82*sin(azimuth*28.355+tilt*8.6);
    const p=(d,s)=>[x+u*h*cos(tilt)*d-v*w*s,y+h*sin(tilt)*d+w*roll*s,z+v*h*cos(tilt)*d+u*w*s];
    const a=p(0,-.5),b=p(0,.5),d=p(1,-.5),e=p(1,.5);
    this.tri(a,b,e,c,[.04,.04,.15],false).tri(a,e,d,c,[.04,.15,.15],false);
    this.uvs.push(.001,0,1,0,1,1,.001,0,1,1,.001,1);
  }
  geometry(){
    const geo=new T.BufferGeometry();
    geo.setAttribute('position',new T.Float32BufferAttribute(this.p,3));
    geo.setAttribute('color',new T.Float32BufferAttribute(this.c,3));
    geo.setAttribute('sway',new T.Float32BufferAttribute(this.w,1));
    if(this.uvs){
      const uv=new Float32Array(this.p.length*2/3);
      this.uvs.forEach((x,i)=>uv[i]=x);
      geo.setAttribute('tuft',new T.BufferAttribute(uv,2));
    }
    return geo;
  }
}
const ico=[0,1].map(d=>{
  let g=new T.IcosahedronGeometry(1,d),data=g.attributes.position.array;
  g.dispose();return data;
});

// Sky, haze, leaves, ground, water and beacon palettes by expedition stage.
const climates=[
  [0xd4d4df,0xacc4cc,0x6db65b,0x908575,0x529b8b,0x82fff6],
  [0xffebbc,0xc5a18b,0xe39b35,0xac7032,0x99976b,0xffe589],
  [0x995da8,0x8576ac,0xbb52a0,0x745487,0x8751bf,0xe89eff],
  [0xa2cffc,0xc3d3e5,0xaed2eb,0xb7bec2,0x73bbd9,0xeaffff],
  [0x9c613c,0xb26747,0x9e4026,0x522d20,0xf56b23,0xffba5e],
  [0x5699a1,0x658c92,0x3b8168,0x435a49,0x329976,0x73ffb3],
  [0xf49c67,0xd69a60,0xbaa458,0xb4834f,0xd2b16e,0xffdc83],
  [0x514d97,0x595f91,0x4c6b95,0x392755,0x4d53d3,0x8ffcff],
  [0x853353,0x9a6971,0xc52933,0x4d2632,0xad3548,0xff8387],
  [0x451928,0x672e37,0x852a14,0x291922,0xff4304,0xff713a],
  [0x474d9d,0x536389,0x287479,0x44507d,0x325794,0x72faff]
];
export function createValley(scene,mode='duel',level=1,opts={}){
  const hub=mode==='hub',coop=mode==='coop';
  const stage=hub?11:coop?max(1,min(10,Math.trunc(level)||1)):0;
  const climate=stage?climates[stage-1]:null;
  const tone=i=>climate?'vec3('+rgb(climate[i]).toArray().map(u=>u.toFixed(4)).join(',')+')':'vec3(1.)';
  const frost=stage===4, inferno=stage===10||stage===5;
  let seed=6016733+stage*21023+(0);
  const r=()=>((seed=Math.imul(seed,1664525)+1013904223|0)>>>0)/4294967296;
  const pick=p=>p[Math.floor(r()*p.length)],range=(a,b)=>a+(b-a)*r();
  const menu=mode==='menu',D=menu||hub||mode==='siege'?0:18;
  const L=mode==='siege'?112:menu||hub?18:36,X=16+D;
  const group=new T.Group(),time={value:0},prevFog=scene.fog;
  group.name='Sunmill Vale';
  scene.add(group);
  const fog=scene.fog=new T.FogExp2(climate?.[1]??0xaab9bf,hub?.031:menu?.0185:.0175);
  const add=(mesh,x=0,y=0,z=0)=>{group.add(mesh);mesh.position.set(x,y,z);return mesh;};
  const surface=(geo,mat,x,y,z)=>add(new T.Mesh(geo,mat),x,y,z);
  const plane=(w,h,mat,y)=>{let m=surface(new T.PlaneGeometry(w,h),mat,0,y,0);m.rotation.x=-PI/2;return m;};
  const terrainTex=meadow(r,L,menu,D ), cloudTex=atmosphere(r), grit=detailMap(), twigs=leafMap();
  const ground=plane(62+2*D,(L+16)*2,new T.MeshLambertMaterial({map:terrainTex}),0);
  ground.receiveShadow=true;
  ground.material.customProgramCacheKey=()=>"valley-earth-"+L+'-'+stage;
  ground.material.onBeforeCompile=shader=>{
    shader.uniforms.grit={value:grit};
    shader.fragmentShader='uniform sampler2D grit;\n'+shader.fragmentShader.replace('#include <map_fragment>',`
      #include <map_fragment>
      vec2 q=vMapUv*vec2(${62+2*D}.,${(L+16)*2}.);
      vec3 flecks=texture2D(grit,q*.43).rgb;
      vec3 mottle=texture2D(grit,q*.103).rgb;
      vec3 stains=texture2D(grit,q*.033).rgb;
      vec3 groundColor=diffuseColor.rgb;
      float soil=smoothstep(.0,.16,groundColor.r-groundColor.g+.04);
      vec3 grassTone=groundColor*vec3(.30,.39,.51)+vec3(.009,.015,.021);
      vec3 dryEarth=groundColor*vec3(.38,.48,.66)+vec3(.011,.012,.018);
      float dust=smoothstep(.51,.82,stains.r*.54+mottle.r*.46);
      vec3 base=mix(grassTone,dryEarth,soil);
      base=mix(base,vec3(.172,.126,.081),dust*.66);
      float grain=.29+.49*mottle.r+.61*flecks.g+.4*flecks.r;
      float ridge=(flecks.b-.5)*.17+(mottle.b-.5)*.18;
      float pits=smoothstep(.12,.26,flecks.g+mottle.g*.26);
      vec3 streak=texture2D(grit,q*vec2(.179,.047)).rgb;
      float road=abs(q.x-${31+D}.);
      float ruts=1.-smoothstep(.09,.38,abs(road-1.68+.33*(stains.r-.5)+.18*flecks.g));
      base*=1.-ruts*.41*soil*(.27+streak.r);
      float canopy=smoothstep(${D?17:4}.,${D?32:12}.,road);
      float shade=(.61+stains.r*.54)*mix(1.,.24+smoothstep(.32,.74,stains.r+.18*mottle.r)*.64,canopy);
      shade*=.86+.27*streak.r+.17*(flecks.g-.5);
      base+=vec3(.048,.036,.021)*smoothstep(.76,.96,flecks.g)*soil;
      vec3 gravel=texture2D(grit,q*.72).rgb;
      base*=.76+.37*gravel.g+.088*gravel.b;
      ${stage?`
        float value=dot(base,vec3(.25,.65,.10));
        base=mix(base,${tone(3)}*(.36+value*3.),${frost?'.91':'.61'});
        ${frost?'base+=vec3(.06,.08,.1)*stains.r;':''}
        ${hub?'base*=vec3(.43,.56,.84);':''}
      `:''}
      diffuseColor.rgb=base*(grain+ridge)*shade*(.63+.37*pits);
    `);
  };
  const sky=surface(new T.SphereGeometry(1,32,16),new T.ShaderMaterial({
    uniforms:{clouds:{value:cloudTex},grain:{value:grit},time},side:T.BackSide,depthWrite:false,
    vertexShader:`
      varying vec3 ray;
      void main(){
        ray=position;
        vec4 p=projectionMatrix*vec4(mat3(viewMatrix)*ray,1.);
        gl_Position=p.xyww;
      }`,
    fragmentShader:`
      varying vec3 ray;
      uniform sampler2D clouds;uniform sampler2D grain;
      uniform float time;
      void main(){
        vec3 d=normalize(ray);
        float h=clamp(d.y,0.,1.);
        vec3 s=normalize(vec3(-.31,.224,-.92));
        float glow=max(dot(s,d),0.);
        vec3 sky=mix(vec3(.62,.66,.63),vec3(.05,.13,.24),smoothstep(-.13,.47,h));
        vec2 q=d.xz/(h+.14)*.075;
        float a=texture2D(grain,q+vec2(.002*time,0.)).r;
        float b=texture2D(grain,q*2.71+vec2(.18,.002*time)).r;
        float f=texture2D(grain,q*7.85+vec2(.003*time,.18)).r;
        float cover=.57*a+.31*b+.12*f;
        float cumulus=smoothstep(.12,.54,cover);
        float bright=pow(glow,16.);
        float rim=clamp(1.0-abs(cover-.4)*5.,0.,1.);
        vec3 cloud=mix(vec3(.49,.51,.48),vec3(.046,.081,.14),smoothstep(.24,.81,cover));
        cloud+=vec3(.49,.31,.17)*rim*bright;
        sky+=vec3(1.14,.70,.34)*bright;
        sky=mix(sky,cloud,cumulus*.92);
        sky+=vec3(1.7,1.31,.82)*(pow(glow,155.)*.53+smoothstep(.9994,.9999,glow))*(1.0-.84*cumulus);
        sky=mix(vec3(.48,.46,.39),sky,smoothstep(-.05,.14,h));
        vec4 ridge=texture2D(clouds,vec2(atan(d.z,d.x)/6.28318+.5,h*3.04));
        vec3 slopes=ridge.rgb+vec3(.064,.035,.017)*bright;
        sky=mix(sky,slopes,ridge.a);
        ${stage?`
          sky*=.095+${tone(0)}*1.25;
          sky+=pow(glow,31.)*${tone(5)}*.29;
          float horizon=1.-smoothstep(0.,.22,h);
          sky=mix(sky,${tone(1)},horizon*.58);
          ${hub||stage===8?`
            float star=step(.994,fract(52.982*fract(dot(floor(d*670.),vec3(.063,.098,.37)))));
            sky+=star*smoothstep(.11,.32,h)*.83;
            sky+=vec3(.065,.28,.29)*pow(1.-abs(cos(d.x*7.3+h*9.+time*.12)),5.)*h;
          `:''}
        `:''}
        gl_FragColor=vec4(sky,1.);
        #include <colorspace_fragment>
      }`
  }));
  sky.frustumCulled=false; sky.renderOrder=1000;

  // Foam filaments advect at two speeds. Narrow strands flash where the ripples cross.
  plane(62+2*D,10,new T.ShaderMaterial({
    uniforms:{time, grit:{value:grit}, fogColor:{value:fog.color},density:{value:fog.density}},depthWrite:true,
    vertexShader:`
      varying vec3 wp;
      void main(){
        vec4 p=modelMatrix*vec4(position,1.);
        wp=p.xyz;
        gl_Position=projectionMatrix*viewMatrix*p;
      }`,
    fragmentShader:`
      varying vec3 wp;
      uniform float time;
      uniform vec3 fogColor;
      uniform float density;uniform sampler2D grit;
      float wave(vec2 p){
        return sin(p.x*2.7+sin(p.y*1.25))*.39
              +sin(p.y*3.33+p.x*.74+sin(p.x*4.34+p.y*1.22))*.39
              +sin(p.y*5.57+p.x*2.28)*.22;
      }
      void main(){
        float x=wp.x,z=wp.z,t=time;
        float center=.66*sin(x*.46)+.28*cos(x*1.27);
        float w=3.15+.32*cos(x*.74)+.13*sin(x*1.67);
        float shore=w-abs(z-center);
        float wavelet=wave(vec2(x*.88-t*.61,z*2.4));
        float edge=shore+wavelet*.15;
        if(edge<0.)discard;
        float b=wave(vec2(x*.61-t*1.35,z*3.4+wavelet*.29));
        float c=wave(vec2(x*1.75-t*1.15,z*8.4+wavelet*.54));
        float foam=smoothstep(.61,.78,b+.2*c);
        float dart=smoothstep(.57,.77,c)*smoothstep(.21,.57,b);
        float light=smoothstep(.16,.33,wavelet+b*.3)*.15+.14*wavelet;
        float depth=clamp(smoothstep(-.18,2.8,shore)*(.66+smoothstep(3.,13.,abs(x))*.5)-light,0.,1.);
        vec3 n=texture2D(grit,vec2(x*.08-t*.11,z*.48+b*.015)).rgb;
        vec3 tint=mix(vec3(.134,.36,.29),vec3(.019,.109,.136),depth);
        tint*=.74+n.r*.54;
        float treeReflection=1.-smoothstep(.0,1.82,edge+b*.28+n.r*.24);
        tint=mix(tint,vec3(.035,.147,.108)+n.r*vec3(.11,.16,.07),treeReflection*.64);
        float fres=pow(1.-clamp(normalize(cameraPosition-wp).y,0.,1.),3.);
        tint=mix(tint,vec3(.36,.58,.69),fres*.57);
        tint+=smoothstep(.69,.85,n.g+.2*b)*vec3(.21,.26,.2);
        tint+=vec3(.115,.151,.18)*foam;
        tint+=vec3(.8,1.,1.)*dart;
        tint=mix(tint,vec3(.67,.89,.81),1.-smoothstep(.033,.084,edge+.13*n.g));
        ${stage?`
          tint=mix(tint,${tone(4)}*(.47+light+.42*n.r+.41*b),.71);
          ${inferno?'tint+=vec3(1.,.24,.01)*smoothstep(.58,.81,n.b+b*.31);':''}
          ${frost?'tint+=vec3(.21,.34,.39)*smoothstep(.52,.77,n.r);':''}
        `:''}
        float mist=length(cameraPosition-wp)*density;
        gl_FragColor=vec4(mix(tint,fogColor,1.-exp(-mist*mist)),1.);
        #include <colorspace_fragment>
      }`
  }),.009);

  // Wind is shared between the blades, the tree crowns and the pennants.
  function landscape(clip,wind,leaf=false) {
    const mat=new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide});
    mat.customProgramCacheKey=()=>`vale-${clip}-${wind}-${leaf}-${stage}`;
    mat.onBeforeCompile=s=>{
      s.uniforms.valeClock=time;s.uniforms.grit={value:grit};
      s.vertexShader='attribute float sway; uniform float valeClock; varying vec3 off; varying vec3 pLocal;\n'+s.vertexShader.replace('#include <begin_vertex>',`
        #include <begin_vertex>
        vec4 world=vec4(position,1.);
        #ifdef USE_INSTANCING
          world=instanceMatrix*world;
        #endif
        world=modelMatrix*world;
        off=world.xyz-cameraPosition;pLocal=position;
        ${wind?`
        float gust=sin(world.x*1.27+world.z*.82-valeClock*1.87)*.63+sin(world.x*.32+world.z*1.96-valeClock*3.32)*.37;
        transformed.x+=sway*gust;
        transformed.z+=sway*.46*gust;`:''}
      `);
      s.fragmentShader='varying vec3 pLocal; uniform sampler2D grit;\n'+s.fragmentShader.replace('#include <color_fragment>',`
        #include <color_fragment>
        vec3 c=diffuseColor.rgb;
        float leaves=smoothstep(.0,.11,c.g-c.b+.015)*smoothstep(-.1,.16,c.g-c.r+.12);
        float bark=(1.-leaves)*smoothstep(.015,.16,c.r-c.g)*smoothstep(.0,.23,.39-c.r);
        vec2 uvDetail=vec2(pLocal.x+.37*pLocal.z,pLocal.y-.46*pLocal.z);
        vec3 grain=texture2D(grit,uvDetail*mix(vec2(.24),vec2(.75,.105),bark)).rgb;
        vec3 cover=texture2D(grit,vec2(pLocal.z-.32*pLocal.x,pLocal.y+.5*pLocal.x)*.097).rgb;
        float lum=dot(c,vec3(.21,.71,.08));
        c=mix(c,vec3(lum),.13);
        c*=mix(vec3(.89,.84,.78),vec3(.74,.79,.76),leaves);
        c+=vec3(.002,.009,.015)*leaves;
        float mottled=.26+grain.r*.76+cover.r*.56+grain.g*.16;
        float crevice=grain.b*.19+smoothstep(.09,.23,grain.g)*.22;
        float shade=mix(.91,mottled+crevice-.31,clamp(leaves+bark,.64,1.));
        ${stage?`
          float lit=dot(c,vec3(.23,.65,.12));
          c=mix(c,${tone(2)}*(.13+lit*1.9),${leaf?'.87':'.72*leaves'});
          ${hub?'c*=vec3(.39,.56,.85);':''}
          ${frost?'c+=vec3(.23,.31,.41)*smoothstep(.39,.78,cover.r);':''}
        `:''}
        diffuseColor.rgb=c*shade;
      `);
      if(leaf) {
        s.uniforms.twigs={value:twigs};
        s.vertexShader='attribute vec2 tuft; varying vec2 twig;\n'+s.vertexShader.replace('pLocal=position;', 'pLocal=position;twig=tuft;');
        s.fragmentShader='uniform sampler2D twigs;varying vec2 twig;\n'+s.fragmentShader.replace('#include <color_fragment>',`
          #include <color_fragment>
          if(twig.x>0.){
            vec4 leaf=texture2D(twigs,twig);
            if(leaf.a<.30)discard;
            diffuseColor.rgb*=leaf.rgb*(1.18/max(leaf.a,.38));
          }`);
      }
      if(clip) s.fragmentShader='varying vec3 off;\n'+s.fragmentShader.replace('#include <clipping_planes_fragment>',`
        #include <clipping_planes_fragment>
        if(dot(off,off)<60.0) {
          float d=length(off);
          float grain=fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.005837))));
          if(d<5.55+grain*1.87)discard;
        }
      `);
    };
    return mat;
  }
  let objects=landscape(!menu,false),foliage=landscape(!menu,true),flowers=landscape(false,true),brush=landscape(!menu,true,true);
  const shape=(art,mat=objects,...args)=>surface(art.geometry(),mat,...args);
  const far=new Art(),decor=new Art();
  // Cascades at both ends of the ford.
  const falls=[];
  for(let side of [-1,1]){
    const x=side*(26+D);
    for(let i=-5;i<=5;i++){
      let h=range(2.8,7.3),j=x+range(-1.2,1.2);
      far.tube(j,-3,i*2,3.12,2.41,h+3,0x394242,7,.15,0,.33);
      far.oval(j,h,i*2,2.67,.87,2.62,0x344232,0,1);
    }
    let cascade=new Art();
    for(let i=0;i<16;i++){
      let z=(i-8)*.54,j=side*(D+range(21.88,22.53));
      let c=pick([0x8faeaa,0x729392,0xb8ccce,0x90a9a7]);
      cascade.quad([j,-.2,z],[j,5,z],[j+side*.28,5,z+.74],[j+side*.28,0,z+.74],c,0,false);
      cascade.oval(j,5,z,.65,.58,.45,c);
      cascade.oval(j-side*.3,.28,z,1.1,.65,.87,0xd4fff8,.2);
    }
    falls.push(shape(cascade,foliage));
  }
  shape(far);

  // The remains of a timber watchtower stand on crumbling stone footings.
  function ruin(x,z,scale,angle){
    const frame=new Art(),wood=[0x543d2b,0x35261d,0x6b4b30,0x423326],stone=[0x69655c,0x636762,0x535048,0x394141];
    const beam=(a,b,w=.19,d=w)=>frame.pole(a,b,w,pick(wood),d);
    // Staggered slumped blocks, broken arch and a dark door opening
    for(let layer=0;layer<12;layer++) {
      const y=layer*.44-.13;
      for(let j=0;j<13;j++){
        let a=(j+(layer%2)*.5)*TAU/13,b=a+TAU/13;
        if(layer>6+2*sin(a+1)+2*r())continue;
        if(sin(a)>.75&&layer<5)continue;
        let w=2.34-.02*layer;
        frame.pole([w*cos(a),y,w*sin(a)],[w*cos(b),y,w*sin(b)],.43,pick(stone),.52);
      }
    }
    for(let i=0;i<4;i++) {
      let x=i%2===0?-1.54:1.54,z=i<2?-1.61:1.61,h=range(8.3,9.45)-(i===3?1:0);
      beam([x,0,z],[x+.18,h,z],.32);
      beam([x,.72,z],[x*1.32,4.22,z*1.29],.21);
      beam([x*1.32,4.32,z*1.31],[-x*1.32,4.32,z*1.31],.31);
      beam([x*1.32,4.32,z*1.31],[x*1.32,4.32,-z*1.31],.31);
      beam([x,4.43,z],[-x,7.44,z]);
      beam([x,7.44,z],[x,4.35,-z]);
      beam([x,7.44,z],[-x,7.44,z],.29);
    }
    // Damaged gallery floor and remnants of the upper balustrade
    for(let j=0;j<18;j++) {
      let x=j*.27-2.28;
      if(r()>.19)beam([x,4.57,-2.11],[x,4.56,2.91-r()*.46],.265,.12);
      if(j%3===0)beam([x,4.57,2.26],[x,range(5.12,5.96),2.28],.087);
    }
    beam([-2.32,5.74,2.27],[.79,5.41,2.31],.14);
    for(let side of [-1,1]){
      for(let z of [-1.76,0,1.82])beam([side*2.38,7.54,z],[.36,9.87,z],.25);
      for(let i=0;i<15;i++){
        if(r()>.66)continue;
        let z=i*.29-2.22;
        beam([side*range(1.68,2.52),7.52,z],[.36,9.96,z],.13,.27);
      }
      for(let i=0;i<8;i++)beam([side*1.76,4.6,-1.52+i*.37],[side*1.76,range(5.18,6.33),-1.52+i*.37],.14,.36);
    }
    beam([.36,9.94,-2.58],[.36,9.94,2.65],.22);
    beam([-.8,5.76,1.83],[-.8,11.51,1.82],.14);
    // Faded, torn garnet hanging
    for(let i=0;i<9;i++){
      let l=-.74+i*.14,y=11.32-i*.054;
      frame.quad([l,y,1.79],[l+.145,y-.055,1.79],[l+.145,y-range(.51,1.1),1.83],[l,y-.88,1.83],0x773737,.14,false);
    }
    const m=shape(frame,foliage,x,0,z);m.scale.setScalar(scale);m.rotation.y=angle;
  }
  ruin(menu?10.1:12,-L-5,menu?.83:1.03,-.41);
  ruin(-12,L+5,1.12,PI-.37);
  if(L>30){ruin(24+D,19,1.23,-.95);ruin(-24-D,-19,1.13,2.21);}

  const templates=[],breakable=[],spots=[],extras=[],ticks=[];
  // Sanctuary floor inlaid in the ford. All inlays stay below unit shadows.
  function sanctum(radius,x,z,accent){
    const g=canvas(1024,1024),gold='#cc9954',light='#'+accent.toString(16).padStart(6,'0');
    g.translate(512,512);g.fillStyle='#1b1f30';g.fillRect(-512,-512,1024,1024);
    const arc=(radius,start,end,width,c)=>{
      g.beginPath();g.arc(0,0,radius,start,end);g.lineWidth=width;g.strokeStyle=c;g.stroke();
    };
    for(let i=0;i<11;i++){
      let n=8+i*3;
      for(let j=0;j<n;j++){
        const a=j*TAU/n+.34*i;
        arc(23+i*46,a+.003,a+TAU/n-.003,44,pick(['#3e485a','#424d5c','#435066','#364458','#535664']));
      }
    }
    for(let j=0;j<42000;j++){
      g.fillStyle=j%2?'#ffffff0b':'#0307191c';
      g.fillRect(range(-510,510),range(-510,510),range(1,5),range(1,4));
    }
    for(let i of [97,163,198,346,352,416,456,489,504])arc(i,0,TAU,i%2===0?3:6,gold);
    for(let j=0;j<24;j++){
      g.rotate(TAU/24);
      let c=j%3?gold:light;
      arc(471,.018,TAU/24-.018,6,c);
      g.beginPath();g.moveTo(0,362);g.lineTo(15,386);g.lineTo(0,406);g.lineTo(-15,386);g.closePath();
      g.fillStyle=c;g.fill();
      if(j%3===0){
        g.beginPath();g.moveTo(0,319);g.lineTo(48,118);g.lineTo(0,78);g.lineTo(-48,118);g.closePath();
        g.fillStyle='#22304c';g.fill();g.lineWidth=4;g.strokeStyle=gold;g.stroke();
        g.beginPath();g.moveTo(0,295);g.lineTo(0,116);g.lineWidth=3;g.strokeStyle=light;g.stroke();
      }
    }
    arc(63,0,TAU,4,light);
    for(let i=0;i<4;i++){g.rotate(PI/2);arc(40,-.52,.52,7,gold);}
    const tex=new T.CanvasTexture(g.canvas);tex.colorSpace=T.SRGBColorSpace;tex.anisotropy=2;extras.push(tex);
    const mat=new T.MeshLambertMaterial({map:tex,emissive:0x141322});
    const disc=surface(new T.CircleGeometry(radius,96),mat,x,.019,z);
    disc.rotation.x=-PI/2;disc.receiveShadow=true;
    const ring=surface(new T.RingGeometry(radius*.975,radius*.984,96),new T.MeshBasicMaterial({color:accent}),x,.023,z);
    ring.rotation.x=-PI/2;
  }
  function realms() {
    const acid=climate[5],gold=0xbd8542,bronze=0x664a36,iron=0x2b3340;
    const slate=[0x424859,0x4c5060,0x494857,0x37394b];
    const frame=new Art(), lights=new Art(), gems=new Art();
    const glowMaterial=new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide});
    const flareMap=canvas(96,96),gradient=flareMap.createRadialGradient(48,48,0,48,48,48);
    gradient.addColorStop(0,'#ffffffee');gradient.addColorStop(.24,'#ffffff63');
    gradient.addColorStop(1,'#ffffff00');flareMap.fillStyle=gradient;flareMap.fillRect(0,0,96,96);
    const map=new T.CanvasTexture(flareMap.canvas);extras.push(map);
    const halos=[];
    const flare=(x,y,z,size,c)=>{
      const m=new T.SpriteMaterial({map,color:c,blending:T.AdditiveBlending,transparent:true,depthWrite:false});
      let obj=add(new T.Sprite(m),x,y,z);
      obj.scale.set(size,size,1);halos.push(obj);
    };
    // Faceted watch fires, stacked masonry and beaten-bronze filigree.
    function monument(x,z,h,seed){
      const color=seed%2&&hub?0xffaf52:acid;
      const n=5+seed%4;
      frame.tube(x,-.18,z,1.45,1.12,.82,iron,8)
        .tube(x,.58,z,1.14,1.08,.13,gold,8);
      for(let j=0;j<n;j++){
        let y=.71+h*j/n,w=.96-.34*j/n;
        frame.tube(x,y,z,w,w-.041,h/n-.012,pick(slate),8,.014,.018,.02*sin(j*2));
        if(j%3===0)frame.tube(x,y,z,w+.061,w+.077,.099,bronze,8);
      }
      frame.tube(x,h+.68,z,.72,.95,.38,gold,8).tube(x,h+1.06,z,.91,.66,.29,iron,8);
      for(let j=0;j<4;j++){
        const a=j*PI/2;
        const point=(w,y)=>[x+w*cos(a),y,z+w*sin(a)];
        frame.pole(point(.9,h+1),point(.63,h+2.22),.14,gold);
        lights.pole(point(.97,.86),point(.69,h+.59),.041,color);
      }
      lights.oval(x,h+1.65,z,.41,.61,.41,color);
      if(hub||seed%2===0)flare(x,h+1.67,z,3.2,color);
    }
    if(hub){
      sanctum(11.92,0,0,acid);
      for(let i=0;i<10;i++){
        let a=(i+.5)*TAU/10,x=sin(a)*14.05,z=cos(a)*14.05;
        monument(x,z,i%2===0?2.12:3.29,i);
      }
      // Luminous gate above the northern channel, outside the central spawn.
      const cy=4.12,cz=-14.2;
      const p=(a,r,d)=>[r*cos(a),cy+r*sin(a),cz+d];
      for(let j=0;j<32;j++){
        let a=j*TAU/32,b=a+TAU/32;
        frame.pole(p(a,3.93,0),p(b,3.93,0),.89,pick(slate),.88);
        frame.pole(p(a,4.44,.02),p(b,4.44,.02),.13,gold);
        frame.pole(p(a,3.47,.26),p(b,3.47,.26),.13,gold);
        lights.pole(p(a,3.57,.46),p(b,3.57,.46),.059,acid);
        lights.pole(p(a,4.16,.47),p(a+.085,4.16,.47),.061,acid);
        if(j%4===0){
          frame.pole(p(a,4.33,0),p(a,5.14,0),.49,bronze);
          lights.oval(...p(a,4.94,.16),.19,.31,.19,acid);
        }
      }
      for(let dir of [-1,1]){
        frame.tube(dir*4,-.03,cz,1.31,.97,1.57,iron,8);
        for(let k=0;k<5;k++)frame.tube(dir*4,1.49+.65*k,cz,1-.07*k,.94-.07*k,.63,pick(slate),8);
        let x=dir*6.2;
        frame.tube(x,-.1,cz,.27,.13,7.88,bronze,7);
        frame.pole([x-1.21,7.24,cz],[x+1.21,7.24,cz],.13,gold);
        lights.oval(x,7.87,cz,.21,.36,.21,acid);
        for(let k=0;k<13;k++){
          let a=x-1.04+k*.16,b=a+.16;
          const Y=u=>3.36+abs(u-x)*1.21;
          frame.quad([a,7.18,cz+.18],[b,7.18,cz+.18],[b,Y(b),cz+.18],[a,Y(a),cz+.18],
            k===0||k===12?gold:0x62294a,.18,false);
        }
      }
      const vortex=surface(new T.CircleGeometry(3.47,96),new T.ShaderMaterial({
        side:T.DoubleSide,uniforms:{time,noise:{value:grit}},
        vertexShader:`varying vec2 p;void main(){p=uv*2.-1.;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
        fragmentShader:`
          varying vec2 p;uniform float time;uniform sampler2D noise;
          void main(){
            float r=length(p),a=atan(p.y,p.x)-r*4.+time*.47;
            vec2 q=vec2(cos(a),sin(a))*r;
            float gas=texture2D(noise,q*.35+time*.021).r;
            float rush=texture2D(noise,q*.15+gas*.08).g;
            float glow=pow(r,5.)*(.34+gas+.3*sin(r*50.-time*5.));
            vec3 c=vec3(.014,.013,.071)+vec3(.12,.063,.38)*rush+.44*gas*gas*vec3(.07,.61,1.);
            c+=glow*vec3(.21,1.39,1.84)+vec3(.47,.73,1.)*pow(max(0.,1.-r),9.);
            c+=step(.955,rush)*vec3(2.);
            gl_FragColor=vec4(c,1.);
            #include <colorspace_fragment>
          }`
      }),0,cy,cz);
      for(let i=0;i<7;i++){
        let a=PI*i/6;
        flare(...p(a,3.37,.56),2.35,acid);
      }
      // Catenary strands of warm hanging lanterns.
      for(let dir of [-1,1]){
        const chain=u=>[dir*(6.2+8.11*u),7.25-u*1.23-2.17*sin(PI*u),cz+14.03*u];
        for(let j=0;j<14;j++){
          frame.pole(chain(j/14),chain((j+1)/14),.046,bronze);
          const [x,y,z]=chain(j/14);
          lights.oval(x,y-.29,z,.184,.24,.184,0xffb455);
          frame.tube(x,y-.14,z,.226,.13,.13,gold,7);
          if(j%3===0)flare(x,y-.27,z,1.43,0xff8620);
        }
      }
    }else{
      // Every stage changes the forest, sky, weather, ford and shrine layout.
      let count=6+stage;
      for(let i=0;i<count;i++){
        let q=(i+.47)*TAU/count,d=27.44+sin(i*2.3+stage)*3.28;
        const x=sin(q)*d,z=cos(q)*d;
        if(abs(x)<6)continue;
        monument(x,z,range(2.34,5.61)+stage*.24,i);
        if(i%3===0)monument(x*1.13,z*1.13,range(.79,2.76),i+1);
      }
      if(stage%2===0)sanctum(8.76,0,-13,acid);
      for(let i=0;i<stage;i++){
        let a=(i-(stage-1)/2)*.184, x=sin(a)*20,z=-cos(a)*20;
        gems.tube(x,7,z,.037,.53,.85,acid,5).tube(x,7.85,z,.53,0,.87,acid,5);
      }
      const m=shape(gems,glowMaterial);
      ticks.push(t=>m.position.y=.37*sin(t*1.23));
    }
    shape(frame,foliage);shape(lights,glowMaterial);
    ticks.push(t=>halos.forEach((h,i)=>h.material.opacity=.61+.09*sin(t*3.15+i*.32)+.06*cos(7.41*t+i)));
  }
  if(stage)realms();
  // Six oversized roadside follies give the outer loops distinct silhouettes.
  

  const tmp=new T.Object3D();
  function prefab(art,mat,hit=0,h=0,shadow=0){
    const batch={geo:art.geometry(),mat,data:[],mesh:null};
    templates.push(batch);
    return (x,z,s=1,c=0xffffff,y=0,angle=r()*TAU)=>{
      const ref={batch,i:batch.data.length,x,z,y,s,angle,c,h:h*s,hit:hit*s};
      batch.data.push(ref);
      if(hit&&abs(x)<=21+D&&abs(z)<L+5) breakable.push(ref);
      if(shadow&&abs(x)<24+D&&abs(z)<L+10){ref.shadow=spots.length;spots.push([x,z,s*shadow]);}
      return ref;
    };
  }
  // Tall pines with a twisting leader and overlapping drooping boughs.
  const pineArt=new Art().tube(0,-.14,0,.32,.069,7.66,0x412f27,8,.17,.12);
  for(let i=0;i<11;i++){
    let y=1.44+i*.56;
    for(let j=0;j<8;j++){
      const a=(j+.3*r())*TAU/8+2.4*i,w=(2.72-.17*i)*range(.68,1.16);
      let h=y+range(-.28,.31),c=pick([0x203f37,0x294536,0x3e5d31,0x406033,0x355835]);
      let u=cos(a),v=sin(a),x=.12*u,z=.12*v,tilt=range(-.61,-.16)+.057*i;
      if(j%3===0)pineArt.tri([0,h-.09,0],[x+u*w*.9,h+w*sin(tilt),z+v*w*.9],[0,h+.09,0],0x423126,.023);
      pineArt.spray(x,h,z,a,tilt,1.52-.075*i,w*1.19,c);
      pineArt.spray(x,h-.18,z,a+.08,tilt+.42,.94,w*.94,0x4c7138);
    }
  }
  for(let i=0;i<8;i++)pineArt.spray(.05,6.82,.04,i*2.4,range(.66,1.55),.75,range(.81,1.37),0x617540);
  const pine=prefab(pineArt,brush,.84,4.45,2.96);
  const oakArt=new Art().tube(0,-.09,0,.49,.37,1.74,0x453227,9,.19,0)
    .tube(.19,1.53,0,.39,.21,2.65,0x604731,8,-.41,-.27);
  // Fine forks add character to the silhouettes, especially when backlit.
  for(let i=0;i<8;i++){
    let a=i*TAU/8, x=cos(a),z=sin(a),h=range(3.58,5.27),w=range(1.34,2.03);
    let o=range(1.59,2.53),mid=[.76*x,o+.77,.75*z],tip=[x*w,h,z*w];
    oakArt.tube(x*.81,-.18,z*.81,.31,.17,.83,0x4a392b,4,-.63*x,-.63*z)
          .tube(.05,o,0,.22,.146,.86,0x47352a,5,.74*x,.74*z)
          .pole(mid,tip,.19,0x3d2e23)
          .pole(mid,[x*w*1.24,h-.55,z*w*.72],.08,0x423326);
    for(let j=0;j<4;j++){
      let b=a+range(-1.01,1.01);
      const end=[tip[0]+cos(b)*.87,tip[1]+range(.29,1.36),tip[2]+sin(b)*.87];
      oakArt.pole(tip,end,.074,0x392b23);
      for(let n=0;n<4;n++){
        const tint=pick([0x667538,0x416132,0x759146,0x7f893e,0x596e28]);
        oakArt.spray(tip[0],tip[1]+range(-.44,.52),tip[2],b+range(-1.31,1.31),range(-.97,1.56),range(1.31,2.53),range(1.05,2.18),tint);
      }
    }
  }
  for(let j=0;j<48;j++) {
    let a=j*2.399,h=range(4.21,5.34);
    let tint=pick([0x778d37,0x719542,0x7c8b36]);
    oakArt.spray(.28*cos(a),h,.28*sin(a),a,range(.11,1.53),1.94,range(1.13,2.36),tint);
  }
  const oak=prefab(oakArt,brush,1.22,3.6,3.38);
  const shrubArt=new Art();
  for(let j=0;j<42;j++){
    let a=j*2.399,h=.16+.75*j/42,w=.43+.23*cos(2*a);
    shrubArt.spray(w*cos(a),h,w*sin(a),a+range(-.61,.52),range(-.26,1.24),1.11,range(.73,1.42),pick([0x547134,0x829357,0x799138,0x325541]));
  }
  const shrub=prefab(shrubArt,brush,1.1,.88,1.63);

  function spray(stems,w,h,col1,col2) {
    let art=new Art();
    for(let n=0;n<stems;n++){
      let a=n*2.399,q=range(.28,1),s=n/stems;
      let x=cos(a)*s*w,z=sin(a)*s*w,e=q*h*(1-.42*s),d=q*w*.138;
      let tip=[x+cos(a)*q*h*.53,e,z+sin(a)*q*h*.53];
      art.tri([x+d*sin(a),-.03,z-d*cos(a)],[x-d*sin(a),-.03,z+d*cos(a)],tip,[col1,col1,col2],[0,0,e*.29],false);
    }
    return art;
  }
  const grass=prefab(spray(15,.51,.71,0x274126,0xa9bb63),flowers,.36,.19,0);
  const fernArt=new Art();
  for(let j=0;j<12;j++){
    let a=j*2.4,u=range(.48,1.15),k=range(.49,1.22);
    const A=[0,0,0],B=[cos(a)*k*.47,u*.85,sin(a)*k*.47],C=[cos(a)*k,u,sin(a)*k];
    let col=pick([0x48722d,0x357552,0x88983f]);
    for(let side of [-1,1]){
      let P=[B[0]-sin(a)*.186*side,B[1]-.128,B[2]+cos(a)*.186*side];
      fernArt.tri(A,B,P,[0x116041,col,col],[0,.08,.046],false);
      fernArt.tri(P,B,C,[0x5aa433,col,0x99ac42],[.05,.08,.17],false);
    }
  }
  const fern=prefab(fernArt,flowers,.68,.6,.97);
  const rock=prefab(new Art().oval(0,.05,0,1.12,.63,.91,0x8e9b89),objects);
  function blossom(col){
    let art=new Art();
    for(let n=0;n<3;n++){
      let x=.32*cos(n*2.4),z=.31*sin(n*2.4),y=[.38,.56,.49][n];
      art.tri([x-.018,-.05,z],[x+.018,-.05,z],[x+.1,y,z],0x42833a,[0,0,.075],false);
      for(let j=0;j<5;j++){
        let a=j*TAU/5;const P=(a,t,h)=>[x+.1+t*cos(a),y+h-sin(a)*t*.4,z+t*sin(a)];
        art.tri(P(a,0,0),P(a-.47,.144,.06),P(a+.47,.144,.061),col,.075,false)
           .tri(P(a,0,0),P(a,.066,.065),P(a+TAU/5,.066,.065),0xcd9124,.075,false);
      }
    }
    return prefab(art,flowers,.43,.41);
  }
  const violets=blossom(0x806591),daisies=blossom(0xe4dcbf),poppies=blossom(0xb8492f);
  const fungusArt=new Art();
  for(let n=0;n<2;n++){
    let x=[-.2,.3][n],h=[.61,.37][n],w=h*.64;
    fungusArt.tube(x,0,0,h*.31,h*.26,h,0xb5926d,6)
       .tube(x,h*.73,0,w,w*.46,h*.57,0x795037,8)
       .tube(x,h*1.3,0,w*.46,0,h*.13,0x8c6139,8);
    for(let j=0;j<4;j++) fungusArt.oval(x+w*.68*cos(j*PI/2),h*1.09,w*.68*sin(j*PI/2),w*.19,w*.135,w*.19,0xbd9467);
  }
  const mushroom=prefab(fungusArt,flowers,.44,.53,.66);
  const banks=spray(10,.56,1.48,0x13684a,0xbbdd39);
  for(let k=0;k<3;k++){
    let x=cos(k*2.24)*.29,z=sin(k*2.24)*.32,y=range(.88,1.19);
    banks.tube(x,0,z,.028,.027,y,0x92ac47,4)
      .tube(x,y,z,.077,.078,.34,0xb5572c,5);
  }
  const reeds=prefab(banks,flowers,.53,.81);
  const lilyArt=new Art();
  for(let j=0;j<11;j++){
    let a=j*TAU/12;
    lilyArt.tri([0,.019,0],[.58*cos(a),.02,.58*sin(a)],[.58*cos(a+TAU/12),.02,.58*sin(a+TAU/12)],0x458063,0,false);
    lilyArt.tri([0,.03,0],[.22*cos(a),.15,.22*sin(a)],[.19*cos(a+.83),.22,.19*sin(a+.83)],j%2?0xb8719a:0xd8b4b5,0,false);
  }
  const lily=prefab(lilyArt,flowers,.45,.12);
  // Tall forest framing the valley and swaths of brush.
  const greens=[0xf3eee0,0xc6d8d2,0xe9dfac,0xe4cc8e,0xa8c5c1];
  const plant=(x,z,size)=>{
    if(beach(x,z)<.8)return;
    if(r()<.42)oak(x,z,size,pick(greens));else pine(x,z,size,pick(greens));
  };
  for(let side of [-1,1]){
    for(let row=0;row<2;row++){
      for(let z=-L-7;z<=L+7;z+=range(3,6)){
        let x=side*(D+range(18.8,21))+row*side*5;
        plant(x,z,range(.87,1.43)+row*.27);
      }
    }
    for(let row=0;row<2;row++){
      for(let x=-18-D;x<=18+D;x+=range(3.8,5.9)){
        if(side*x<-7&&(!D||side*x>-15)&&row===0) continue;
        const s=abs(x)<5?.51:.88;
        plant(x,side*(L+3+row*6),s*range(.71,1.13)+row*.16);
      }
    }
    for(let z=-L-6;z<=L+6;z+=range(3,4.2)){
      if(abs(z)<3)continue;
      shrub(side*(D+range(17,19)),z,range(1.37,2.12),pick(greens));
    }
    for(let x=-17-D;x<=17+D;x+=3.8)shrub(x,side*(L+1.1),range(.98,1.67),pick(greens));
    for(let k of [-1,1]){
      if(hub){
        plant(side*14.9,k*12,1.33);
      }else  if(D){
        // Irregular clumps shelter the edge. Keep a broad open approach to the ford.
        for(const [px,pz] of [[16,10],[31,6],[11,31],[29,24]]) {
          const x=side*(px+range(-1.9,1.9)),z=k*(pz+range(-1.46,1.46));
          plant(x,z,range(.93,1.33));
          shrub(x-side*1.8,z+.67,range(.81,1.35),pick(greens));
          fern(x+1.38,z-.76,.87);
          if(px>24)plant(x-side*1.75,z+k*3.38,range(.78,1.09));
        }
        shrub(side*range(7.8,9.55),k*range(5.2,8.4),.91,pick(greens));
      }else for(let z=6;z<L;z+=12){
        plant(side*range(11.7,14.8),k*(z+range(-.8,1.4)),range(.78,1.16));
        shrub(side*range(7.7,9.8),k*(z+range(-1,1)),range(.68,1.09),pick(greens));
        plant(side*range(8.8,12),k*(z+7.46),range(.78,1.06));
        shrub(side*range(13,15),k*(z+4.47),range(.77,1.2),pick(greens));
      }
    }
    for(let j=0;j<(18);j++){
      let x=side*range(hub?13:6.8,21+D),z=shore(x)+(r()<.5?-1:1)*width(x);
      rock(x,z,range(.31,1.08),pick([0xdbeae7,0xaee0c7,0xffffff]));
      reeds(x+.48,z,range(.65,1.21));
      lily(x,z*.61,range(.68,1.09));
    }
  }
  for(let i=0;i<L*(D?84:54);i++){
    let x=range(-19-D,19+D),z=range(-L-.5,L+.5),dist=abs(x)-lane(z);
    if(menu&&abs(x-2)<9&&z>3)continue;
    if(dist<-.36||beach(x,z)<.1) continue;
    if(hub&&Math.hypot(x,z)<12.8||coop&&stage%2===0&&Math.hypot(x,z+13)<9)continue;
    const scale=range(.78,1.31)*clamp(.4+dist*.5);
    grass(x,z,scale,pick(greens));
    if(i%22===0){
      let spawn=pick([poppies,violets,daisies,daisies]);
      for(let n=0;n<3;n++) spawn(x+range(-.73,.73),z+range(-.5,.5),range(.56,.98)*scale);
    }
    if(i%5===1&&dist>1.6) fern(x,z,range(.37,.98),pick(greens));
    if(i%14===0) mushroom(x,z,range(.35,.61));
    if(i%7===0) rock(x,z,range(.13,.43));
  }
  if(menu) {
    for(let side of [-1,1]){
      let x=2+side*5.9,z=2+side;
      oak(x,z,1.25);
      shrub(x-side*.54,z+.55,1.46);
      for(let j=0;j<69;j++){
        let x=2+side*range(8.2,10.6),z=range(4.44,7.68);
        grass(x,z,range(.65,1.18));
        if(j%5===0)pick([poppies,daisies,violets])(x,z,range(.85,1.28));
        if(j%10===0)fern(x+side*.37,z,.79);
      }
      mushroom(2+side*2.06,5.48,.62);
    }
  }
  // Worn lane edges. Tiny tufts have taken root between eroded bricks.
  if(!menu&&!hub)for(let i=0;i<L*4;i++) {
    let z=range(-L,L),x=(i%2?1:-1)*(lane(z)-range(.12,1.04));
    if(beach(x,z)<.1)continue;
    grass(x,z,range(.25,.44),pick([0xc7bb7d,0xf5ecad,0xcadb9d]));
    rock(x+.15,z+.18,range(.048,.17),pick([0xcbb291,0xa0b19a,0xffdbb8]));
  }
  // Rot and wear along the broken split-rail fences mark the edge of the playable strip.
  function post(x,z,h) {
    decor.tube(x,0,z,.155,.118,h,0x5c4331,7);
    for(let y of [h-.22,.22]) decor.tube(x,y,z,.158,.158,.097,0x392b25,7);
    decor.tube(x,h,z,.149,.12,.1,0x71553a,7);
  }
  for(let side of [-1,1]){
    let x=side*(X+.75);
    for(let k of [-1,1]){
      let z=k*3.69;
      for(let a=0;a<5;a++){
        post(x,z+a*2.74*k,1.12);
        if(a===0)continue;
        for(let y of [.38,.82]){
          decor.pole([x,y,z+a*2.74*k],[x,y+.047,z+(a-1)*2.74*k],.18,0x684633,.11);
        }
      }
      const x1=side*(14.72+D),z1=k*4.45;
      post(x1,z1,3.98);
      decor.tube(x1,3.98,z1,.27,.29,.19,0x774634,7)
        .tube(x1,4.17,z1,.29,.29,.52,0xc48a50,7)
        .tube(x1,4.69,z1,.51,.05,.49,0x452f26,7)
        .oval(x1,5.22,z1,.15,.18,.15,0x654932);
    }
    for(let j=0;j<4;j++){
      let a=side*(D+range(17,19)),b=range(4,15)*(j%2?1:-1);
      const h=range(2,4.48);
      decor.tube(a,-.25,b,.28,.14,h,0x49362e,6,.25,.1);
      decor.pole([a+.12,h*.53,b],[a+1,h*.87,b-.18],.14,0x503c31);
      decor.pole([a+.91,h*.81,b-.18],[a+1.2,h+.04,b-.33],.087,0x5b4132);
      decor.pole([a+.18,h*.72,b],[a-.77,h-.1,b+.49],.12,0x453126);
    }
  }
  if(D){
    for(let side of [-1,1]) {
      // A sagging chain continues the boundary where the rails meet the river.
      const span=t=>[side*(X+.39),.46+(t-.5)**2*2.4,-3.69+t*7.38];
      for(let j=0;j<24;j++){
        decor.pole(span(j/24),span((j+1)/24),.064,0x3f3327);
      }
      for(let j=0;j<=L/2;j++){
        const x=side*(X+.39),z=-L+j*4;
        if(abs(z)>14) {
          post(x,z,1.46);
          if(j>0&&abs(z-4)>14)decor.pole([x,.9,z],[x,.81,z-4],.16,0x57402f,.12);
        }
      }
      for(let j=0;j<=X/2;j++){
        const x=-X+4*j,z=side*(L+.39);
        post(x,z,1.51);
        if(j>0)decor.pole([x,1.06,z],[x-4,.96,z],.16,0x56422e,.14);
      }
    }
  }
  if(mode==='siege'){
    // Twin gold seams and masonry mark the ford, with lantern gates at each objective.
    for(let j=-8;j<8;j++)for(let i=-4;i<4;i++){
      const x=i*1.25,z=j*.71,h=.031
      decor.quad([x,h,z],[x,h,z+.696],[x+1.23,h,z+.696],[x+1.23,h,z],pick([0x867365,0xa2967b,0x938476,0x998569]))
    }
    for(const s of [-1,1]){
     const dye=s===1?0x248bd6:0xcf3548
     for(const l of [-1,1]){
      const x=l*5
      decor.pole([x,.022,-5.7],[x,.022,5.7],.074,0xb79355)
      for(const z of [5.7,36,62,84,95]){
        const k=z===5.7?5.45:z===95?14:10,a=k*l,b=z*s
        decor.tube(a,0,b,.68,.52,1.27,0x494853,8).tube(a,1.25,b,.63,.63,.15,0xb78c55,8)
        decor.tube(a,1.38,b,.36,.17,1.6,dye,7).tube(a,2.98,b,.28,0,.63,0xfed27a,7)
        decor.pole([a,2.84,b],[a+l*1.36,2.84,b],.067,0xa38956)
        decor.quad([a+l*.22,2.8,b],[a+l*1.3,2.8,b],[a+l*1.3,1.31,b],[a+l*.22,1.57,b],dye,[0,0,.12,.12],false)
        decor.tri([a+l*.44,2.38,b-.015],[a+l*1.1,2.38,b-.015],[a+l*.77,1.82,b-.015],0xffda89,0,false)
      }
     }
     for(const z of [36,62,84,104]){
      const r=z===104?7:z===84?4:2.9
      for(let i=0;i<56;i++){
        const arc=n=>[r*cos(n*TAU/56),.021,z*s+r*sin(n*TAU/56)]
        decor.pole(arc(i),arc(i+1),.084,i%7?dye:0xe7c175)
      }
     }
     decor.pole([-16,.03,s*95],[16,.03,s*95],.07,0xf2c97d)
    }
  }
  shape(decor,foliage);

  // Contact shadows remain in lightweight instanced quads, so they can be
  // removed with the plant that cast them.
  const sc=canvas(64,64),grad=sc.createRadialGradient(32,32,.01,32,32,32);
  grad.addColorStop(0,'#050b11f5');grad.addColorStop(.48,'#0e2632a5');grad.addColorStop(.75,'#10283255');grad.addColorStop(1,'#20454400');
  sc.fillStyle=grad;sc.fillRect(0,0,64,64);
  const shadeMap=new T.CanvasTexture(sc.canvas);shadeMap.colorSpace=T.SRGBColorSpace;
  const shadows=add(new T.InstancedMesh(new T.PlaneGeometry(2,2).rotateX(-PI/2),
    new T.MeshBasicMaterial({transparent:true,depthWrite:false,map:shadeMap,opacity:.96}),spots.length));
  shadows.renderOrder=-7;
  function shade(i,size){
    let [x,z,w]=spots[i];
    tmp.position.set(x+w*.39,.017,z-.25*w);tmp.scale.set(1.32*size*w,1,size*w);
    tmp.rotation.set(0,.66,0);tmp.updateMatrix();shadows.setMatrixAt(i,tmp.matrix);
  }
  spots.forEach((p,i)=>shade(i,1));
  function write(o,size=1,tilt=0) {
    tmp.position.set(o.x,o.y,o.z);tmp.rotation.set(0,o.angle,tilt);
    tmp.scale.setScalar(o.s*size);tmp.updateMatrix();
    if(!o.matrix)o.matrix=new T.Matrix4();
    o.matrix.copy(tmp.matrix);o.changed=true;
    o.felled=size===0;
  }
  for(const batch of templates){
    const m=batch.mesh=add(new T.InstancedMesh(batch.geo,batch.mat,batch.data.length));
    m.frustumCulled=false;
    batch.geo.computeBoundingSphere();
    batch.indices=new Int32Array(batch.data.length).fill(-1);
    for(let o of batch.data){
      write(o);
      const sphere=batch.geo.boundingSphere;
      o.cy=o.y+sphere.center.y*o.s;
      o.bound=o.s*(sphere.radius+.43);
    }
  }

  // Compact visible transforms for each plant species. Hidden plants no longer
  // pay a vertex cost, and a stationary camera avoids redundant buffer uploads.
  const frustum=new T.Frustum(),vp=new T.Matrix4(),bounds=new T.Sphere();
  function cull(cam) {
    if(cam){
      cam.updateMatrixWorld();
      vp.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse);
      frustum.setFromProjectionMatrix(vp);
    }
    for(const batch of templates){
      let count=0,dirty=false;
      const m=batch.mesh;
      for(const o of batch.data){
        if(o.felled)continue;
        if(cam){

          bounds.center.set(o.x,o.cy,o.z);
          bounds.radius=o.bound;
          if(!frustum.intersectsSphere(bounds))continue;
          const distance=bounds.center.distanceToSquared(cam.position);
          if(opts.lite&&o.bound<2&&distance>625)continue;
          if(o.bound<2&&distance>(D?1750:2500))continue;
          if(D&&distance>(4800))continue;
        }
        if(o.changed||batch.indices[count]!==o.i){
          batch.indices[count]=o.i;
          m.setMatrixAt(count,o.matrix);m.setColorAt(count,color(o.c));
          o.changed=false;dirty=true;
        }
        count++;
      }
      if(dirty&&count){for(const attr of [m.instanceMatrix,m.instanceColor]){
        attr.clearUpdateRanges();attr.addUpdateRange(0,count*attr.itemSize);attr.needsUpdate=true;
      }}
      m.count=count;m.visible=count>0;
    }
  }
  // Gilded pollen and glints of spray at the foot of the cascades.
  const pollenCount=menu?94:stage?298:150;
  const motes=add(new T.InstancedMesh(new T.OctahedronGeometry(.046),
      new T.MeshBasicMaterial(),pollenCount+96));
  const fireflies=[];
  for(let i=0;i<motes.count;i++){
    motes.setColorAt(i,color(i<pollenCount?climate?.[5]??0xfff79a:0xe8fffe));
    if(i<pollenCount)
      fireflies.push([menu?range(-6,9):range(-19-D,19+D),range(.28,4),menu?range(-5,7):range(-L,L),range(0,37)]);
    else fireflies.push([i%2===0?-1:1,range(1,3),range(-3.8,3.8),range(0,37)]);
  }
  motes.frustumCulled=false;
  // Folded wings pivot about their roots. The butterflies keep to the banks.
  const wing=new Art();
  wing.tri([0,0,0],[.17,.02,-.14],[.22,0,.012],0xffffff,0,false)
      .tri([0,0,0],[.22,0,.012],[.12,.032,.145],0xffdfd4,0,false)
      .tri([.17,.02,-.14],[.24,.02,-.06],[.22,0,.012],0x693d52,0,false)
      .tri([0,0,.092],[.018,0,0],[0,0,-.126],0x504238,0,false);
  const butterflies=menu?5:14,flock=add(new T.InstancedMesh(wing.geometry(),flowers,butterflies*2));
  const perches=[];
  for(let i=0;i<butterflies;i++){
    const c=color([0xe78d41,0x77bebb,0xb8817a,0xf6ce91][i%4]);
    flock.setColorAt(i*2,c);flock.setColorAt(i*2+1,c);
    perches.push([menu?2+(i%2?1:-1)*range(2.5,4.7):(i%2?1:-1)*range(5.84,13),
      menu?range(2.2,5.2):range(-L*.85,L*.85),range(0,19)]);
  }
  flock.frustumCulled=false;
  // Leaves, petals and chunks of flying bark
  const shards=add(new T.InstancedMesh(new T.IcosahedronGeometry(1),new T.MeshBasicMaterial(),288));
  shards.count=0;shards.frustumCulled=false;
  const chopped=[],debris=[];
  const bits=[0x77b52e,0x8ed526,0xf8df53,0x18743f,0xd88136,0xcb8b3b,0xffb858];
  // Bucket damage targets once. A projectile only visits cells in its reach,

  const impactGrid=new Map();
  for(let o of breakable){
    const id=Math.floor(o.x/8)*128+Math.floor(o.z/8);
    if(!impactGrid.has(id))impactGrid.set(id,[]);
    impactGrid.get(id).push(o);
  }
  breakable.length=0;
  function destroy(x,z,radius){
    if(!Number.isFinite(x+z+radius)||radius<=0||abs(x)>500||abs(z)>500)return 0;
    const d=min(radius+3,300);
    let n=0;
    for(let i=Math.floor((x-d)/8);i<=Math.floor((x+d)/8);i++)
      for(let j=Math.floor((z-d)/8);j<=Math.floor((z+d)/8);j++){
        const cells=impactGrid.get(i*128+j);
        if(cells)n+=cut(cells,x,z,radius);
      }
    return n;
  }
  function cut(breakable,x,z,radius){
    if(!Number.isFinite(radius)||radius<=0)return 0;
    let n=0;
    for(let j=breakable.length-1;j>=0;j--){
      let o=breakable[j];
      if((o.x-x)**2+(o.z-z)**2>(radius+o.hit)**2) continue;
      breakable[j]=breakable[breakable.length-1];breakable.pop();
      n++;
      o.t=0;o.sign=o.x>x?-1:1;chopped.push(o);
      let big=o.h>2,amount=big?26:o.h>.52?9:2;
      for(let k=0;k<amount&&debris.length<288;k++){
        let a=r()*TAU,d=range(1.12,5.38),s=big?range(.09,.26):range(.04,.14);
        debris.push({x:o.x+cos(a)*o.hit*.61,y:o.h*range(.36,1.1),z:o.z+sin(a)*o.hit*.61,
          vx:d*cos(a),vy:range(2,6),vz:d*sin(a),s,c:pick(big?bits:bits.slice(0,4)),t:0,w:range(2,11),a});
      }
    }
    return n;
  }
  function update(dt,t,camera){
    time.value=t??time.value+dt;t=time.value;
    for(const animate of ticks)animate(t,camera);

    for(let i=0;i<falls.length;i++)falls[i].position.y=.054*sin(7.6*t+i);
    for(let o of chopped){
      o.t+=dt;
      let f=clamp(o.t/(o.h>2?.51:.23));
      let scale=1-smooth(f*f);
      write(o,scale,o.sign*1.31*f*f);

      if(o.shadow!==undefined){shade(o.shadow,scale);shadows.instanceMatrix.needsUpdate=true;}
    }
    cull(camera);
    for(let i=chopped.length-1;i>=0;i--)if(chopped[i].t>=(chopped[i].h>2?.51:.23))chopped.splice(i,1);
    for(let i=debris.length-1;i>=0;i--){
      let o=debris[i];o.t+=dt;
      o.x+=o.vx*dt;o.z+=o.vz*dt;o.y+=o.vy*dt;o.vy-=12.3*dt;
      if(o.y<.04){o.y=.04;o.vy*=-.26;o.vx*=.44;o.vz*=.44;}
      if(o.t>1.18)debris.splice(i,1);
    }
    shards.count=debris.length;
    for(let i=0;i<debris.length;i++){
      let o=debris[i];tmp.position.set(o.x,o.y,o.z);
      let s=o.s*clamp((1.18-o.t)*2.87);
      tmp.scale.set(s,s*.35,s*1.47);tmp.rotation.set(o.w*o.t,o.w*o.t*1.7,o.a);
      tmp.updateMatrix();shards.setMatrixAt(i,tmp.matrix);shards.setColorAt(i,color(o.c));
    }
    if(shards.count){shards.instanceMatrix.needsUpdate=true;shards.instanceColor.needsUpdate=true;}
    tmp.rotation.set(0,0,0);
    for(let i=0;i<fireflies.length;i++){
      let [x,y,z,phase]=fireflies[i];
      if(i<pollenCount){
        tmp.position.set(x+sin(t*.68+phase)*.78,y+cos(t*1.34+phase)*.32,z+sin(phase+t*.81));
        if(frost||inferno)tmp.position.y=(phase+(frost?-t:t)*.82+50000)%8;
        tmp.scale.setScalar((stage?1.9:1)*(.11+.37*pow(.5+.5*sin(2.3*t+phase),2)));
      }else{
        const f=(phase+t*1.46)%1;
        if(i%3===0) {
          tmp.position.set(x*(21.79+D),4.88-f*4.4,z);
          tmp.scale.set(.75,6*sin(f*PI),1.16);
        }else{
          tmp.position.set(x*(21.96+D-1.78*f),.38+y*f*(1-f)*2.35,z+sin(phase)*f);
          tmp.scale.setScalar(sin(f*PI)*1.75);
        }
      }
      tmp.updateMatrix();motes.setMatrixAt(i,tmp.matrix);
    }
    motes.instanceMatrix.needsUpdate=true;
    for(let i=0;i<butterflies;i++){
      let [x,z,a]=perches[i],q=t*1.12+a;
      tmp.position.set(x+cos(q)*.95,1.15+sin(q*1.72)*.37+sin(5.42*q)*.14,z+sin(q*1.43)*.89);
      tmp.scale.setScalar(menu?.53:.76);
      for(let k=0;k<2;k++){
        tmp.rotation.set(.18,-q+(k?PI:0),.48+.76*sin(t*24+a),'YXZ');
        tmp.updateMatrix();flock.setMatrixAt(i*2+k,tmp.matrix);
      }
    }
    flock.instanceMatrix.needsUpdate=true;
  }
  update(0,0);
  function dispose(){
    group.removeFromParent();
    if(scene.fog===fog)scene.fog=prevFog;
    const cleanup=new Set([terrainTex,cloudTex,shadeMap,grit,twigs,...extras,objects,foliage,flowers,brush]);
    group.traverse(m=>{
      if(m.geometry&&!m.isSprite)cleanup.add(m.geometry);
      if(m.material)cleanup.add(m.material);
      if(m.isInstancedMesh)cleanup.add(m);
    });
    for(let item of cleanup)item.dispose();
  }
  return {update,destroy,dispose};
}
