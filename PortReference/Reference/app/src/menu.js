import rats from './rats.json'
import victory from '../assets/win.json'
import {pigPhoto,setPortrait} from './dream.js'
import { $,logo,icon,ids,names,roles,tint,thumbs,skillURL,keys,modes,titles,goals,fmt } from './art.js'
import {KITS,BROC_SKILLS,ON_FOOT} from './combat.js'
const diffs=['Easy','Normal','Hard']
export const face=h=>`<div class="facepic" style="--c:${tint[ids.indexOf(h)]}"><img alt="" src="${thumbs[h]}"></div>`
const portrait=(h,i,hero)=>`<button data-hero="${h}" aria-label="${names[i]}" class="portrait ${hero===h?'selected':''}" style="--c:${tint[i]}"><span><img src="${thumbs[h]}" alt=""></span><i>${icon('check')}</i></button>`
export const skill=(h,i)=>`<button class="skill" data-ability="${i}" aria-label="${KITS[h].skills[i].name}"><img src="${skillURL(h,i)}" alt=""><kbd>${keys[i]}</kbd></button>`
export function tooltip(el,html){
 let t=$('tip');t.innerHTML=html;t.hidden=false
 let {x,y,width,height}=el.getBoundingClientRect(),w=t.offsetWidth,h=t.offsetHeight
 t.style.left=Math.min(innerWidth-w-10,Math.max(10,x+width/2-w/2))+'px'
 t.style.top=(y-h>16?y-h-12:y+height+18)+'px'
}
export function showInfo(el,h,i){
 let a=i<0?KITS[h].passive:KITS[h].skills[i]
 tooltip(el,`<b>${a.name}</b>${a.desc}<small>${i<0?'Passive':(i===3?'Ultimate · ':'')+a.cd+'s cooldown'+(a.range?' · '+a.range+'m':'')}</small>`)
}
export function menu(game){
 const {view,opts}=game, sound=k=>view.fx.sound(k)
 let hero=game.hero
 const btn=(el,f)=>{if(typeof el==='string') el=$(el);el.onclick=f}
 function hover(el,f){
  el.addEventListener('pointerenter',f);el.addEventListener('focus',f)
  for(let k of ['pointerleave','blur'])el.addEventListener(k,()=>{$('tip').hidden=true})
 }
 function tools(){
  $('tools').innerHTML=['pad',opts.mute?'mute':'audio','gear'].map((n,i)=>`<button class="tool" aria-label="${['How to play',opts.mute?'Enable sound':'Mute sound','Settings'][i]}">${icon(n)}</button>`).join('')
  Array.from($('tools').children).forEach((el,i)=>{
   hover(el,()=>tooltip(el,el.ariaLabel));btn(el,()=>{$('tip').hidden=true;[controls,mute,settings][i]()})
  })
 }
 function mute(){opts.mute=!opts.mute;view.fx.mute(opts.mute);tools();game.save()}
 function pick(id){
  hero=game.hero=id
  view.show(id)
  $('rotate').innerHTML=icon('rotate')+'Drag to rotate'+(id==='burger'?' · Scroll to zoom':'')
  const i=ids.indexOf(id),kit=KITS[id]
  $('portraits').innerHTML=ids.map((id,i)=>portrait(id,i,hero)).join('')
  for(let el of $('portraits').children){
   const h=el.dataset.hero
   hover(el,()=>tooltip(el,`<b>${KITS[h].name}</b>${KITS[h].title}`))
   btn(el,()=>{sound('select');$('tip').hidden=true;pick(h);opts.favorite=h;game.save();if(!opts.quiet)view.anim.speech=sound('call-'+h)})
  }
  let d=$('details')
  d.innerHTML=`<h1>${names[i]}</h1><div class="role"><strong>${roles[i]}</strong><span>${kit.title}</span></div>
  <div id="kit"><button class="skill passive" aria-label="${kit.passive.name}" data-ability="-1">${icon('star')}<kbd>P</kbd></button>${keys.map((_,i)=>skill(id,i)).join('')}</div>`
  d.style.animation='none';void d.clientWidth;d.style.animation=''
  for(let el of $('kit').children){
   let n=Number(el.dataset.ability)
   hover(el,()=>showInfo(el,id,n))
   btn(el,()=>{showInfo(el,id,n);if(n<0)view.anim.attack=0;else {view.preview(n,kit.skills[n].id)}})
  }
 }
 function modesUI(){
  $('modes').innerHTML=modes.map((m,i)=>`<button class="mode ${m===game.mode?'selected':''}" data-mode="${m}">${icon(m)}<span><b>${titles[i]}</b><small>${goals[i]}</small></span></button>`).join('')
  for(let el of $('modes').children)btn(el,()=>{game.mode=el.dataset.mode;modesUI()})
  if(['coop'].includes(game.mode)){
   const coop=game.mode==='coop'
   $('opponent').disabled=false
   $('opponent').innerHTML=icon('friend')+'<span><small>Multiplayer</small><b>Host / Join</b></span>'
   $('play').innerHTML=(coop?'Solo hub':'Solo')+icon('next')
   return
  }
  let solo=game.mode==='sandbox'
  $('opponent').disabled=solo
  $('opponent').innerHTML=icon(solo?'sandbox':game.friend?'friend':'bot')+`<span><small>${solo?'Practice':'Opponent'}</small><b>${solo?'Solo':game.friend?'Friends':game.mode==='ffa'?'3 bots · '+diffs[game.diff]:(game.foe==='random'?'Bot':KITS[game.foe].name.split(' ')[0])+' · '+diffs[game.diff]}</b></span>`+(solo?'':icon('chev'))
  $('play').innerHTML=(game.friend&&!solo?'Online':'Play')+icon('next')
 }
 function enter(){
  game.state='lobby'
  $('arena').hidden=true;$('lobby').hidden=false;close()
  $('brand').innerHTML='Chud <em>Select</em>'
  $('rotate').innerHTML=icon('rotate')+'Drag to rotate'
  view.setMode('menu')
  tools();pick(game.hero);modesUI()
 }
 function close(){$('shade').hidden=true;$('tip').hidden=true;$('box').innerHTML='';game.back=null}
 function modal(title,html,back=close){
  $('tip').hidden=true
  let b=$('box');b.innerHTML=`${back?'<button aria-label="Close" class="close" id="close">'+icon('close')+'</button>':''}${title?'<h2>'+title+'</h2>':''}${html}`
  $('shade').hidden=false;game.back=back;b.scrollTop=0
  if(back)btn('close',back)
  $('shade').onclick=e=>{if(e.target===$('shade')&&back)back()}
 }
 function controls(back=close){
  let lines=[['W A S D','Move relative to the camera'],['Mouse','Turn and aim · drag if the cursor is free'],['LMB','Hold for basic attacks'],['Shift','Hold to sprint'],['X','Hold to crouch · Ctrl also works'],['Space','Jump · clear low projectiles'],['Q E C R','Cast abilities when their cooldowns finish.'],['1 2 3','Pick an ARAM augment'],['1 2 3 4 5','Change champion in Sandbox'],['G','Sandbox · Fill Broccosloan’s rage'],['L','Sandbox · Dismount Kacper'],['T','Reset targets and cooldowns in Sandbox'],['M','Toggle sound effects'],['Esc','Pause or leave the match']]
  modal('How to play',`<div class="grid">${lines.map(([k,t])=>`<span>${k.split(' ').map(s=>'<kbd>'+s+'</kbd>').join(' ')}</span><span>${t}</span>`).join('')}</div>
  <h3 class="label">Crab Hunt</h3><p>Choose Solo Hub or Host / Join. At Stormbreak Cove, right-click or press V to dodge. Keep moving, change direction and avoid red zones. Drenched players take 40% more water damage for 5 seconds. Break the shell, run onto a blue launch pad and strike the orange heart. Collect green springs from kills. Destroy eggs before they hatch. Stand by a downed friend to revive them. Everyone returns to the same hub after each hunt.</p>

  <h3 class="label">First Blood</h3><p>The first knockout ends the duel. In First Blood and Free for All, land the last hit on the floating Chuddle to heal 35%. Walk over a green spring to heal 14%.</p>
  <h3 class="label">Free for All</h3><p>One life each. Last player standing wins. Play against three bots or use Online to host or join a room.</p>
  <h3 class="label">ARAM Mayhem</h3><p>Buy before leaving spawn. B opens the shop. Use Tab to change shelves and 1–6 to buy. Shop again while dead or at your next spawn. Returning to base gives no healing. Abilities still heal. Pick augments with 1–3 at level 1 and every third level. R unlocks at level 6. Defend your Chuddle crab. Push with your minions to break two towers in order, then destroy the giant enemy crab. A red ring marks tower range. Hit a defender inside their tower ring while you’re in it and the tower switches to you until you leave range. Losing towers makes that team’s minions stronger.</p>
  <h3 class="label">Sandbox</h3><p>Fire abilities without waiting for cooldowns. Targets return after each knockout. Choose another champion at any time.</p>`,back)
 }
 function settings(back=close){
  const opt=(k,label)=>`<div class="opt">${label}<button aria-label="${label}" role="switch" aria-checked="${!!opts[k]}" data-opt="${k}" class="toggle ${opts[k]?'on':''}"></button></div>`
  modal('Settings',`<div class="opt">Look sensitivity<input id="sens" type="range" min=".25" max="2.5" step=".05" value="${opts.sens}" aria-label="Look sensitivity"></div>
  ${opt('shake','Camera shake')}${opt('lite','Performance mode')}${opt('stats','GPU and frame times · F3')}${opt('noSap','Hide Sloan screen effects')}${opt('photos','Original photo faces')}${opt('mute','Mute sound effects')}${opt('quiet','Mute character voices')}${opt('noClips','Hide meme effects')}
  <label class="opt">Shhh pig · original screenshot<input style="max-width:50%" type="file" accept="image/*" id="pigfile"></label>
  <label class="opt">Kacper’s book artwork<input style="max-width:50%" type="file" accept="image/*" id="artwork"></label>
  <details><summary>Sound credits · Freesound CC0</summary><p>Trimmed and normalized recordings from tuberatanka #110011, egomassive #536753 (after shyguy014), _MokeyMokey #788783 and BenParamoreAudio #839166.</p></details>
  <p style="margin-top:1.2em">Music is off. ${game.state==='lobby'?'Drag your champion to inspect the model.':'Face changes apply next match.'}</p>`,back)
  $('pigfile').onchange=e=>{const f=e.target.files[0];if(f){const r=new FileReader();r.onload=()=>pigPhoto(r.result);r.readAsDataURL(f)}}
  $('artwork').onchange=e=>{const f=e.target.files[0];if(f){const r=new FileReader();r.onload=()=>setPortrait(r.result);r.readAsDataURL(f)}}
  $('sens').oninput=e=>{opts.sens=+e.target.value;game.save()}
  for(let el of document.querySelectorAll('[data-opt]'))btn(el,()=>{
    let k=el.dataset.opt
    if(k==='mute')mute();else opts[k]=!opts[k]
    if(k==='photos'&&game.state==='lobby'){view.refresh();pick(hero)}
    if(k==='lite')view.resize()
    el.classList.toggle('on',opts[k]);el.setAttribute('aria-checked',opts[k]);game.save()
  })
 }
 function opponent(){
  let a=game.foe,d=game.diff
  modal('Choose opponent',`<h3 class="label">Bot difficulty</h3>
   <div class="row" style="margin-top:0" id="diff">${diffs.map((s,i)=>`<button class="choice ${d===i?'selected':''}">${s}</button>`).join('')}</div>
   <h3 class="label" id="rival"></h3>
   <div class="picks" id="foe"><button class="portrait" data-hero="random" aria-label="Random" style="font-family:Punch"><span style="font-size:3em;height:auto">?</span></button>${ids.map((h,i)=>portrait(h,i,a)).join('')}</div>
   <div class="row"><button class="alt" id="invite">${icon('friend')} Play online</button><button class="primary" id="bot">Use bot</button></div>`)
  const refresh=()=>{
   $('rival').textContent=a==='random'?'Random champion':KITS[a].name
   Array.from($('diff').children).forEach((el,i)=>el.classList.toggle('selected',i===d))
   for(let el of $('foe').children)el.classList.toggle('selected',el.dataset.hero===a)
  }
  Array.from($('diff').children).forEach((el,i)=>btn(el,()=>{d=i;refresh()}))
  for(let el of $('foe').children)btn(el,()=>{a=el.dataset.hero;refresh()})
  refresh()
  btn('bot',()=>{game.foe=a;game.diff=d;game.friend=false;close();modesUI()})
  btn('invite',()=>{game.friend=true;modesUI();game.online()})
 }
 function pause(){
  let me=game.me(),sandbox=game.mode==='sandbox'
  const kit=KITS[me.hero]
  const active=me.broc?BROC_SKILLS:me.human?ON_FOOT:kit.skills
  modal('Match menu',`<p>${game.net?'Your online match is still running.':goals[modes.indexOf(game.mode)]}</p>
   <h3 class="label">${me.broc?"Incredible Brocclk":me.human?"Kacper on foot":kit.name}</h3>
   <div class="grid">${[kit.passive,...active].map((a,i)=>`<span><kbd>${i===0?'P':keys[i-1]}</kbd></span><span><strong style="color:#ffdb59">${a.name}</strong> · ${a.desc}</span>`).join('')}</div>
   <div class="row"><button class="alt" id="how">Controls</button><button class="alt" id="cfg">Settings</button>${sandbox?'<button class="alt" id="reset">Reset</button>':''}</div>
   <div class="row"><button class="alt" id="quit">Leave match</button><button class="primary" id="resume">Resume</button></div>`,game.resume)
  btn('how',()=>controls(pause));btn('cfg',()=>settings(pause))
  btn('quit',game.leave);btn('resume',game.resume)
  if(sandbox)btn('reset',()=>{game.reset();game.resume()})
 }
 function finish(s,team){
  const win=s.winner===s.units[team].team,duel=s.mode==='duel',ffa=s.mode==='ffa'
  modal('',`<div class="center"><div class="roomTitle">${titles[modes.indexOf(s.mode)]} · ${fmt(s.time)}</div>
  ${win?'<img alt="Victory dance" style="height:min(27vh,215px);margin:.7em auto;border:2px solid #deaf5e;border-radius:4px" src="'+(s.units[team]?.hero==='rat'&&!opts.noClips?rats[0]:victory)+'">':''}
  <div class="winners" style="color:${win?'#ffdb29':'#ff726e'}">${win?'Victory!':'Defeat'}</div><p>${ffa?'P'+(s.winner+1)+' · ':''}${s.scores?(win?'Your team':'The opposing team'):s.units[s.winner]?.username|| (s.units[s.winner]?KITS[s.units[s.winner].hero].name:'The storm')} ${ffa?'is the last one standing!':duel?'drew first blood!':'cracked the enemy core!'}</p>
  <p>${ffa?'Your knockouts · '+s.units[team].kills:s.scores?s.scores[team%2]+' – '+s.scores[1-team%2]:s.units[team].kills+' – '+s.units[1-team].kills}</p>
  <div class="row"><button class="alt" id="quit">Champion select</button>${game.net?'':'<button class="primary" id="again">Rematch</button>'}</div></div>`,null)
  btn('quit',game.leave);if(!game.net)btn('again',()=>game.start(game.hero,s.units[1].hero))
 }
 btn('rooms',game.online);btn('opponent',()=>['coop'].includes(game.mode)?game.online():opponent());btn('play',()=>game.friend&&!['coop','sandbox'].includes(game.mode)?game.online():game.start())
 document.addEventListener('pointerdown',()=>view.fx.unlock(),{capture:true})
 document.addEventListener('click',e=>{if(e.target.closest('button'))sound('click')},true)
 document.addEventListener('pointerover',e=>{if(e.target instanceof HTMLButtonElement)sound('hover')})
 return {enter,pick,mute,modal,close,controls,settings,finish,pause,modesUI}
}
