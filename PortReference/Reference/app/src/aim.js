// Coordinates relative to player. The camera optical axis projects at (50%,43%).
export function shoulder(u,aim,aspect,sprint=0,giant=0,jx=0,jy=0){
 const x=Math.sin(aim.yaw),z=Math.cos(aim.yaw),back=6.65+(u.cove?4:0)+sprint*.55+giant*6.35+(u.hero==='pickle'?2.25*(1-giant):0)
 const side=(u.mog?1.5:0)+Math.min(3.32,Math.max(1.56,aspect*2.48))+giant*4.2
 const eye=(u.duck?.9:1.35)+u.y
 const cx=-back*x-side*z+jx,cz=-back*z+side*x,cy=2.92+(u.cove?2.4:0)+4*(aim.pitch-.14)+giant*4.95+u.y+jy
 const tx=x*13,tz=z*13,ty=eye+18.2*(.14-aim.pitch)
 return {cx,cy,cz,tx,ty,tz,eye}
}
export function bodyHeight(t){
 if(t.buried)return .95
 if(t.mog)return 6.4
 if(t.titan)return 43
 if(t.boss)return 4.7*(t.size||1)
 if(t.kind==='minion')return 1.28*(t.size||1)
 if(t.kind==='tower')return 6
 if(t.kind!=='champ')return 4.5
 const h=t.hero==='rat'?(t.nic?1.98:t.sprinting?1.65:2.55):t.hero==='pickle'?2.45:t.hero==='crab'&&!t.human?2.9:2.72
 return h*(t.duck?.65:1)*(t.broc?1+2*Math.min(1,(17.55-t.broc)/1.55):1+2*(t.shrink||0)/.85)
}
// First depth along the exact ray. Never snap to a unit centre or retain a target.
export function trace(u,units,{cx,cy,cz,tx,ty,tz,eye}){
 const len=Math.hypot(tx-cx,tz-cz),x=(tx-cx)/len,z=(tz-cz)/len,y=(ty-cy)/len
 let depth=y<0?Math.min(70,-cy/y):70,body=null
 for(const v of units){
  if(v===u||v.dead||v.team===u.team||v.locked||v.invincible||u.party&&v.party)continue
  const dx=v.x-u.x-cx,dz=v.z-u.z-cz,d=dx*x+dz*z,r2=v.r**2-(dx*z-dz*x)**2
  if(r2<0)continue
  const r=Math.sqrt(r2),low=v.y-cy,high=low+bodyHeight(v)
  if(Math.abs(y)<1e-7&&(low>0||high<0))continue
  const near=Math.max(0,d-r,y>0?low/y:y<0?high/y:0),far=Math.min(d+r,y>0?high/y:y<0?low/y:Infinity)
  if(near>far||near>=depth)continue
  depth=near;body=v
 }
 const dx=cx+x*depth,dz=cz+z*depth,dist=Math.max(.001,Math.hypot(dx,dz))
 return {fx:dx/dist,fz:dz/dist,slope:(cy+y*depth-eye)/dist,dist,body}
}
