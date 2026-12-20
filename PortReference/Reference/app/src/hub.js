import {thumbs,fmt,icon,ids,names} from './art.js'
import {BOSSES} from './combat.js'

// A carved insignia for each encounter. The same marks appear on the stage
// picker, briefing banner, and the boss's life bar during the fight.
const stages=[
 ['Leviathan','#48cdc9','M20 60 6 42l16 6-7-20 17 14 8-30 4 30 13 4 8-21 5 21 15-14-4 17 13 1-15 13-4 18-13 10 4-14-13 6-11-6 3 13-13-13z M26 53l12 6 2 8-10-5z M71 53l-12 6-2 8 10-5z M43 68l5-6 6 6-6 6z'],
]
const pad=n=>String(n).padStart(2,'0')
const sigil=i=>`<svg viewBox="0 0 96 96" aria-hidden="true" class="sigil"><path fill="currentColor" fill-rule="evenodd" d="${stages[i][2]}"/></svg>`
const copyIcon='<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><rect x="8" y="8" width="12" height="13" rx="1"/><path d="M5 16H3V3h12v2"/></svg>'
const iconArrow='<svg width="14" height="16" viewBox="0 0 14 16" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M10 1 3 8l7 7"/></svg>'
const write=(el,text)=>{const value=String(text);if(el.textContent!==value)el.textContent=value}
const heroName=id=>names[ids.indexOf(id)]||'Champion'
const frac=(a,b)=>Math.max(0,Math.min(1,(a||0)/(b||1)))
const ratio=(bar,f)=>{const width=(f*100).toFixed(1)+'%';if(bar.style.width!==width)bar.style.width=width}

