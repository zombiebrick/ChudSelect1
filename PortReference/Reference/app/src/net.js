// A star topology keeps all guest traffic on the authoritative host.
// PeerJS handles signalling. After pairing, gameplay travels over the data channel.
import { Peer } from 'peerjs'
import { deflateSync, inflateSync, strToU8, strFromU8 } from 'fflate'

const prefix='chudselect-v17-'
const letters='ABCDEFGHJKMNPQRSTUVWXYZ23456789'
const randomId=n=>Array.from(crypto.getRandomValues(new Uint8Array(n)),x=>letters[x%letters.length]).join('')
const noServer='Couldn’t reach the room service. Check your connection and try again.'
const noRoom='Room not found. Check the code and make sure the host still has the room open.'
const lost='Connection to the room host was lost.'
const maxLength=524288

// Small messages need no compression. Deflate larger snapshots and bound the
// destination buffer before decoding. PeerJS binary framing handles fragmentation.
function pack(message){
  const json=JSON.stringify(message)
  if(json.length<512)return '+'+json
  const bytes=strToU8(json)
  if(bytes.length>maxLength)throw Error('Snapshot too large')
  const compressed=deflateSync(bytes,{level:2})
  const packet=new Uint8Array(compressed.length+4)
  new DataView(packet.buffer).setUint32(0,bytes.length)
  packet.set(compressed,4)
  return packet.buffer
}
function unpack(packet){
  if(typeof packet==='string'&&packet[0]==='+'&&packet.length<=maxLength)return JSON.parse(packet.slice(1))
  if(!(packet instanceof ArrayBuffer)||packet.byteLength<5||packet.byteLength>maxLength+1024)throw Error()
  const size=new DataView(packet).getUint32(0)
  if(!size||size>maxLength)throw Error()
  const raw=inflateSync(new Uint8Array(packet,4),{out:new Uint8Array(size)})
  if(raw.length!==size)throw Error()
  return JSON.parse(strFromU8(raw))
}

