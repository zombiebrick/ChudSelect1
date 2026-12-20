// The blade points down local +Z, rotated toward the right hip.
// Rotate the entire stance, leaving the two-hand constraint untouched.
export const bladeYaw=-2.04
const offset=-Math.PI-bladeYaw
function smooth(t){
 t=Math.max(0,Math.min(1,t))
 return t*t*(3-2*t)
}
const delta=(a,b)=>Math.atan2(Math.sin(b-a),Math.cos(b-a))
export function shuffle(o,u,dt){
 const a=o.a
 const moving=Math.hypot(u.vx,u.vz)>.1
 const heading=moving?Math.atan2(u.vx,u.vz):u.yaw
 const cast=a.slot>=0&&a.slot<3&&a.cast<1
 const phase=cast?a.cast:a.attack
 // Turn into the strike before its hit frame. Recover with the blade.
 const drag=1-smooth(phase/.24)+smooth((phase-.69)/.31)
 const standing=!(u.broc||u.shrink||u.dead)
 const weight=standing?drag:0
 const travel=heading+offset
 const target=u.yaw+delta(u.yaw,travel)*weight
 const prior=o.stanceYaw??target
 o.stanceYaw=prior+delta(prior,target)*(1-Math.exp(-dt*(weight===1?27:40)))
 if(Math.abs(delta(o.stanceYaw,target))<.001)o.stanceYaw=target
 o.yaw=o.stanceYaw
 a.shuffle=weight
 a.forward=Math.cos(heading-o.yaw)
 a.strafe=-Math.sin(heading-o.yaw)
}
