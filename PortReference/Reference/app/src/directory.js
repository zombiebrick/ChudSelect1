import {Peer} from 'peerjs'
const prefix='chudselect-mayhem-v17-listing-',size=8
export function listRoom(info,status){
 let peer,closed=false,n=0,start=Math.floor(Math.random()*size)
 const bus=new BroadcastChannel(prefix)
 bus.onmessage=e=>{if(e.data==='find')bus.postMessage(info())}
 function claim(){
  if(closed)return
  if(n===size){status('Public slots busy · use code');return}
  const p=peer=new Peer(prefix+((start+n++)%size),{secure:true,debug:0})
  p.on('open',()=>{if(!closed)status('Public · accepting players')})
  p.on('connection',c=>{c.on('error',()=>{});c.on('open',()=>{if(!closed)c.send(info());setTimeout(()=>c.close(),1800)})})
  p.on('error',e=>{if(closed||p!==peer)return
   if(e.type==='unavailable-id'){p.destroy();claim()}else status('Listing unavailable · use code')
  })
  p.on('disconnected',()=>{if(!closed&&p===peer)status('Listing disconnected')})
 }
 claim()
 return ()=>{closed=true;bus.close();peer?.destroy()}
}
export function browse(receive){
 const bus=new BroadcastChannel(prefix),p=new Peer(prefix+"guest-"+crypto.randomUUID(),{secure:true,debug:0})
 let live=true
 const add=r=>{if(live&&r&&typeof r.name==='string'&&typeof r.code==='string'&&/^[A-Z0-9]{5}$/.test(r.code)&&Number.isInteger(r.size))receive(r)}
 bus.onmessage=e=>add(e.data);bus.postMessage('find')
 p.on('error',()=>{})
 p.on('open',()=>{
  if(!live)return
  for(let i=0;i<size;i++){
   const c=p.connect(prefix+i,{reliable:true})
   c.on('error',()=>{});c.on('data',add)
  }
 })
 return ()=>{live=false;p.destroy();bus.close()}
}
