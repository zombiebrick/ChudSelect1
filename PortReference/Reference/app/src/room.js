import {connect} from './net.js'
import {browse,listRoom} from './directory.js'
import {$,ids,titles,modes,names,thumbs} from './art.js'
const valid=s=>typeof s==='string'&&/^[\p{L}\p{N}_ -]{1,16}$/u.test(s)&&s===s.trim()
const modeset=modes.slice(0,-1)
export function identify(app,ui){
 ui.modal('Choose your name','<form id="identity"><p>Friends see this name in the lobby and in matches. Use 1–16 letters, numbers, spaces, dashes or underscores.</p><input id="callsign" maxlength="16" autocomplete="off" required placeholder="Player name"><button class="primary">Enter Chud Select</button></form>',null)
 const input=$('callsign');input.value=app.opts.username||'';input.focus();input.select()
 input.oninput=()=>input.setCustomValidity('')
 $('identity').onsubmit=e=>{
  e.preventDefault();const name=input.value.trim()
  if(!valid(name)){input.setCustomValidity('Choose a valid player name');input.reportValidity();return}
  app.opts.username=name;app.save();ui.close()
 }
}
export function openRoom(app,ui,callbacks){
 let mode=app.mode==='sandbox'?'siege':app.mode,host=false,net,stop,started=false,epoch=0,revision=0,publicRoom=false
 const peers=new Map(),mine={name:app.opts.username,hero:app.hero,ready:false}
 const all=()=>[mine,...peers.values()]
 const closeList=()=>{stop?.();stop=null}
 function clear(){
  closeList()
  if($('partyDeck')){app.view.party(null);$('partyDeck').remove();$('lobby').hidden=false}
  ui.close()
 }
 function cancel(){clear();net?.close();app.net=null;app.names=null;app.sendStage=null}
 function fail(reason){if(net!==app.net)return
  if(started){app.leave()}else cancel()
  ui.modal('Room closed','<p id="reason"></p>');$('reason').textContent=reason
 }
 function options(){
  ui.modal('Play with friends','<div class="row"><button id="host" class="primary">Host room</button><button id="join" class="alt">Join by code</button></div><button id="findParty" class="alt">Browse public rooms</button><p>Private by default. Public rooms advertise the host name and room code to other players.</p>',cancel)
  $('host').onclick=()=>link('')
  $('join').onclick=()=>{
   ui.modal('Join by code','<form id="joinForm"><input id="code" maxlength="5" placeholder="ABCDE" required><button id="go" class="primary">Connect</button></form>',options)
   $('code').focus()
   $('joinForm').onsubmit=e=>{e.preventDefault();link($('code').value.trim().toUpperCase())}
  }
  $('findParty').onclick=()=>{
   ui.modal('Public rooms','<p id="search">Searching for open lobbies…</p><div id="listings"></div><button id="againSearch" class="alt">Refresh</button>',()=>{closeList();options()})
   const seen=new Set()
   $('againSearch').onclick=()=>{closeList();options();$('findParty').click()}
   stop=browse(r=>{
    if(seen.has(r.code)||!valid(r.name)||!modeset.includes(r.mode))return
    seen.add(r.code);$('search').textContent='Choose a lobby to join'
    const b=document.createElement('button');b.className='alt';b.textContent=r.name+'  /  '+titles[modes.indexOf(r.mode)]+'  ·  '+r.size+' online'
    b.onclick=()=>link(r.code);$('listings').append(b)
   })
   const label=$('search');setTimeout(()=>{if(!seen.size)label.textContent='No reachable rooms found. Refresh or join by code.'},8500)
  }
 }
 function publish(){
  revision++
  for(const [id] of peers)net.send({lobby:all(),mode,publicRoom,revision,side:1+[...peers.keys()].indexOf(id)},id)
  show(all(),0)
 }
 function change(hero,ready){
  if(host){Object.assign(mine,{hero,ready});publish()}
  else net.send({select:hero,ready,revision})
 }
 function listing(){
  closeList()
  if(publicRoom)stop=listRoom(()=>({name:mine.name,mode,code:net.code,size:all().length}),msg=>{if($('listed'))$('listed').textContent=msg})
 }
 function show(rows,side){
  if(!$('partyDeck')){
   ui.close();$('lobby').hidden=true
   const el=document.createElement('div');el.id='partyDeck';document.body.append(el)
   el.innerHTML=`<header><div><small>CHUD SELECT &nbsp; / &nbsp; PARTY</small><strong id="hostName"></strong></div>
   <button id="partyCode"></button><button id="visibility"></button><button id="leaveRoom">Leave ×</button></header>
   <section id="tags"></section>
   <footer><div><small id="listed"></small><select id="chooseMode">${modeset.map((m,i)=>'<option value="'+m+'">'+titles[i]+'</option>').join('')}</select></div>
   <div><small id="pickname"></small><div id="picks">${ids.map((h,i)=>'<button title="'+names[i]+'"><img src="'+thumbs[h]+'"></button>').join('')}</div></div>
   <div><small id="connection"></small><div class="row"><button id="lockin">Lock in</button><button class="primary" id="launch">Play</button></div></div></footer>`
   app.back=cancel;$('leaveRoom').onclick=cancel
   $('partyCode').textContent='CODE   '+net.code
   $('partyCode').onclick=async()=>{try{await navigator.clipboard.writeText(net.code);$('partyCode').textContent='Copied · '+net.code}catch{}}
   $('visibility').disabled=$('chooseMode').disabled=!host
   $('visibility').onclick=()=>{publicRoom=!publicRoom;publish();listing()}
   $('chooseMode').onchange=e=>{mode=e.target.value;modeChanged=revision+1;all().forEach(p=>p.ready=false);publish()}
   $('launch').hidden=!host;$('launch').onclick=()=>{if(host&&canStart(all()))play()}
  }
  const own=rows[side]
  app.hero=own.hero;app.mode=mode
  $('hostName').textContent=rows[0].name+'’s lobby'
  $('visibility').textContent=publicRoom?'Public':'Private'
  $('listed').textContent=publicRoom?'Public room':mode==='siege'?'Alternating teams':'Invite by code'
  $('pickname').textContent=names[ids.indexOf(own.hero)]
  $('chooseMode').value=mode
  $('connection').textContent=mode==='duel'&&rows.length>2?'Duel needs two players':rows.filter(p=>p.ready).length+' / '+rows.length+' ready'+(!host?' · Host starts':'')
  $('lockin').textContent=own.ready?'Unlock':'Lock in'
  $('lockin').onclick=()=>{change(own.hero,!own.ready);if(!own.ready&&!app.opts.quiet)app.view.fx.sound('call-'+own.hero)}
  $('launch').disabled=!canStart(rows)
  Array.from($('picks').children).forEach((b,i)=>{
   b.classList.toggle('picked',ids[i]===app.hero);b.disabled=own.ready;b.onclick=()=>change(ids[i],false)
  })
  const tags=rows.map((p,i)=>{
   const tag=document.createElement('div');tag.className=p.ready?'ready':''
   tag.textContent=(i===0?'★ ':'')+p.name+(side===i?' • YOU':'')
   const status=document.createElement('small');status.textContent=(mode==='siege'?(i%2?'RED  /  ':'BLUE  /  '):'')+(p.ready?'LOCKED':'PICKING')
   tag.append(status);return tag
  })
  $('tags').replaceChildren(...tags);app.view.party(rows,tags)
 }
 function canStart(rows){return rows.every(p=>p.ready)&&(mode==='coop'||rows.length>=2)&&(mode!=='duel'||rows.length===2)}
 function play(level=0){
  const rows=all().filter(p=>!p.gone),heroes=rows.map(p=>p.hero),labels=rows.map(p=>p.name)
  const scene=mode==='coop'&&!level?'hub':mode
  epoch++;if(!started)clear();started=true
  app.names=labels;slots=[...peers.keys()].filter(id=>!peers.get(id).gone)
  for(const [id,p] of peers)if(!p.gone)net.send({play:true,heroes,labels,side:rows.indexOf(p),mode:scene,level,epoch},id)
  if(mode==='coop')app.sendStage=play
  callbacks.begin(scene,heroes,0,level,epoch)
 }
 function message(m,id){
  if(net!==app.net||!m||typeof m!=='object')return
  if(host){
   if(m.hello){
    if(started||!valid(m.name)||!ids.includes(m.hello)||peers.has(id)){net.send({closed:true},id);return}
    peers.set(id,{hero:m.hello,name:m.name,ready:false});publish();return
   }
   const p=peers.get(id);if(!p)return
   if(!started){
    if(ids.includes(m.select)&&(!p.ready||m.select===p.hero)&&m.mode===undefined&&(!m.ready||m.revision>=modeChanged)){
     Object.assign(p,{hero:m.select,ready:!!m.ready});publish()
    }
   }else if(m.epoch===epoch)callbacks.receive(m,slots.indexOf(id)+1)
  }else if(m.closed)fail('This match has already started.')
  else if(!started&&Array.isArray(m.lobby)&&m.lobby.every(p=>valid(p?.name)&&ids.includes(p.hero))&&m.lobby[m.side]&&modeset.includes(m.mode)){
   revision=m.revision;mode=m.mode;publicRoom=m.publicRoom;show(m.lobby,m.side)
  }else if(m.play&&m.epoch>epoch&&Number.isInteger(m.side)&&m.side>=1&&Array.isArray(m.heroes)&&m.heroes.every(h=>ids.includes(h))&&m.heroes[m.side]===app.hero&&Array.isArray(m.labels)&&m.labels.every(valid)&&[...modeset,'hub'].includes(m.mode)){
   if(!started)clear();started=true;epoch=m.epoch;app.names=m.labels;callbacks.begin(m.mode,m.heroes,m.side,m.level,epoch)
  }else if(started&&m.epoch===epoch)callbacks.receive(m,0)
 }
 let modeChanged=0,slots=[]
 function link(code){
  if(!code&&$('joinForm'))return
  closeList();host=!code
  ui.modal(host?'Opening room':'Joining room','<p>Connecting…</p>',cancel)
  net=app.net=connect(code,()=>{if(host)publish();else net.send({hello:mine.hero,name:mine.name})},message,fail,id=>{
   if(!peers.has(id))return
   if(started){peers.get(id).gone=true;callbacks.lost(slots.indexOf(id)+1)}
   else{peers.delete(id);publish()}
  })
 }
 options()
}
