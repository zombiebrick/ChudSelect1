import {KITS} from './combat.js'
import {$,titles,modes} from './art.js'

// The demo plays real matches. In practice it replays a short sequence of
// ordinary movement and cast inputs for each champion.
const drills=['pickle','burger','rat','crab','kaiser']
const duration=7
const pages=[['duel','pickle','rat'],['sandbox','pickle','crab'],['siege','pickle','burger']]
export function createTour(app,aim,say){
 const panel=$('tour'),trigger=$('watch')
 let section=0,active=false,paused=false,slot=0,clock=0,drill=0,previous
 function setPage(i){
  section=i;paused=false;clock=slot=drill=0
  const [m,h,enemy]=pages[i]
  app.mode=m
  app.start(h,enemy)
  $('freeze').textContent='Pause'
  $('chapter').textContent=(i+1)+' / 3   ·   '+titles[modes.indexOf(m)]
  $('skip').textContent=i===2?'Restart demo':'Next mode'
  panel.hidden=false
 }
 function begin(){
  previous=[app.mode,app.hero,app.friend]
  active=true;app.friend=false;setPage(0)
 }
 function clear(restore){
  if(!active)return
  active=paused=false;panel.hidden=true
  if(restore)[app.mode,app.hero,app.friend]=previous
 }
 function exit(){clear(true);app.leave()}
 function take(){
  if(!active||app.me().dead&&app.mode==='duel')return
  app.hero=app.me().hero
  clear(false);app.resume()
 }
 function next(){setPage((section+1)%pages.length)}
 function freeze(){paused=!paused;$('freeze').textContent=paused?'Resume':'Pause'}
 trigger.onclick=begin
 $('skip').onclick=next;$('exitDemo').onclick=exit;$('take').onclick=take;$('freeze').onclick=freeze
 function key(code){
  if(code==='Escape')exit()
  if(code==='KeyN')next()
  if(code==='Enter')take()
  if(code==='Space'||code==='KeyP')freeze()
 }
 function input(sim,dt){
  if(section!==1)return null; if(drill>=drills.length)return {}
  if(clock>=duration){
   if(++drill===drills.length)return {}
   app.reset(drills[drill]);clock=slot=0
  }
  if(drill>=drills.length)return {}
  const u=app.me(),target=sim.state.units[1]
  const dx=target.x-u.x,dz=target.z-u.z,dist=Math.hypot(dx,dz)||.01
  const fx=dx/dist,fz=dz/dist
  const melee=u.range<6
  const plan=u.hero==='rat'?[[.2,1],[2.36,0],[2.85,0],[3.36,2],[4.55,0],[5.8,3]]:melee?[[.25,1],[.95,2],[2.45,0],[3.18,3],[5.92,0]]:[[.25,1],[.95,0],[1.65,2],[2.6,3],[5.78,0]]
  let cast=-1
  if(slot<plan.length&&clock>=plan[slot][0]){
   cast=plan[slot++][1];say(KITS[u.hero].skills[cast].name)
  }
  const move=dist>(melee?3:8.4)&&clock<5.6&&cast!==2
  clock+=dt
  return {fx,fz,dx:move?fx:0,dz:move?fz:0,sprint:true,dist,attack:clock>3.6&&clock<5.5,cast}
 }
 function camera(dt,s){
  const u=app.me(),goal=u.yaw
  aim.yaw+=Math.atan2(Math.sin(goal-aim.yaw),Math.cos(goal-aim.yaw))*(1-Math.exp(-dt*8))
  aim.pitch+=((u.range<=6?.32:.213)-aim.pitch)*(1-Math.exp(-dt*4))
  if(s.winner!==null)say(KITS[s.units[s.winner].hero].name+' wins')
 }
 function advance(){
  if(section===2){exit();return}
  next()
 }
 return {get active(){return active},get paused(){return paused},get done(){return section===1&&drill>=drills.length},key,input,begin,advance,camera,clear}
}
