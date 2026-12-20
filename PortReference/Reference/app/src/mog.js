import {music,face} from './mogdata.js'
const song=new Audio(music)
song.volume=.67
const panel=document.createElement('aside')
panel.id='mogFilm'
panel.hidden=true
panel.innerHTML='<img><img><strong>BYE &nbsp; BYE</strong><span>LORD &nbsp; MOGKAISER</span>'
document.body.append(panel)
let started=false
export function score(u,opts,paused){
 const live=u&&!u.dead&&(u.ascend||u.mog)
 const t=live?(u.ascend?10.25-u.ascend:21.35-u.mog):-1
 const show=u?.mog>10&&!opts.noClips&&!paused
 if(show===panel.hidden){
  panel.hidden=!show
  for(const img of panel.querySelectorAll('img'))if(show)img.src=face;else img.removeAttribute('src')
 }
 if(t<0||paused||opts.mute||t>=15.18){
  if(started)song.pause()
  started=false;return
 }
 if(!started||Math.abs(song.currentTime-t)>.22)song.currentTime=t
 if(!started){started=true;song.play().catch(()=>{})}
}
import {Vector3} from 'three'
import {ground} from './coveHeight.js'
export function regaliaScale(u){
 if(!u.mog)return 1
 const t=Math.max(0,Math.min(1,(11.1-u.mog)/.74,u.mog/.38))
 return 1+1.5*t*t*(3-2*t)
}
const flock=[],pt=new Vector3()
export function spectres(s,cam,t,opts){
 let count=0
 cam.updateMatrixWorld()
 if(!opts.noClips&&!s.throne&&!s.tide?.film)for(const u of s.units){
  if(!u.mog||u.dead)continue
  for(let i=0;i<6;i++){
   const a=t*1.3+i*Math.PI/3,r=4.5
   pt.set(u.x+Math.cos(a)*r,u.y+3.5+1.4*Math.sin(2*a+t)+(s.tide?ground(u.x,u.z):0),u.z+r*Math.sin(a)).project(cam)
   if(pt.z>=1||pt.z<0||Math.abs(pt.x)>1.2||Math.abs(pt.y)>1.2||Math.abs(pt.x)<.18)continue
   let img=flock[count++]
   if(!img){
    img=new Image();img.src=face;img.className='spectre';document.querySelector('#arena').prepend(img);flock.push(img)
   }
   img.hidden=false
   img.style.cssText='left:'+50*(1+pt.x)+'%;top:'+50*(1-pt.y)+'%;width:'+Math.min(22,2400*(1-pt.z))+'vh;opacity:'+(.74+.16*Math.sin(t*4+i))
  }
 }
 for(let i=count;i<flock.length;i++)flock[i].hidden=true
}
export function soundtrack(s){
 if(!s||s.tide?.film||s.winner!==null)return null
 return s.units.find(u=>u.id===s.throne?.id)||s.units.filter(u=>!u.dead&&u.ascend).sort((a,b)=>a.ascend-b.ascend)[0]||s.units.find(u=>!u.dead&&u.mog)
}
