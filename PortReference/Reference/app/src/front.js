import {$,ids,names,roles,icon} from './art.js'
export function front(app,ui){
 const title=document.createElement('div')
 title.id='front'
 $('lobby').append(title)
 title.innerHTML=`<div id="embers"></div><div class="mast">
 <div class="edition"><i></i> UNDERWORLD ASCENSION <i></i></div>
 <h1>CHUD<br><em>SELECT</em></h1>
 <nav>
 <button id="multi">${icon('friend')}Play with friends <b>›</b></button>
 <button id="solo">${icon('bot')}Solo play <b>›</b></button>
 <button id="practice">${icon('sandbox')}Training ground <b>›</b></button>
 </nav>
 <div class="extras"><button id="guide">Controls</button><button id="options">Settings</button><button id="showcase">Watch demo</button><button id="exitApp">Quit</button></div>
 </div>
 <div id="featured"><button aria-label="Previous champion">‹</button><div><small></small><strong></strong></div><button aria-label="Next champion">›</button></div>
 <div class="bar"><span id="netmark"></span><span id="hunts"></span><span>WINDOWS &nbsp; / &nbsp; 2.3</span></div>`
 for(let i=0;i<44;i++){
  const spark=document.createElement('i')
  spark.style.cssText='left:'+Math.random()*100+'%;animation-duration:'+(5+9*Math.random())+'s;animation-delay:-'+Math.random()*15+'s'
  $('embers').append(spark)
 }
 const home=document.createElement('button')
 home.id='returnHome';home.textContent='‹  Main menu';$('lobby').append(home)
 const visible=()=>$('lobby').classList.contains('atTitle')&&!$('lobby').hidden
 let changed=0,focus=0
 function preview(step){
  const i=(ids.indexOf(app.hero)+step+5)%5
  if(step){ui.pick(ids[i]);app.opts.favorite=ids[i];app.save()}
  $('featured').querySelector('strong').textContent=names[i]
  $('featured').querySelector('small').textContent=roles[i]
  changed=performance.now()
 }
 function enter(){
  $('lobby').classList.add('atTitle');$('tip').hidden=true
  let count=0
  try{count=JSON.parse(localStorage.gbCleared||'[]').length||0}catch{}
  $('hunts').textContent=count?'LEVIATHAN DEFEATED':'STORMBREAK COVE'
  preview(0)
 }
 function select(online=false){
  $('lobby').classList.remove('atTitle');$('tip').hidden=true;app.friend=online
  if(online&&app.mode==='sandbox')app.mode='coop'
  ui.modesUI()
  if(online)$('opponent').innerHTML=icon('friend')+'<span><small>Invite friends</small><b>Host / Join</b></span>'
 }
 $('featured').firstElementChild.onclick=()=>preview(-1)
 $('featured').lastElementChild.onclick=()=>preview(1)
 $('multi').onclick=()=>{select(true);app.online()}
 $('solo').onclick=()=>{if(app.mode==='sandbox')app.mode='coop';select()}
 $('practice').onclick=()=>{app.mode='sandbox';select()}
 $('guide').onclick=()=>ui.controls()
 $('options').onclick=()=>ui.settings()
 $('showcase').onclick=()=>{select();$('watch').click()}
 $('exitApp').onclick=()=>typeof window.chudQuit==='function'?window.chudQuit():window.close()
 home.onclick=enter
 function status(){$('netmark').textContent=navigator.onLine?'●   NETWORK CONNECTED':'○   OFFLINE';$('netmark').style.color=navigator.onLine?'#b5daa1':'#faa'}
 addEventListener('online',status);addEventListener('offline',status);status()
 addEventListener('keydown',e=>{
  if($('lobby').hidden||!$('shade').hidden||e.repeat||e.target.tagName==='INPUT')return
  if(e.code==='Escape'&&!visible()){enter();e.stopImmediatePropagation()}
  if(!visible())return
  if(e.code==='ArrowUp'||e.code==='ArrowDown'){
   const list=title.querySelectorAll('nav button'),idx=[...list].indexOf(document.activeElement)
   focus=idx<0?0:(idx+(e.code==='ArrowUp'?2:1))%3
   list[focus].focus();e.preventDefault()
  }
  if(e.code==='ArrowLeft'||e.code==='ArrowRight'){e.preventDefault();preview(e.code==='ArrowLeft'?-1:1)}
  if(e.code==='Enter'&&!e.target.closest('button')){$('multi').click();e.preventDefault()}
 },true)
 enter()
}