export function createHub(app){
 const root=document.createElement('div')
 root.id='raid'
 root.hidden=true
 document.getElementById('arena').append(root)
 root.innerHTML=`
 <section class="raidCamp">
  <div class="raidHeading"><div class="raidTiny">Crab Hunt</div><h1>Co-op <em>hub</em></h1></div>
  <div class="raidMap">
    <div class="raidRegion">
      <div class="raidCoin"></div>
      <div class="raidStage raidTiny"></div>
      <h2 class="raidName"></h2><div class="raidMethod"></div>
    </div>
    <div class="raidInset">
      <div class="raidMeter raidTiny"><b>Dodge the claw · counter within 1.5s</b><span></span></div>
      <div class="raidAction"><button class="primary raidGo"></button><p class="raidWait" hidden>Waiting for the host to start</p></div>
    </div>
  </div>
  <button class="raidLeave"><svg width="17" height="18" viewBox="0 0 20 20" stroke="currentColor" stroke-width="2" fill="none" aria-hidden="true"><path d="M12 2h6v16h-6M2 10h12M7 5l-5 5 5 5"/></svg> Leave hub</button>
  <div class="raidControls"><b><kbd>WASD</kbd> Move</b><b>${icon('rotate')} Drag to aim</b></div>
 </section>
 <section class="raidParty">
   <button title="Copy room code" class="raidCode">
     <span class="raidTiny">Room code</span><b></b>${copyIcon}
   </button>
   <div class="raidTiny raidCount"></div><div class="raidPlayers"></div>
 </section>
 <section class="raidFight" hidden>
   <div class="raidObjective">
    <div class="raidTitle"><i></i><span class="raidTiny"></span><time></time></div>
    <div class="raidCaption"></div>
    <div class="raidBoss" hidden>
       <div class="raidBar"><i></i></div><div class="raidTell"><b></b><span></span></div>
    </div>
   </div>
   <span class="raidMenu"><kbd>Esc</kbd> Menu</span>
   <aside class="raidBuffs"><div></div><div></div></aside>
   <div class="raidRescue" role="status"></div>
 </section>`
 const find=q=>root.querySelector(q),camp=find('.raidCamp'),fight=find('.raidFight'),party=find('.raidParty')
 const codeBtn=find('.raidCode'),codeText=codeBtn.querySelector('b'),codeStatus=codeBtn.querySelector('span')
 const go=find('.raidGo'),wait=find('.raidWait'),players=find('.raidPlayers'),count=find('.raidCount')
 const tileList=Array.from(root.querySelectorAll('[data-level]'))
 const objective=find('.raidObjective'),title=find('.raidTitle span'),clock=find('.raidTitle time')
 const caption=find('.raidCaption'),bossBox=find('.raidBoss'),life=find('.raidBar i')
 const tell=find('.raidTell b'),bossHP=find('.raidTell span'),rescue=find('.raidRescue')
 const [power,haste]=find('.raidBuffs').children
 let selection=1,key='',mapKey='',cachedCrew='',stageKey='',hosting=false,room='',cleared=new Set(),transition=false,copyTimer
 const roster=new Map()
 function select(n){
   selection=1
   if(mapKey===selection+'|'+key)return
   mapKey=selection+'|'+key
   const [name,hue]=stages[selection-1]
   find('.raidRegion').style.setProperty('--hue',hue)
   find('.raidCoin').innerHTML=sigil(selection-1)
   write(find('.raidStage'),'Stage '+pad(selection)+(cleared.has(selection)?'  ·  Cleared':''))
   write(find('.raidName'),name)
   write(find('.raidMethod'),selection===1?'Stormbreak Cove   ·   Nightmare':(3+Math.floor((selection-1)/4))+' waves  ·  '+BOSSES[selection-1].move)
   for(const [i,b] of tileList.entries()){
     b.classList.toggle('cleared',cleared.has(i+1))
     b.classList.toggle('chosen',i+1===selection)
     b.setAttribute('aria-pressed',String(i+1===selection))
   }
 }
 root.addEventListener('click',e=>{
   const b=e.target.closest('button')
   if(!b||transition||camp.hidden)return
   if(b.dataset.level||b.dataset.step)b.blur()
   if(b.dataset.level)select(Number(b.dataset.level))
   if(b.dataset.step)select(selection+Number(b.dataset.step))
   if(b===go&&hosting)app.launch(selection)
   if(b.classList.contains('raidLeave'))app.leave()
 })
 codeBtn.onclick=async()=>{
   clearTimeout(copyTimer)
   try{
     await navigator.clipboard.writeText(room)
     write(codeStatus,'Copied')
   }catch{
     const selection=window.getSelection(),range=document.createRange()
     range.selectNodeContents(codeText);selection.removeAllRanges();selection.addRange(range)
     write(codeStatus,'Copy code')
   }
   copyTimer=setTimeout(()=>write(codeStatus,'Room code'),2100)
 }
 function partyUpdate(crew,team,hub){
   const crewKey=crew.map(p=>p.team+'-'+p.hero).join(',')+'-'+team+'-'+hub
   party.hidden=!hub&&crew.length<=1
   if(cachedCrew!==crewKey){
     cachedCrew=crewKey
     roster.clear()
     players.replaceChildren()
     write(count,'Party  ·  '+crew.length+(crew.length===1?' player':' players'))
     for(const p of crew){
       const row=document.createElement('div')
       row.className='raidMember'
       row.classList.toggle('mine',p.team===team)
       row.innerHTML='<img alt=""><div><div class="raidHero"><b></b><small></small></div><div class="raidBar"><i></i></div></div>'
       const img=row.querySelector('img')
       if(thumbs[p.hero])img.src=thumbs[p.hero]
       else img.hidden=true
       row.querySelector('b').textContent='P'+(p.team+1)+'  '+(p.username||heroName(p.hero))
       const status=row.querySelector('small')
       const badge=[p.team===0&&room?'Host':'',p.team===team?'You':''].filter(Boolean).join(' · ')
       write(status,badge)
       roster.set(p.team,{row,bar:row.querySelector('i'),status,badge})
       players.append(row)
     }
   }
   if(hub)return
   for(const p of crew){
     const {row,bar,status,badge}=roster.get(p.team)
     row.classList.toggle('down',!!p.dead)
     ratio(bar,p.dead?frac(p.revive,1):frac(p.hp,p.maxHp))
     write(status,p.dead?(p.revive?Math.round(p.revive*100)+'%':'Down'):badge)
   }
 }
 function update(s,team,roomCode,completed=[]){
   root.classList.toggle('tideRaid',!!s.tide);const hub=s.mode==='hub'
   if(!hub&&s.mode!=='coop')return hide()
   const crew=s.units.filter(p=>p.kind==='champ'&&!p.disconnected)
   const nextKey=[s.mode,team,roomCode,crew.length,completed.join(',')].join('|')
   if(nextKey!==key||root.hidden){
     const entering=hub&&(camp.hidden||!mapKey||room!==(roomCode||''))
     key=nextKey
     root.hidden=false
     camp.hidden=!hub
     fight.hidden=hub
     root.classList.toggle('inBattle',!hub)
     hosting=team===0
     room=roomCode||''
     codeBtn.hidden=!room||!hub
     write(codeText,room)
     codeBtn.setAttribute('aria-label','Copy room code '+room)
     if(hub){
       cleared=new Set(completed.filter(n=>Number.isInteger(n)&&n>=1&&n===1))
       go.hidden=!hosting
       wait.hidden=hosting
       const solo=crew.length<=1
       go.innerHTML=(solo?'Start solo':'Start stage')+icon('next')
       select(1)
     }
   }
   transition=!!(s.winner!=null)
   partyUpdate(crew,team,hub)
   if(hub)return
   const me=crew.find(p=>p.team===team)
   const foe=s.units.find(p=>p.boss&&!p.dead)
   const stage=Math.min(10,Math.max(1,s.level||1))
   const wave=Math.max(1,s.wave||1)
   if(stageKey!==stage){
     stageKey=stage
     find('.raidTitle i').innerHTML=sigil(stage-1)
   }
   write(clock,fmt(s.time||0))
   write(title,s.tide?'Stormbreak Cove    /    '+crew.length+'P':'Stage '+pad(stage)+'   ·   Wave '+wave+' / '+s.waves)
   bossBox.hidden=!foe
   objective.classList.toggle('versus',!!foe)
   if(foe){
     write(caption,s.bossName||stages[stage-1][0])
     ratio(life,frac(foe.hp,foe.maxHp))
     write(bossHP,Math.ceil(foe.hp)+' / '+foe.maxHp)
     write(tell,s.tide&&foe.exposed?'Core open   ·   '+foe.exposed.toFixed(1)+'s':s.tide&&s.tide.act==='idle'?'Shell   '+Math.floor(s.tide.shell*100)+'%':'Phase '+(foe.phase||1)+(s.bossMove?'  ·  '+s.bossMove:''))
   }else{
     const enemies=s.units.filter(p=>p.team===99999&&!p.dead).length
     write(caption,s.tide&&s.winner===0?'Leviathan slain':s.nextWave>0?'Next wave in '+Math.ceil(s.nextWave)+'s':
       enemies?enemies+(enemies===1?' enemy remaining':' enemies remaining'):'Wave cleared')
   }
   write(power,me?.power>0?'Power +35%  ·  '+Math.ceil(me.power)+'s':'')
   write(haste,me?.haste>0?'Haste  ·  '+Math.ceil(me.haste)+'s':'')
   const down=crew.find(p=>p.dead)
   write(rescue,!down||s.winner!=null?'':me?.dead?(me.revive?'Reviving  '+Math.round(me.revive*100)+'%':s.tide?'Downed  ·  Wait for an ally':'Downed  ·  Revive on the next wave'):
    'Stand beside P'+(down.team+1)+' for 2s to revive')
 }
 function hide(){root.hidden=true;key=cachedCrew=''}
 return {update,hide}
}