export function connect(code,onopen,onmessage,onerror,onleave=()=>{}){
  const host=!code
  code=host?randomId(5):String(code).toUpperCase().replace(/[\s-]/g,'')
  const room=prefix+code,id=host?room:prefix+'guest-'+randomId(16)
  const links=new Map(),pending=new Map()
  let peer,channel,closed=false,ready=false,dialing=false
  let startTimer,waitTimer,heartbeat,retryTimer
  const handle={code,send,close,get connected(){return ready&&!closed}}

  function post(to,kind,content){
    channel.postMessage({from:id,to,kind,content})
  }
  function announce(){
    if(closed||ready)return
    ready=true
    clearTimeout(waitTimer)
    onopen()
  }
  function close(){
    if(closed)return
    closed=true
    removeEventListener('pagehide',close)
    clearTimeout(startTimer)
    clearTimeout(retryTimer)
    clearTimeout(waitTimer)
    clearInterval(heartbeat)
    for(const timer of pending.values())clearTimeout(timer)
    pending.clear()
    for(const [key,link] of links){
      try{
        if(link.conn)link.conn.send('bye')
        else post(key,'bye')
      }catch{}
    }
    links.clear()
    channel?.close()
    peer?.destroy()
  }
  function fail(text){
    if(closed)return
    close()
    onerror(text)
  }
  function remove(key,link,reason=lost){
    if(closed||links.get(key)!==link)return
    links.delete(key)
    link.conn?.close()
    if(host)onleave(key)
    else fail(reason)
  }
  function heartbeatTick(){
    const now=Date.now()
    for(const [key,link] of links){
      if(now-link.seen>26000){remove(key,link);continue}
      try{
        if(link.conn)link.conn.send('pulse')
        else post(key,'pulse')
      }catch{remove(key,link)}
    }
  }

  // Serialize each snapshot once for all remote players. Same-origin tabs can
  // consume a single structured clone, even in a room with both transports.
  function send(message,target){
    if(closed||!ready)return false
    let packet,local=false,sent=false
    for(const [key,link] of links){
      if(target!=null&&key!==target)continue
      if(!link.conn){local=true;continue}
      if(packet===undefined)packet=pack(message)
      try{
        link.conn.send(packet)
        sent=true
      }catch{remove(key,link)}
    }
    if(local&&!closed){
      post(host?(target??'*'):room,'data',message)
      sent=true
    }
    return sent
  }

  // A local tab first discovers the host, then chooses exactly one path.
  // Discovery never reserves a seat. The host keeps listening on both paths.
  function onLocal({data:m}){
    if(closed||!m||typeof m.from!=='string'||m.from===id)return
    if(m.to!==id&&(host||m.to!=='*'))return
    if(host){
      if(m.kind==='discover'){post(m.from,'offer');return}
      if(m.kind==='join'){
        if(links.get(m.from)?.conn)return
        links.set(m.from,{seen:Date.now()})
        post(m.from,'accept')
        announce()
        return
      }
    }else{
      if(m.from!==room)return
      if(m.kind==='offer'&&!dialing&&!ready){
        dialing=true
        clearTimeout(startTimer)
        clearTimeout(retryTimer)
        peer?.destroy()
        post(room,'join')
        return
      }
      if(m.kind==='accept'&&!ready&&dialing&&!pending.size){
        links.set(room,{seen:Date.now()})
        announce()
        return
      }
    }
    const link=links.get(m.from)
    if(!link||link.conn)return
    link.seen=Date.now()
    if(m.kind==='bye')remove(m.from,link)
    else if(m.kind==='data')onmessage(m.content,m.from)
  }

  function bind(conn){
    if(closed){conn.close();return}
    const key=host?(conn.peer||randomId(16)):room
    const link={conn,seen:Date.now()}
    function stopWaiting(){
      clearTimeout(pending.get(conn))
      pending.delete(conn)
    }
    function disconnected(){
      if(closed)return
      const waiting=pending.has(conn)
      stopWaiting()
      if(waiting&&!host)fail('Direct connection failed. Try a new room or another network.')
      else remove(key,link)
    }
    function activate(){
      if(closed||!pending.has(conn))return
      stopWaiting()
      if(links.has(key)){conn.close();return}
      link.seen=Date.now()
      links.set(key,link)
      if(host)conn.send('accept')
      announce()
    }
    pending.set(conn,setTimeout(()=>{disconnected();conn.close()},25000))
    conn.on('open',()=>{if(host)activate()})
    conn.on('data',packet=>{
      if(closed)return
      if(!host&&packet==='accept'){activate();return}
      if(links.get(key)!==link)return
      link.seen=Date.now()
      if(packet==='bye'){remove(key,link);return}
      if(packet==='pulse')return
      let message
      try{message=unpack(packet)}
      catch{remove(key,link,'Incompatible game data. Use the same game version as the host.');return}
      onmessage(message,key)
    })
    conn.on('close',disconnected)
    conn.on('error',disconnected)
  }

  function unavailable(){
    if(closed)return
    if(!host){
      if(!ready&&!dialing)fail(noServer)
      return
    }
    // Loss of signalling need not interrupt already-open data channels.
    if(!ready)fail(noServer)
    if(peer?.disconnected&&!peer.destroyed&&!retryTimer){
      retryTimer=setTimeout(()=>{
        retryTimer=null
        if(!closed&&peer.disconnected&&!peer.destroyed){
          try{peer.reconnect()}catch{unavailable()}
        }
      },3500)
    }
  }
  function begin(){
    if(closed||(!host&&dialing))return
    try{peer=new Peer(id,{secure:true,debug:0})}
    catch{unavailable();return}
    peer.on('open',()=>{
      if(closed)return
      if(host){announce();return}
      if(dialing)return
      dialing=true
      try{bind(peer.connect(room,{reliable:true,serialization:'binary'}))}
      catch{fail(noRoom)}
    })
    peer.on('connection',conn=>{
      if(host)bind(conn)
      else conn.close()
    })
    peer.on('error',e=>{
      if(closed)return
      if(e.type==='unavailable-id'){fail('That room code is taken. Create another room.');return}
      if(e.type==='peer-unavailable'){
        if(!host&&!ready)fail(noRoom)
        return
      }
      unavailable()
    })
    peer.on('disconnected',unavailable)
  }

  if(!/^[A-Z0-9]{5}$/.test(code)){
    queueMicrotask(()=>fail('Enter the five letters and numbers in the room code.'))
    return handle
  }
  addEventListener('pagehide',close)
  try{
    channel=new BroadcastChannel(room)
    channel.onmessage=onLocal
    if(!host)post(room,'discover')
  }catch{channel=null}
  startTimer=setTimeout(begin,channel&&!host?480:0)
  waitTimer=setTimeout(()=>{
    fail(dialing?'Couldn’t connect to that room. Check the code or try another network.':noServer)
  },host?15000:26000)
  heartbeat=setInterval(heartbeatTick,3000)
  return handle
}
