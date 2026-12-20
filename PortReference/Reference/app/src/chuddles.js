// Blender exports one node per pivot. Only towers change color by team.
// Both armies use the original jade-green Chuddle shell.
import { Color } from 'three';

const redVariants = new WeakMap();
const rigs = new WeakMap();
const materials = new WeakMap();
const palette = [
  [0x14273b,0x4f181d],
  [0x1b4871,0x8f2429],
  [0x206ba0,0xc7372c],
  [0x35a5d5,0xee4c43],
  [0x92d2ec,0xffab84]
].map(([a,b]) => [new Color(a),new Color(b)]);

function redTower(geometry) {
  const previous=redVariants.get(geometry);
  if (previous) return previous;
  const variant=geometry.clone();
  const c=variant.getAttribute('color');
  // Blender quantizes glTF color channels to unsigned 16-bit linear values.
  for(let i=0;i<c.count;i++) {
    const r=c.getX(i),g=c.getY(i),b=c.getZ(i);
    for(const [source,target] of palette) {
      const wear=b/source.b;
      if(wear>.1&&wear<1.35&&Math.abs(source.r*wear-r)+Math.abs(source.g*wear-g)<.0002) {
        c.setXYZ(i,Math.min(1,wear*target.r),Math.min(1,wear*target.g),Math.min(1,wear*target.b));
        break;
      }
    }
  }
  redVariants.set(geometry,variant);
  redVariants.set(variant,variant);
  return variant;
}

export function dress(model,kind,team) {
  const rig={kind,phase:(model.id*2.39996323)%6.28318, stride:0,home:{}};
  model.traverse(node=>{
    if (!node.isMesh) return;
    if(kind==='tower' && team===1 && node.geometry.getAttribute('color')) node.geometry=redTower(node.geometry);
    rig[node.name]=node;
    rig.home[node.name]=node.position.clone();
    if(node.name==='Photo' || node.name==='Crystal') {
      const source=node.material;
      let set=materials.get(source);
      if(!set) { set=[]; materials.set(source,set); }
      const slot=node.name==='Photo' ? 2 : team;
      if(!set[slot]) {
        const m=set[slot]=source.clone();
        m.onBeforeCompile=source.onBeforeCompile;
        if(slot===2) {
          m.emissiveMap=m.map;
          m.emissive.set(0xffffff);
          m.emissiveIntensity=.145;
        } else {
          m.emissive.setHex(team===1 ? 0xff4657 : 0x35bbff);
          m.emissiveIntensity=.3;
        }
      }
      node.material=set[slot];
    }
  });
  rig.stride=rig.phase;
  rigs.set(model,rig);
  return model;
}

const {sin,cos,PI,max}=Math;
export function animate(model,{time,dt,attack=1,hit=0,dead=0,move=0,combo=0}){
  const r=rigs.get(model);
  if(!r) return;
  const t=time+r.phase;
  const impact=sin(PI*attack);
  if (r.kind==='tower') {
    const {Crystal, Halo, Plinth, home}=r;
    const wave=sin(t*2.8);
    Crystal.position.y=home.Crystal.y+.088*wave-.19*impact-2.8*dead;
    Crystal.rotation.set(.085*hit*sin(t*18),t*1.1+.66*impact,.085*hit*cos(t*21));
    Crystal.scale.setScalar((1+.13*impact)*(1-.97*dead));
    Halo.position.y=home.Halo.y+.13*wave+.18*impact-1.83*dead;
    Halo.rotation.set(.21*sin(t*1.4),-t*.77-impact*.71,.2*cos(t*1.22));
    Halo.scale.setScalar((1+.14*impact)*(1-.96*dead));
    Plinth.rotation.z=sin(t*42)*.018*hit;
    Plinth.scale.y=1-.016*impact-.95*dead**2;
    return;
  }
  const king=r.kind==='core';
  const {Body,ClawL,ClawR,LegsA,LegsB,Crown,Eyes,home}=r;
  const m=move;
  const scale=king?4.22:1;
  const breathing=sin(t*(king?2.35:4.2));
  const direction=combo%2 ? -1:1;
  // Load up, snap forward, then recover.
  const load=attack<.4 ? sin(attack*PI/.4) : 0;
  const pinch=attack>.22 ? (1-dead)*sin((attack-.22)*PI/.78)**3 : 0;
  r.stride+=dt*(12+7*m)*m;
  const stride=sin(r.stride)*m;
  const lift=cos(r.stride)*m;
  const collapse=dead**2;
  const bounce=sin(dead*PI);
  Body.position.set(0, home.Body.y+scale*(.011*breathing+.036*Math.abs(lift)+.08*pinch-.044*load+.035*hit+.19*bounce-.34*collapse),
    scale*(.265*pinch-.062*load-.05*hit));
  Body.rotation.set(.05*m+.22*pinch-.17*load-.18*hit-.74*bounce,
    .04*sin(t*2.13)+.077*stride+direction*(.23*pinch-.115*load),
    .021*breathing+.071*lift+.118*hit*cos(t*43)+.26*bounce);
  const squash=.007*breathing+.016*lift-.056*load-.052*hit;
  Body.scale.set(1-squash*.51, max(.02,1+squash-.97*dead**3),1-squash*.4);
  if(king) {
    Crown.position.y=home.Crown.y+.053*sin(t*2.37-.75)+.25*hit;
    Crown.rotation.set(.06*sin(t*2.6),.07*cos(t*2.02),-.056*breathing+.11*hit);
    if(Eyes) Eyes.scale.y=1-.88*Math.pow(max(0,cos(t*1.88)),230);
  }
  for(let s=-1;s<=1;s+=2){
    const arm=s<0 ? ClawL:ClawR;
    const leg=s<0 ? LegsA:LegsB;
    const high=s===direction;
    const swipe=pinch*(high?1:.43);
    const reach=.052*sin(t*3+.72*s)+.22*stride*s-.26*load+.78*swipe;
    arm.rotation.set(reach-.23*hit,-s*(.09*breathing+.51*swipe-.24*load),s*(.049*sin(t*3.2)+.159*lift+.22*hit-.46*swipe));
    arm.position.z=home[arm.name].z+scale*(.21*swipe-.053*load);
    leg.position.y=home[leg.name].y+scale*(.096*max(0,s*lift)+.093*bounce-.26*collapse);
    leg.position.z=.144*scale*s*stride + scale*(.17*pinch-.04*load);
    leg.rotation.set(-.18*s*stride,.076*s*lift,.047*hit*s);
    leg.scale.y=1-.95*collapse;
  }
}
