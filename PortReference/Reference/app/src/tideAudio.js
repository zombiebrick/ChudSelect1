// Separate buses for the surf, cast tells, impacts and dialogue. All cues follow
// replicated action progress, never a local wall-clock cinematic timeout.
import bank from './tideAudio.json'
const caption=document.createElement('div')
caption.style.cssText='position:fixed;left:50%;top:73%;transform:translate(-50%,-50%);z-index:85;pointer-events:none;text-align:center;color:#fff7e5;text-shadow:0 2px 4px #000;font:italic 800 clamp(15px,2.7vh,33px)/1.2 Cond,sans-serif;background:linear-gradient(90deg,transparent,#051317d9 12% 88%,transparent);padding:.23em 1.9em .32em;max-width:89vw;width:max-content'
caption.hidden=true
document.body.append(caption)
const buses={}
const cinema={entry:[.089,.51],molt:[.08,.445],death:[.06,.477]}
const moves=new Set(['jet','sweep','slam','rain','brood','dive','roar'])
let active=false,last='',serial=-1,phase=0,hit=false,spoken=0,clip=false,until=0,allowTalk=0,stopped=false
const variants={}
function play(bus,key,gain,rate=1){
 const sound=buses[bus]??=new Audio()
 sound.pause()
 sound.src='data:audio/mpeg;base64,'+bank.sounds[key]
 sound.volume=gain
 sound.loop=bus==='bed'
 sound.playbackRate=rate
 sound.play().catch(()=>{})
}
function speak(key,i,silent,now,duration){
 const message=bank.lines[key][i]
 caption.textContent='“'+message+'”'
 until=now+duration
 allowTalk=now+Math.max(4.1,duration+.55)
 if(!silent)play('voice',key+i,.8)
}
export function tideAudio(s,opts,paused){
 const q=s?.tide
 if(!q){
  if(active){
   for(const a of Object.values(buses))a.pause()
   caption.hidden=true
   active=false
  }
  return
 }
 const {act,progress:p,line,serial:id}=q,now=s.time
 const cinematic=cinema[act]
 if(!active){
  active=true;last='';serial=-1;phase=0;stopped=false
  allowTalk=until=0
  for(const key in variants)delete variants[key]
  play('bed','bed',.103)
 }
 for(const [bus,a] of Object.entries(buses)){
  a.muted=opts.mute||bus==='voice'&&opts.quiet
  if(paused&&!a.paused){a.pause();a.resumeCue=true}
  if(!paused&&stopped&&a.resumeCue){a.resumeCue=false;a.play().catch(()=>{})}
 }
 stopped=paused
 if(paused){caption.hidden=true;return}
 if(act!==last||p+.12<phase){
  last=act;hit=false;spoken=0;clip=false
  if(cinematic){
   until=0
   buses.voice?.pause()
   buses.impact?.pause()
   if(!opts.mute)play('score',act,.55)
  }else if(moves.has(act)&&!opts.mute)play('tell','warn',.22,1+.04*((id||0)%5))
 }
 phase=p
 if(cinematic){
  let slot=p>=cinematic[1]?2:p>=cinematic[0]?1:0
  if(slot>spoken){
   spoken=slot
   speak(act,slot-1,opts.mute||opts.quiet,now,slot===1?2.55:3.3)
  }
  if(!clip&&p>=(act==='death'?.78:.73)){
   clip=true
   if(!opts.mute)play('impact',act==='death'?'dive':act==='molt'?'roar':'slam',.47)
  }
  serial=id
 }else{
  if(id!==serial){
   serial=id
   if(bank.lines[line]&&!cinema[line]&&now>=allowTalk){
    const count=bank.lines[line].length
    const index=variants[line]??(id||0)%count
    variants[line]=(index+1)%count
    speak(line,index,opts.mute||opts.quiet,now,Math.max(1.35,bank.lines[line][index].length*.07))
   }
  }
  if(!hit&&p>=.6&&moves.has(act)){
   hit=true
   if(!opts.mute)play('impact',act,.44,1+((id||0)%5-2)*.042)
  }
 }
 caption.hidden=now>=until
}
