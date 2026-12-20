import ratvoice from './ratvoice.json'
import voiceBank from './ironvoice.json'
import spray from '../assets/spray.json'
import calls from '../assets/calls.json'
import lock from './lock.json'
calls.burger=lock;Object.assign(voiceBank,ratvoice);Object.assign(calls,voiceBank)
// Griddle Bridge arena VFX. CC0 Wyzowl & Kenney one-shots from the original HTML.
import * as T from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import samples from '../assets/sounds.json';
// CC0 smoke, fire and debris sheets and contact decals bundled in the uploaded GriddleBridge.
import textures from '../assets/fxtextures.json';

const PI=Math.PI, TAU=2*PI, {sin,cos,abs,sqrt,random,min,max,atan2}=Math;
const rng=(a,b)=>a+random()*(b-a), choose=a=>a[Math.floor(random()*a.length)];
const W=0xfffce1,Y=0xffde45,O=0xff8428,R=0xff383c,P=0xc97762,V=0x9569aa,B=0x47b8df,M=0x6ed8bc,G=0x9ee74b;
const spirit=0x58e0c8,abyss=0x153b41,curse=0xab6dee;
const ink={broc:G,claw:Y,quake:O,five:G,finish:O,mower:G,gnaw:Y,ink:W,burger:O,burgerball:O,sauce:0xd73f19,chud:0xff4920,moderator:0x83dffc,spaceglider:0x98adff,
 kaiser:spirit,mace:spirit,shards:spirit,siphon:spirit,curse,soul:0x58eaba,rat:V,pickle:G,crab:M,ketchup:R,grease:O,rush:Y,inferno:O,harvest:0x9cee48,bloom:0xffdd69,buckshot:G,brine:G,jar:G,hop:G,whip:P,bait:Y,swarm:V,dive:V,chill:M,napfield:M,bigsleep:0xd395ff,calm:M,drift:M};
const teamPalette=[0x3ad0ff,0xff4559,0xffcd3d,0xae75ff];
const teamColor=(team=0)=>teamPalette[abs(team)%teamPalette.length];

// Sound recipes are short stacks of transients, tonal accents and tails.
// Entries are sample name, volume, pitch and onset time.
const sounds={
 slamHit:'slam .54 .74,wood .53 .77',
 broc:'rumble .6 .78,riser .49 .96,stretch .5 .53 .16,wood .56 .58 .4,snap .44 .58 .88,whoosh_slow .64 .81 1.04',
 roar:'k_hurt .66 .37,rumble_short .52 .71,boom_strong .72 .69,imp_heavy .59 .66 .05',
 claw:'swish_hard .64 .67,scissors .47 .48 .035,snap .35 .62 .081',
 mower:'rwhoosh .59 .57,ratchet_l .31 .6',
 quake:'drum .49 .52,imp_deep .78 .88,wood .51 .52 .033',
 five:'wood .61 .47,stretch .47 .78,whoosh_med .64 .57 .06',
 finish:'riser .59 1.76,whoosh_slow .54 1.55',
 shed:'snap .59 .48,drip .29 .65',
 shrink:'deflate .66 .92,spring .34 1.45 .21,pop_small_out .38 1.68 .5',
 seethe:'k_hurt .36 .73,power_up .43 1.05',
 pulse:'imp_deep .36 1.17,drum .29 .72 .124',
 gnaw:'wood .57 .66,snap .47 .91 .027,imp_med .52 .47 .042',
 bober:'swish_hard .59 .76,splash .32 .9 .02,wood .36 .76 .057',
 tome:'wood .61 .79,slam .45 1.13,shimmer .34 .87 .064',
 cannon:'boom_med .61 .66,clack .61 .88,splash .49 1.35 .044',

 leaves:'wood .42 .8,swish_soft .31 .65,pop_small_out .25 .69 .047,rwhoosh .11 1.8 .025',
 hover:'tick .18 1.4',click:'snap .32 1.4,pop_small .23 1.3', select:'shutter .3 1.3,whoosh_fast .31 1.35',
 start:'drum .6 1,riser .38 1.4,burst .57 .92 .43',
 win:'lvl .7 1,cheer .47 1 .15,boom_med .5 .83',lose:'fail .68 .95,imp_deep .6 .83',
 augment:'k_level .65 1,sparkle .46 1 .06,zip_in .3 1.5',
 burger:'pop_small_out .31 .68,swish_soft .16 1.8',rat:'swish .32 1.34,scissors .12 1.48',
 kaiser:'whoosh_med .45 .72,imp_deep .21 .93 .045',soul:'zip_soft .18 .7,glass .09 .65',
 burgerball:'whoosh_med .56 .83,pop_big_out .45 .66,splash .14 1.27 .07',
 chud:'rwhoosh .29 1.68,clack .52 1.44,clack .32 1.76 .065,snap .53 .72 .15',
 flick:'scissors .53 1.44,swish .4 1.6',stamp:'slam .69 .8,imp_deep .56 .76',coffee:'inflate .38 1.23,glass .34 1.41 .09',returnCat:'riser .56 1.26,shimmer .56 .91 .29',
 stand:'wood .48 .72,rwhoosh .6 .8,glass .53 .76 .09',eagle:'whoosh_med .51 .75,imp_heavy .52 .78 .09,boom_med .41 .69 .11',stomp:'imp_heavy .48 .84,wood .32 .68 .035',
 moderator:'clack .34 .96,glass .17 1.15 .42,shimmer .23 1.03 .89',
 lock:'clack .38 .71,zip_in .3 1.36',
 greave:'k_step .32 .65,clack .195 .69 .009,imp_deep .12 1.17',
 rustle:'swish_soft .17 1.24,k_step .16 1.19,wood .07 1.56',paw:'k_step .1 1.66',
 sprout:'wood .37 .72,snap .4 .97 .04,imp_med .24 .65',harvestImpact:'imp_deep .7 .72,wood .64 .58 .014,boom_med .39 1.07 .044',
 spaceglider:'riser .44 1.26,whoosh_slow .53 .78 .11,rumble_short .31 .91',
 mace:'whoosh_med .62 .62,rwhoosh .4 1.15',iron:'slam .61 .87,clack .4 .48,imp_deep .44 .83 .05',
 shards:'glass .38 .48,scissors .39 .53 .06,swish_hard .46 .63 .04',
 siphon:'rwhoosh .62 .84,drip .22 .53 .18,imp_deep .31 .91 .22',
 curse:'power_down .33 .58,zip_in .51 .54,whoosh_slow .37 .91 .07',
 steal:'k_revive .49 .56,whoosh_slow .38 .84,glass .44 .57 .17',
 reload:'ratchet_l .34 .68,clack .23 .91 .28',loaded:'shutter .35 1.22',
 combo:'snap .41 .68,imp_deep .5 1.06 .025,drip .29 .93 .045',
 wetHit:'pop_med_in .2 .86,drip .115 1.53',thornHit:'wood .58 .79,snap .43 1.31,imp_med .41 .84 .03',
 clawHit:'scissors .17 .88,imp_light_soft .27 1.27',dreamHit:'glass .21 .93,imp_light_soft .16 .86',
 ironHit:'clack .24 .66,imp_med .33 .86',
 pickle:'k_shoot .77 .61,wood .65 .57,snap .36 1.33 .018,imp_deep .3 1.36 .04',crab:'swish_soft .41 .64,zip_soft .36 1.26,shimmer .18 .71',
 tower:'zip_out .51 .49,boom_med .45 1.32', minion:'snap .11 1.1',
 hit:'imp_med .52 1.2,k_hit .33 1.4',heavy:'imp_heavy_firm .7 .85,imp_deep .56 1.6',hurt:'k_hurt .34 1',
 splat:'pop_big_in .58 .65,splash .45 1.32',step:'k_step .14 1.3', swim:'splash .145 1.4',
 ketchup:'pop_big .75 .67,stretch .34 1.65,splash .45 1.34', grease:'splash .46 .56,whoosh_slow .76 .65,rumble_short .49 1.26',
 rush:'slam .78 .91,imp_heavy .73 .67,rumble_short .57 .94 .045',inferno:'riser .62 1.85,whoosh_slow .89 .5,rumble .66 .95,boom_strong .52 1.2 .23',
 buckshot:'whoosh_slow .57 1.19,wood .44 .53 .24,snap .45 .6 .34',jar:'swish_soft .57 .74,wood .69 .57 .34,imp_deep .46 .92 .37',
 hop:'riser .44 2.16,swish_hard .58 .79,wood .48 .81',harvest:'whoosh_slow .62 .79,riser .47 1.25 .05,swish .36 .87 .54',
 whip:'swish_hard .83 .74,snap .84 1.1 .08,clack .4 1.2 .09',bait:'rumble_short .66 .74,imp_deep .75 .73,swish_hard .48 .76 .06',pounce:'rwhoosh .74 1.32,imp_med .65 1 .14',
 dive:'shutter .29 1.49,clack .31 1.64 .21',swarm:'rumble .64 .56,riser .73 .64 .21,rwhoosh .64 .48 .84,stretch .4 .59 1.25',
 strike:'snap .7 1.49,clack .43 1.82 .024',ignite:'snap .62 .93,whoosh_slow .71 .87 .06,rumble_short .44 .98 .17',
 misfire:'clack .51 1.2,clack .31 1.54 .143',ashwind:'swish_soft .63 .48,whoosh_slow .4 .5 .11',
 nicrush:'imp_deep .96 .65,boom_med .75 .76 .03,glass .34 .57 .1,swish_hard .61 .51 .23',
 brand:'snap .34 1.74,swish_soft .45 1.85',crash:'wood .41 .64,rumble_short .41 .65',
 chill:'pop_med_in .63 .75,swish_soft .54 .68,shimmer .4 .91 .04',napfield:'whoosh_slow .67 .53,shimmer .56 .58 .1,inflate .35 .68 .12',
 jump:'whoosh_med .46 1.14,k_step .34 .74',land:'imp_heavy_firm .41 .76,k_step .54 .91',drift:'shimmer .72 .68,glass .45 .55 .1,whoosh_slow .44 .68',bigsleep:'power_down .58 .69,riser .53 .67,shimmer .69 .58 .12,glass .46 .73 .18',
 boom:'slam .63 1.05,boom_strong .72 .8,rumble_short .52 .9',magic:'pop_big_in .62 .7,sparkle .5 .73',surface:'boom_med .57 1.23,pop_big_out .58 .63',
 death:'k_downed .66 .9,deflate .5 1,poof .32 .78',spawn:'k_revive .56 1.03', poof:'poof .37 1.4'
};
// Separate budgets for voices, locomotion, strikes and impacts. A swarm of
// distant attacks should never consume the player's nearby audio cues.
const soundGaps={pulse:.57,gnaw:.094,claw:.159,quake:.3,seethe:4,confirm:.047,shatter:.14,alert:1.4,hover:.085,click:.075,select:.11,step:.108,greave:.135,paw:.147,rustle:.108,swim:.145,sprout:.155,moderator:1.45,leaves:.45,
 jump:.29,land:.34,tower:.32,minion:.63,hit:.17,hurt:.48,heavy:.235,boom:.57,
 surface:.35,magic:.41,death:.42,poof:.58,stomp:.114,pickle:.176,burger:.128,rat:.178,kaiser:.27,crab:.265,
 reload:.6,loaded:.57,combo:.67,spawn:.77,splat:.27,wetHit:.18,clawHit:.16,thornHit:.165,ironHit:.21,dreamHit:.23};
const timbres={
 burger:['pop_med_in .29 .94,zip_soft .095 1.8','pop_small .28 .61,drip .085 1.82'],
 rat:['swish_soft .36 1.46','swish_hard .31 1.32,snap .12 1.36'],
 crab:['zip_in .23 1.19,swish_soft .21 .77','swish .28 1.29,glass .136 .94'],
 pickle:['k_shoot .69 .73,clack .53 .8,splash .31 1.54 .02','pop_big_out .61 .72,wood .65 .68,imp_deep .44 1.46 .031'],
 kaiser:['swish_hard .45 .57,clack .19 .44','whoosh_fast .47 .53,imp_light_soft .21 .77'],
 wetHit:['splash .14 1.66,pop_med .18 .7'],thornHit:['imp_heavy_firm .44 1.11,snap .51 1.28,splash .39 .94 .05'],
 clawHit:['swish_hard .18 1.42,k_hit .21 1.28'],dreamHit:['pop_big_in .15 .92,shimmer .12 1.43'],
 ironHit:['imp_heavy .33 .78,glass .1 .48'],heavy:['imp_deep .46 1.33,imp_heavy .51 .87'],
 hit:['imp_light_soft .39 .94,clack .19 1.03'],step:['k_step .116 1.12']
};
const bodySounds={burger:'wetHit',rat:'clawHit',pickle:'thornHit',crab:'dreamHit',kaiser:'ironHit'};
const taps=new Set(Object.keys(bodySounds)),impacts=new Set([...Object.values(bodySounds),'hit','splat','heavy']);
function mixer(camera){
 let beat=0,lastBeat=0,lastVoice
 function crack(local,rapid,heavy,x,z,confirm=false){
  if(!ctx||muted)return
  const d=Math.hypot(camera.position.x-x,camera.position.z-z)
  const now=ctx.currentTime
  if(!local&&(d>23||now<(played.remoteSpray||0)))return
  if(!local)played.remoteSpray=now+.103
  const j=(++beat)%8,key='spray'+j
  if(!decoded[key]){
   const pcm=new Int16Array(Uint8Array.from(atob(spray[j]),ch=>ch.charCodeAt(0)).buffer)
   const b=decoded[key]=ctx.createBuffer(1,pcm.length,24000)
   b.getChannelData(0).set(Float32Array.from(pcm,v=>v/32768))
  }
  const src=ctx.createBufferSource(),gain=ctx.createGain(),pan=ctx.createStereoPanner()
  const at=local?Math.min(now+.065,Math.max(now,lastBeat+(rapid?.047:.105))):now
  if(local)lastBeat=at
  src.buffer=decoded[key];src.playbackRate.value=(heavy?.79:rapid?1.12:1)*rng(.963,1.045)
  pan.pan.value=local?rng(-.095,.095):Math.tanh((x-camera.position.x)*.11)*.6
  gain.gain.value=(local?1:.31/(1+(d/14)**2))*(heavy?.49:rapid?.31:.4)
  src.connect(gain);gain.connect(pan);pan.connect(master);pan.connect(room);src.start(at)
 }

 let ctx,master,room,muted=false,played={},decoded={},voices=0,nextVoice=0,last={},tokens=6,refill=0;
 function warmVoice(id){
  const raw=atob(calls[id][0]),bytes=new Uint8Array(raw.length)
  for(let i=0;i<raw.length;i++)bytes[i]=raw.charCodeAt(i)
  const pcm=new Int16Array(bytes.buffer),buf=decoded['call-'+id]=ctx.createBuffer(1,pcm.length,24000)
  const dst=buf.getChannelData(0)
  for(let i=0;i<pcm.length;i++)dst[i]=pcm[i]/32768
 }
 function unlock(){
  if(ctx){if(ctx.state==='suspended')ctx.resume().catch(()=>{});return}
  if(!window.AudioContext&&!window.webkitAudioContext)return;
  try{
   ctx=new (window.AudioContext||window.webkitAudioContext)();
   {
   const length=Math.ceil(ctx.sampleRate*.51),buf=ctx.createBuffer(1,length,ctx.sampleRate)
   const a=buf.getChannelData(0)
   for(let i=0;i<length;i++)a[i]=(2*random()-1)*Math.sin(Math.PI*i/length)**1.8
    decoded.inhale=buf
   }
   const pending=Object.keys(calls)
   function warm(){
    const id=pending.pop()
    if(!decoded['call-'+id])warmVoice(id)
    if(pending.length)idle()
   }
   function idle(){
    if(window.requestIdleCallback)window.requestIdleCallback(warm,{timeout:400})
    else setTimeout(warm,70)
   }
   for(const id of ['goodflint','goodflint2','badflint','badflint2','niccall','smogcough'])if(calls[id])warmVoice(id)
   if(pending.length)idle()
   const compressor=ctx.createDynamicsCompressor();
   compressor.threshold.value=-15; compressor.ratio.value=5; compressor.attack.value=.004; compressor.release.value=.15;
   master=ctx.createGain();master.gain.value=muted?0:.76;master.connect(compressor);compressor.connect(ctx.destination);
   // Short outdoor early reflections add weight without masking the next hit.
   room=ctx.createConvolver();
   const impulse=ctx.createBuffer(2,Math.floor(ctx.sampleRate*.39),ctx.sampleRate);
   for(let i=0;i<2;i++){
    const b=impulse.getChannelData(i);
    for(let j=0;j<b.length;j++){
     const sec=j/ctx.sampleRate;
     if(sec>.037)b[j]=(random()*2-1)*Math.exp(-sec*16)*.087;
    }
    b[Math.floor(ctx.sampleRate*(.026+.003*i))]=.85;
    b[Math.floor(ctx.sampleRate*(.049-.005*i))]=-.48;
   }
   room.buffer=impulse;
   const lp=ctx.createBiquadFilter(),tail=ctx.createGain();
   lp.type='lowpass';lp.frequency.value=3100;tail.gain.value=.32;
   room.connect(lp);lp.connect(tail);tail.connect(master);
   for(const [key,b64] of Object.entries(samples)){
    const raw=atob(b64),arr=new Uint8Array(raw.length);
    for(let i=0;i<arr.length;i++)arr[i]=raw.charCodeAt(i);
    ctx.decodeAudioData(arr.buffer,b=>decoded[key]=b,()=>{});
   }
  }catch{}
 }
 function mute(m){muted=m;if(master)master.gain.setTargetAtTime(m?0:.76,ctx.currentTime,.008)}
 function sound(key,x,z,vol=1){
  if(!ctx||!master||muted||typeof key!=='string')return;
  const now=ctx.currentTime;
  const spatial=Number.isFinite(x)&&Number.isFinite(z);
  let pan=0,d=0;
  const voice=key.startsWith('call-'),basic=taps.has(key),impact=impacts.has(key);
  if(spatial){
   const dx=x-camera.position.x,dz=z-camera.position.z;
   d=Math.hypot(dx,dz);
   const ambient=['greave','rustle','paw','step','swim','leaves','jump','land','minion','poof'].includes(key);
   if(d>(ambient?15:basic||impact?26:46))return;
   vol*=1/(1+Math.pow(max(0,d-6)/(ambient?5.1:basic||impact?7.25:11.5),2));
   if(vol<.065)return;
   const e=camera.matrixWorld.elements;
   pan=.68*(dx*e[0]+dz*e[2])/(d+1);
  }
  if((played[key]??-1)>now&&key!=='call-burger')return;
  if(voice){
   // Restrict vocalisations to occasional local reactions. Unknown champions
   // have no voice data and must not interrupt the combat renderer.
   const id=key.slice(5),rare=id==='crab'||id==='rat';
   if(!calls[id]||vol<.64||d>10||spatial&&now<nextVoice)return;
   played[key]=now+(rare?4.2:2.6);
   if(spatial&&random()>.67)return;
   nextVoice=now+rng(32,55);
   played[key]=now+(spatial?(rare?rng(78,116):rng(44,71)):2);
  }else{
   const secondary=impact||basic||['paw','rustle','greave','hurt','minion','poof','step','swim','leaves'].includes(key);
   const family=impact?'impact':basic?'basic':key;
   if((played['family'+family]??-1)>now)return;
   if(spatial){
    tokens=min(7,tokens+(now-refill)*14);refill=now;
    if(key!=='moderator'&&tokens<(secondary?(d>12?3.5:1.9):.4))return;
    tokens-=secondary?.88:.63;
    vol*=basic?.71:impact?.85:.9;
   }
   played[key]=now+(soundGaps[key]??(spatial?.28:.1));
   if(impact||basic)played['family'+family]=now+(impact?.109:.089);
  }
  if(voices>26&&spatial&&!voice&&key!=='moderator')return;
  const bus=ctx.createStereoPanner?ctx.createStereoPanner():ctx.createGain();
  if(bus.pan)bus.pan.value=pan;
  bus.connect(master);
  if(room&&Number.isFinite(x)&&!['step','swim','minion'].includes(key))bus.connect(room);
  function envelope(v,t,len){
   const g=ctx.createGain();g.connect(bus);
   g.gain.setValueAtTime(.0001,t);g.gain.linearRampToValueAtTime(v*vol,t+.004);
   g.gain.setValueAtTime(v*vol,t+len*.55);g.gain.exponentialRampToValueAtTime(.0001,t+len);
   return g;
  }
  function chirp(f,h,t,len,v,type='sine'){
   const osc=ctx.createOscillator();osc.type=type;
   osc.frequency.setValueAtTime(f,now+t);osc.frequency.exponentialRampToValueAtTime(h,now+t+len);
   osc.connect(envelope(v,now+t,len));osc.start(now+t);osc.stop(now+t+len);
  }
  if(key==='cough'){
   if(decoded.cough){
    const cough=ctx.createBufferSource();cough.buffer=decoded.cough
    cough.playbackRate.value=1.11+random()*.15
    cough.connect(envelope(.83,now,.81));cough.start(now)
   }
   return
  }
  if(key==='cue'){chirp(653,1210,0,.074,.088);return}
  if(key==='ignite'){
   const buf=decoded.inhale
   const src=ctx.createBufferSource(),filter=ctx.createBiquadFilter()
   src.buffer=buf;filter.type='bandpass';filter.Q.value=1.9
   filter.frequency.setValueAtTime(680,now);filter.frequency.exponentialRampToValueAtTime(3250,now+.42)
   src.connect(filter);filter.connect(envelope(.48,now,.58));src.start(now)
  }
  if(key==='ignite'){chirp(739,988,0,.083,.086);chirp(988,1479,.092,.13,.085)}
  if(key==='misfire')chirp(310,91,.06,.24,.096,'triangle')
  if(key==='heartbeat'){
   chirp(103,47,0,.139,.16);chirp(89,39,.132,.125,.098);return
  }
  if(key==='nicrush'){chirp(154,32,0,.44,.36);chirp(76,33,.13,.67,.25)}
  if(key==='ignite')for(let i=0;i<9;i++)chirp(2900+random()*900,440,.044*i,.025,.026,'triangle')
  if(key.startsWith('call-')){
   if(lastVoice)lastVoice.stop()

   const id=key.slice(5),[data,levels]=calls[id]
   if(!decoded[key])warmVoice(id)
   const src=ctx.createBufferSource(),gain=ctx.createGain()
   lastVoice=src;src.buffer=decoded[key];gain.gain.value=(voiceBank[id]||id==='burger'||id.startsWith('rush')?.93:.37)*vol
   src.connect(gain);gain.connect(bus);src.start(now)
   return ()=>{
    const f=(ctx.currentTime-now)*60,i=Math.floor(f)
    if(f>=levels.length||muted||src!==lastVoice)return -1
    return (levels[i]||0)*(1-f+i)+(levels[i+1]||0)*(f-i)
   }
  }
  if(key==='moderator'){
   // Inharmonic, independently damped bronze modes. Double strike, then a
   // lower resolving bell as the lettering in the doorbell clip appears.
   for(const [at,pitch,level] of [[0,1,1],[.34,1.014,.71],[.79,.797,1.13]]){
    for(const [hz,weight,tail] of [[489,.055,1.42],[978,.128,1.65],[985,.036,1.29],[1174,.079,.92],[1480,.044,.79],[2026,.062,.57],[2664,.043,.34],[3763,.027,.18]]){
     const osc=ctx.createOscillator(),g=ctx.createGain(),t=now+at
     osc.frequency.value=hz*pitch
     g.gain.setValueAtTime(.0001,t)
     g.gain.exponentialRampToValueAtTime(level*vol*weight,t+.002)
     g.gain.exponentialRampToValueAtTime(.0001,t+tail)
     osc.connect(g);g.connect(bus);osc.start(t);osc.stop(t+tail+.005)
    }
   }
  }
  if(key==='pickle'||key==='cannon')chirp(key==='pickle'?202:148,47,.006,.167,.147,'triangle')
  if(key==='thornHit')chirp(144,63,.01,.115,.102)
  if(key==='roar')for(let j=0;j<4;j++)chirp(168+j*41,39+j*23,.046*j,.69,.05,'triangle')
  if(key==='shrink')chirp(582,87,.031,.45,.063)
  if(key==='bober')for(let j=0;j<3;j++)chirp(630+j*127,1130,.081*j,.063,.062)
  if(key==='chud'){for(const [i,n] of [587,880,1174,466].entries())chirp(n,n*.98,.04+i*.073,.135,.09,'triangle')}
  if(key==='crab'||key==='chill'){const f=choose([587,740,880]);chirp(f,f*.98,0,.105,.056);chirp(f*1.5,f*1.47,.043,.14,.038)}
  if(key==='eagle'||key==='stamp')chirp(173,38,.04,.36,.19)
  if(key==='whip'||key==='dive')chirp(213,43,.02,.17,.105,'triangle')
  if(key==='jar'||key==='harvest')for(let j=0;j<4;j++)chirp(320+70*j,86,j*.052,.08,.07)
  if(key==='mace'||key==='siphon')for(let j=0;j<3;j++)chirp(141+j*51,74+j*22,.084*j,.37,.082)
  if(key==='recharged'){for(let j=0;j<3;j++)chirp([523,659,784][j],[523,659,784][j],.064*j,.22,.076)}
  if(key==='shatter'){chirp(1450,923,0,.13,.095);chirp(2240,2180,.029,.2,.053);chirp(179,56,0,.136,.18)}
  if(key==='confirm')chirp(1240,754,0,.049,.077)
  if(key==='lock'){chirp(395,755,0,.094,.11);chirp(755,990,.126,.13,.095)}
  if(key==='greave')chirp(98,43,0,.084,.073)
  if(key==='spaceglider')chirp(87,288,.08,.54,.12,'triangle');
  if(key==='iron'||key==='ironHit'||key==='shards'){
   const v=key==='iron'?.123:.044;
   chirp(302,217,.02,.32,v);chirp(772,727,.024,.19,v*.37);chirp(96,47,0,.21,v);
  }
  if(key==='curse'||key==='siphon'||key==='steal'){
   chirp(176,48,0,.43,.138,'triangle');chirp(108,259,.078,.56,.044);
  }
  if(key==='alert'){
   for(const t of [0,.165,.33]){
    chirp(650,970,t,.113,.22,'triangle');chirp(325,485,t,.12,.12);
   }
   return;
  }
  if(key==='click'||key==='select')chirp(500,1120,0,.068,.076);
  if(key==='heavy'||key==='boom'||key==='inferno'||key==='death'||key==='rush'){
   const long=key==='boom'||key==='inferno';
   chirp(167,38,0,long?.23:.14,.33);
   chirp(83,42,.033,long?.54:.21,.24,'triangle');
   chirp(492,75,0,.054,.17,'triangle');
  }
  if(key==='stomp'||key==='buckshot'||key==='hop')chirp(159,43,0,.138,.14,'triangle');
  if(key==='harvestImpact')chirp(122,36,0,.42,.19)
  if(key==='chill'||key==='bigsleep')chirp(354,118,0,.21,.116,'triangle');
  if(!sounds[key])return;
  let layers=sounds[key];
  const variants=timbres[key];
  if(variants){
   const count=variants.length+1;
   const next=last[key]===undefined?floorVariant(count):(last[key]+1+floorVariant(count-1))%count;
   last[key]=next;if(next)layers=variants[next-1];
  }
  function floorVariant(n){return Math.floor(random()*n)}
  const pitch=rng(.918,1.087),gain=rng(.88,1.02);
  for(let layer of layers.split(',')){
   if(voices>32)break;
   let [k,v,rate,t]=layer.split(' '),buf=decoded[k];if(!buf)continue;
   const src=ctx.createBufferSource(),g=ctx.createGain();
   src.buffer=buf;src.playbackRate.value=Number(rate)*pitch*rng(.97,1.03);g.gain.value=vol*gain*Number(v);
   src.connect(g);g.connect(bus);src.onended=()=>voices--;voices++;src.start(now+(+t||0));
  }
 }
 return {crack,sound,mute,unlock};
}

// One atlas and two streaming batches serve all transient geometry.
const SOLID=0,SOFT=1,STAR=2,PUFF=3,FLAME=4,RAY=8,DROP=9,SPARK=10,SPLAT=11,NOVA=14,HALO=15;
function makeAtlas(){
 const canvas=document.createElement('canvas');canvas.width=canvas.height=2048;
 const c=canvas.getContext('2d',{willReadFrequently:true});
 for(let k=0;k<16;k++){
  c.save();c.scale(2,2);c.translate(k%8*128+64,Math.floor(k/8)*128+64);c.fillStyle=c.strokeStyle='#fff';
  function dot(x,y,r){c.beginPath();c.arc(x,y,r,0,TAU);c.fill()}
  function spike(n,r,s,offset=0){
   c.beginPath();
   for(let i=0;i<n*2;i++){const a=offset+i*PI/n,l=i%2?r:s;c.lineTo(sin(a)*l,cos(a)*l)}
   c.fill();
  }
  switch(k){
   case SOLID:c.fillRect(-64,-64,128,128);break;
   case SOFT:{
    let g=c.createRadialGradient(0,0,0,0,0,62);
    for(const [r,a] of [[0,1],[.19,.72],[.5,.23],[.84,.028],[1,0]])g.addColorStop(r,'rgba(255,255,255,'+a+')');
    c.fillStyle=g;dot(0,0,63);break;
   }
   case STAR:spike(4,12,62);dot(0,0,12);break;
   case PUFF:for(let i=0;i<7;i++)dot(29*sin(i*TAU/7),29*cos(i*TAU/7),rng(21,31));dot(0,0,39);break;
   case FLAME:c.fill(new Path2D('M-10 59 Q-61 39 -44 -5 Q-42 15 -31 16 Q-12 7 -27 -50 Q-4 -41 -2 -20 Q10 -34 7 -62 Q47 -35 29 5 Q38 9 48 -17 Q61 46 -10 59Z'));break;
   case RAY:spike(5,31,62,PI);break;
   case DROP:c.scale(1,.88);dot(0,0,60);break;
   case SPARK:c.fill(new Path2D('M0 -62 L48 15 L0 62 L-48 15Z'));break;
   case SPLAT:dot(0,0,31);for(let i=0;i<12;i++){c.rotate(TAU/12);const r=rng(2,10),l=rng(33,51);dot(0,l,r);c.fill(new Path2D('M-16 21 L-'+r+' '+l+' L'+r+' '+l+' L16 21 Z'))}break;
   case NOVA:spike(12,27,62);break;
   case HALO:c.lineWidth=7;c.beginPath();c.arc(0,0,57,0,TAU);c.stroke();break;
  }
  c.restore();
 }
 const map=new T.CanvasTexture(canvas);
 map.flipY=false;map.generateMipmaps=false;map.minFilter=T.LinearFilter;
 // A common 8 x 8 layout keeps every billboard and decal in the same two draw calls.
 function atlasImage(name,copy){
  const image=new Image();
  image.onload=()=>{
   copy((dst,x=0,y=0,w=image.width)=>{
    const i=dst%8*256,j=(dst>>3)*256;
    c.clearRect(i,j,256,256);
    c.drawImage(image,x,y,w,w,i,j,256,256);
   });
   map.needsUpdate=true;
  };
  image.src=textures[name];
 }
 atlasImage('atlas',put=>{
  for(let i=0;i<40;i++)put(16+i,(i%8)*256,256+(i>>3)*256,256);
  for(let i=0;i<4;i++)put(56+i,(i%2)*128,1536+(i>>1)*128,128);
  put(PUFF,0,256,256);put(FLAME,1024,256,256);put(STAR,768,0,256);
  put(RAY,256,0,256);put(SPARK,256,0,256);put(NOVA,1024,0,256);
  put(DROP,256,1536,128);put(HALO,1280,0,256);
  put(62,512,0,256);put(63,512,1536,256);
 });
 atlasImage('splat',put=>put(SPLAT));
 atlasImage('scorch',put=>put(60));
 atlasImage('ring',put=>put(61));
 // Slots 5–7 form a looping floret sprite sheet. 12 is the Sloan portrait,
 // 13 is a page of Polish text. All use the same particle draw call.
 for(let i=-1;i<=1;i++){
  c.save();c.translate(256*(6+i)+128,128);c.rotate(.23*i);c.scale(1,.92+.06*abs(i))
  c.lineCap='round'
  for(let j=-2;j<=2;j++){
   c.beginPath();c.moveTo(0,92);c.lineTo(j*6,22);c.lineTo(j*33,-28)
   c.lineWidth=31;c.strokeStyle='#548334';c.stroke()
   c.lineWidth=18;c.strokeStyle='#b9ec5f';c.stroke()
  }
  for(let j=0;j<94;j++){
   const a=j*2.4,d=sqrt(1-j/94),x=93*d*cos(a),y=-39+58*d*sin(a),r=18+5*sin(3*j)
   const g=c.createRadialGradient(x-4,y-7,0,x,y,r)
   g.addColorStop(0,'#a1e238');g.addColorStop(1,'#195127')
   c.fillStyle=g;c.beginPath();c.arc(x,y,r,0,TAU);c.fill()
  }c.restore()
 }
 c.save();c.translate(1280,256)
 c.fillStyle='#6c2030';c.fillRect(5,7,246,242);c.fillStyle='#ffe6ab';c.fillRect(12,15,232,222)
 c.fillStyle='#7a1723';c.font='bold 33px serif';c.fillText('BÓBR',69,64)
 c.font='italic 17px serif';c.fillText('Księga pierwsza',55,96)
 for(let j=0;j<11;j++)c.fillRect(32,111+j*10,161+24*sin(j*2),4)
 c.restore()
 const face=new Image()
 face.onload=()=>{
  c.save();c.translate(1024,256);c.beginPath();c.ellipse(128,128,116,119,0,0,TAU);c.clip()
  c.drawImage(face,0,0,256,256)
  for(let side of [-1,1]){
   const x=128+side*63
   const g=c.createRadialGradient(x,71,0,x,71,31)
   g.addColorStop(0,'#fff7aa');g.addColorStop(.22,'#ff3709');g.addColorStop(1,'#ef000000')
   c.fillStyle=g;c.fillRect(x-32,37,64,68)
  }
  c.restore();map.needsUpdate=true
 }
 face.src=SLOAN
 return map;
}
const colorCache=new Map();
function tint(c){if(!colorCache.has(c))colorCache.set(c,new T.Color(c));return colorCache.get(c)}
function batch(scene,camera,map,add=false){
 const geo=new T.BufferGeometry(),N=add?8000:28000;
 function attr(name,size){const a=new T.BufferAttribute(new Float32Array(N*size),size).setUsage(T.DynamicDrawUsage);geo.setAttribute(name,a);return a}
 const pos=attr('position',3),rgba=attr('color',4),uv=attr('uv',2);
 let idx=new Uint16Array(N*1.5);
 for(let i=0,j=0;i<N;i+=4){idx[j++]=i;idx[j++]=i+1;idx[j++]=i+2;idx[j++]=i;idx[j++]=i+2;idx[j++]=i+3}
 geo.setIndex(new T.BufferAttribute(idx,1));
 const mat=new T.MeshBasicMaterial({vertexColors:true,map,depthWrite:false,transparent:true,side:T.DoubleSide,fog:false,toneMapped:false,blending:add?T.AdditiveBlending:T.NormalBlending});
 mat.forceSinglePass=true;
 const mesh=new T.Mesh(geo,mat);mesh.frustumCulled=false;mesh.visible=false;mesh.renderOrder=add?12:11;scene.add(mesh);
 let n=0;
 function begin(){n=0}
 function end(){
  mesh.visible=n>0;if(!n)return;
  geo.setDrawRange(0,n*1.5);
  for(const a of [pos,rgba,uv]){a.clearUpdateRanges();a.addUpdateRange(0,n*a.itemSize);a.needsUpdate=true}
 }
 function v(x,y,z,c,a,u=.0625,b=.0625){
  if(n>=N)return;
  const col=tint(c);pos.setXYZ(n,x,y,z);rgba.setXYZW(n,col.r,col.g,col.b,a);uv.setXY(n++,u,b)
 }
 function sprite(k,x,y,z,w,h,c,a,rot=0,ground=false){
  let s=sin(rot),d=cos(rot),e=camera.matrixWorld.elements;
  // Let the shoulder camera pass through a blast without filling the screen.
  if(!ground){
   const dist=(e[12]-x)*e[8]+(e[13]-y)*e[9]+(e[14]-z)*e[10];
   if(dist<.16)return;
   a*=min(1,(dist-.16)/max(.74,w*.79));
  }
  let ux=ground?1:e[0],uy=ground?0:e[1],uz=ground?0:e[2],rx=ground?0:e[4],ry=ground?0:e[5],rz=ground?-1:e[6];
  let X=(ux*d+rx*s)*w*.5,Y=(uy*d+ry*s)*w*.5,Z=(uz*d+rz*s)*w*.5,
      I=(rx*d-ux*s)*h*.5,J=(ry*d-uy*s)*h*.5,K=(rz*d-uz*s)*h*.5;
  const u=(k%8)*.125+.001,b=Math.floor(k/8)*.125+.001;
  v(x-X+I,y-Y+J,z-Z+K,c,a,u,b);v(x+X+I,y+Y+J,z+Z+K,c,a,u+.123,b);
  v(x+X-I,y+Y-J,z+Z-K,c,a,u+.123,b+.123);v(x-X-I,y-Y-J,z-Z-K,c,a,u,b+.123);
 }
 function ring(x,y,z,r,w,c,a,from=0,len=TAU,falloff=false){
  const steps=Math.ceil(len*6.5);
  for(let i=0;i<steps;i++){
   for(let j=0;j<4;j++){
    const f=(i+(j===1||j===2?1:0))/steps,d=from+len*f,h=falloff?sin(PI*f):1,l=j<2?r:r-w*h;
    v(x+sin(d)*l,y,z+cos(d)*l,c,a*h);
   }
  }
 }
 // Ribbon perpendicular to both the travel axis and the view axis.
 function line(x,y,z,X,Y,Z,width,c,a,w2=width,a2=a){
  const d=camera.matrixWorld.elements,dx=X-x,dy=Y-y,dz=Z-z;
  let u=dy*d[10]-dz*d[9],h=dz*d[8]-dx*d[10],k=dx*d[9]-dy*d[8],l=.5/(Math.hypot(u,h,k)||1);u*=l;h*=l;k*=l;
  v(x+u*width,y+h*width,z+k*width,c,a);v(X+u*w2,Y+h*w2,Z+k*w2,c,a2);
  v(X-u*w2,Y-h*w2,Z-k*w2,c,a2);v(x-u*width,y-h*width,z-k*width,c,a);
 }
 return {begin,end,v,sprite,ring,line};
}

// Shared instanced spell props. These have real volume when the player circles around them.
function props(scene){
 const meshes={},node=new T.Object3D();
 function bake(key,make,limit=48){
  const parts=[];
  function add(geo,color,x,y,z,sx=1,sy=1,sz=1,rx=0,ry=0,rz=0){
   const g=geo.index?geo.toNonIndexed():geo;
   g.deleteAttribute('uv');g.scale(sx,sy,sz).rotateX(rx).rotateZ(rz).rotateY(ry).translate(x,y,z);
   const col=new T.BufferAttribute(new Float32Array(g.getAttribute('position').count*3),3);
   const c=tint(color);
   for(let i=0;i<col.count;i++)col.setXYZ(i,c.r,c.g,c.b);
   parts.push(g.setAttribute('color',col));
  }
  const ball=(...a)=>add(new T.SphereGeometry(1,key==='swarm'?7:10,key==='swarm'?5:7),...a);
  const drum=(c,x,y,z,r,h)=>add(new T.CylinderGeometry(r,r,h,14),c,x,y,z);
  make(ball,drum,add);
  const mesh=meshes[key]=new T.InstancedMesh(mergeGeometries(parts),new T.MeshLambertMaterial({vertexColors:true,emissive:0x231424}),limit);
  mesh.count=0;mesh.frustumCulled=false;mesh.visible=false;scene.add(mesh);
 }
 bake('page',(b,d,add)=>{
   for(const side of [-1,1]){
    add(new T.BoxGeometry(1,1,1),side===1?0xfff5ce:0xc41838,.162*side,0,0,.33,.027,.47,0,0,side*.24)
    for(let j=0;j<3;j++)add(new T.BoxGeometry(1,1,1),0xc59245,.16*side,.034,j*.065,.19,.018,.013,0,0,side*.24)
   }
 },128)
 bake('eagle',(b,d,add)=>{
   b(0xfff9dd,0,0,0,.39,.43,1.18);b(0xffffff,0,.28,1,.31,.35,.44)
   b(0xffae17,0,.19,1.43,.18,.14,.35)
   for(let side of [-1,1]){
    b(0x190f0c,side*.19,.35,1.29,.052,.052,.056)
    for(let i=0;i<10;i++){
     const x=.35+.215*i
     b(i>6?0xda1231:0xfff6e1,side*x,.38*Math.sin(x*1.61),.18-i*.076,.255,.095,1.16-i*.039,0,-side*(.12+i*.048),side*.2)
    }
   }
 },16)
 bake('swarm',b=>{
  b(0x433947,0,.38,0,.38,.34,.58);
  b(0x53404f,0,.49,.29,.38,.36,.36);
  b(0xae9290,0,.40,.53,.23,.16,.22);
  b(P,0,.5,.73,.095,.07,.065);
  b(P,.06,.31,-.77,.056,.056,.45,0,-.18);
  b(P,.23,.35,-1.29,.049,.053,.27,.22,-.5);
  for(const s of [-1,1]){
   b(0x58374b,.31*s,.74,.2,.18,.18,.09);b(P,.31*s,.74,.25,.133,.133,.067);
   b(0xff6823,.173*s,.56,.588,.088,.076,.061,0,0,s*.36);b(0x371a50,.167*s,.56,.63,.04,.049,.035);
   b(0xfff7ea,.045*s,.35,.72,.043,.075,.047);
   b(P,.21*s,.14,.18,.102,.079,.149);b(P,.205*s,.14,-.36,.102,.079,.149);
  }
 },80);
 // Broccosloan. Buds and branching stalks share a single instanced mesh per spell.
 function floret(add,y=0,scale=1,dense=false){
  function bud(x,h,z,r,color){
   add(new T.IcosahedronGeometry(1),color,x*scale,y+h*scale,z*scale,r*scale,r*.88*scale,r*scale,h*6,x*9,z*8);
  }
  add(new T.CylinderGeometry(.076,.12,.59,9),0x90ad48,0,y-.154*scale,0,scale,scale,scale);
  const n=dense?15:9;
  for(let i=0;i<n;i++){
   const a=i*2.39996,d=.295*sqrt(i/n),X=sin(a)*d,Z=cos(a)*d,h=.33-d*.63;
   add(new T.CylinderGeometry(.035,.056,.34,6),i%2?0x849c36:0x6d8126,X*scale*.5,y+scale*(h-.137),Z*scale*.5,scale,scale,scale,atan2(d,.24),a);
   bud(X,h,Z,.163,[0x26451b,0x385625,0x344c13][i%3]);
   for(let k=0;k<(dense?10:5);k++){
    const q=a+k*2.4,l=.122*sqrt((k+1)/(dense?10:5));
    bud(X+sin(q)*l,h+.112-l*.21,Z+cos(q)*l,.071+.013*sin(19*i+k*5),[0x8c9c34,0x3e7126,0x5f8525,0x41611b,0x819531][(i+k)%5]);
   }
  }
 }
 function husk(add,angle,dist,base,length,r,tilt,col){
  const x=sin(angle)*dist,z=cos(angle)*dist;
  add(new T.ConeGeometry(r,length,6),col,x,base,z,1,1,.38,tilt,angle);
  add(new T.ConeGeometry(r*.13,length*.92,4),0x829d42,x*1.06,base,z*1.06,1,1,1,tilt,angle);
 }
 bake('floret',(b,d,add)=>floret(add),34);
 bake('jar',(b,d,add)=>{
  b(0x283725,0,.36,0,.445,.379,.445);
  b(0x576626,0,.57,0,.367,.51,.367);
  for(let i=0;i<13;i++){
   const a=i*2.4;
   husk(add,a,.377,.36,.93+.16*sin(i*8),.134,1.13+.42*sin(i*4),i%2?0x334815:0x486327);
   husk(add,a+.15,.341,.595,.97+.13*cos(i*5),.124,-.11+.18*cos(i*7),i%2?0x466728:0x2b4d22);
   b(i%3?0x92ba25:0xcce550,.34*sin(a),.777+.083*cos(i*7),.34*cos(a),.072,.087,.072);
  }
  floret(add,.99,.96,true);
 },12);
 bake('leaf',(b,d,add)=>{
  add(new T.OctahedronGeometry(1),0x547125,0,0,0,.41,1,.12,.13,.14,.05);
  add(new T.ConeGeometry(.061,1.98,4),0x8b9639,0,0,.075,1,1,1,.13,.14,.05);
 },192);
 bake('chill',(b,d,add)=>{
  add(new T.CapsuleGeometry(.24,.48,6,14),W,0,0,0);
  b(0x19e797,0,.24,0,.244,.249,.244);d(0x19e797,0,.12,0,.244,.24);d(0x2285ab,0,0,0,.247,.035);
  for(let i=0;i<4;i++){const a=i*TAU/4;b(W,.231*sin(a),.253,.231*cos(a),.058,.12,.028,0,a,.16)}
 });
 bake('bait',(b,d,add)=>{
  add(new T.CylinderGeometry(1,1,.38,10,1,false,-.58,1.16),Y,0,0,-.55);
  for(const [x,z,r] of [[-.08,-.14,.091],[.23,.17,.121],[-.21,.19,.083],[.047,.03,.054]]){
   b(0xfe8b1a,x,.187,z,r,.026,r);b(0xfe8b1a,x,-.187,z,r,.026,r);
  }
  b(0xf9940f,-.16,.03,.43,.102,.102,.046);b(0xf9940f,.113,-.045,.426,.073,.073,.047);
 });
 // Hot sesame buns, folded cheese corners and charred edges. These rotate in
 // flight, so the silhouettes must read from behind and from either flank.
 bake('burgerball',(b,d,add)=>{
  b(0xbb641f,0,-.264,0,.598,.149,.598);
  d(0xe29a47,0,-.222,0,.578,.089);
  d(0x54311f,0,-.095,0,.625,.196);
  d(0xe1a12f,0,.007,0,.591,.046);
  d(0xa43116,0,.087,0,.571,.115);
  for(let j=0;j<18;j++){
   const a=j*TAU/18,x=sin(a),z=cos(a);
   b(j%2?0x481f11:0x662e19,x*.565,-.088,z*.565,.132,.101,.086,.08,a);
   b([0x427721,0x77a52e,0x728723][j%3],x*.532,.126+sin(a*4.5)*.035,z*.532,.177,.047,.152,sin(j)*.32,a,cos(j)*.19);
  }
  for(let j=0;j<4;j++){
   const a=j*PI/2+.39;
   add(new T.BoxGeometry(.31,.054,.32),0xffb12e,.502*sin(a),-.026,.502*cos(a),1,1,1,.31,a+.58,.11);
  }
  b(0xdf873b,0,.236,0,.621,.255,.621);
  b(0xf19d51,0,.27,0,.596,.228,.596);
  for(let j=0;j<34;j++){
   const a=j*2.39996,d=.532*sqrt((j+.4)/34);
   b(0xffdfa4,d*sin(a),.272+.23*sqrt(1-d*d/.355),d*cos(a),.017,.011,.047,.19,a+.7*cos(j));
  }
 },32);
 bake('boot',(b,d,add)=>{
  // Local Y is height above contact. Dense sole, toe cap and eyelets.
  add(new T.BoxGeometry(1.12,.219,1.85),0x271f24,0,.149,-.209);
  b(0x1a1820,0,.172,.536,.634,.143,.891);
  for(let j=0;j<7;j++){
   const z=-.98+j*.352;
   add(new T.BoxGeometry(1.04,.107,.174),0x17151b,0,.061,z,1,1,1,0,j%2?.098:-.098);
  }
  b(0x461c11,0,.519,.151,.596,.487,1.188);
  b(0x752f1c,0,.592,.538,.579,.387,.792);
  b(0xb73c1a,0,.577,.881,.557,.354,.48);
  add(new T.CylinderGeometry(.568,.611,1.47,14),0x582518,0,1.087,-.52,1,1,1.04,-.083);
  d(0x281d1b,0,1.73,-.578,.631,.28);
  d(0xad4a23,0,1.616,-.578,.657,.134);
  d(0x20191a,0,1.886,-.578,.493,.093);
  for(let j=0;j<5;j++){
   const y=.754+j*.155,z=.467-j*.106;
   for(let s of [-1,1]){
    b(0xd1924b,.278*s,y,z,.066,.061,.064);
    b(0xd9bd88,0,y+.05,z+.035,.291,.023,.025,0,0,.233*s);
   }
  }
  for(let s of [-1,1]){
   add(new T.BoxGeometry(.057,.151,.815),0xc15024,.577*s,.388,-.523);
   b(0xe2a655,.606*s,.931,-.595,.043,.135,.135);
   b(0x621f14,.642*s,.931,-.595,.026,.074,.074);
  }
 },28);
 bake('prism',(b,d,add)=>{
  add(new T.OctahedronGeometry(1),0x72f4ff,0,0,0,.455,.736,.455);
  d(0xdeb550,0,0,0,.413,.083);
  for(let i=0;i<4;i++){
   const a=PI*.5*i+.79;
   add(new T.OctahedronGeometry(1),0x085f93,.19*sin(a),-.08,.19*cos(a),.148,.477,.145);
  }
 },64);
 bake('iron',(b,d,add)=>{
  add(new T.OctahedronGeometry(1),0x1b212a,0,0,0,.26,.77,.18,.1);
  add(new T.OctahedronGeometry(1),0x61787f,0,.109,.057,.213,.637,.158,.1);
  add(new T.OctahedronGeometry(1),0x58e4c6,0,.123,.09,.079,.47,.154,.1);
 },320);
 bake('maul',(b,d,add)=>{
  d(0x353e48,0,2.88,0,.154,4.36);
  d(0xbda36a,0,5.03,0,.253,.13);
  d(0x293646,0,1.058,0,.798,1.61);
  for(const h of [.37,.525,1.5,1.68]){
   d(h===.37||h===1.68?0x827468:0x3bbf99,0,h,0,.86,.126);
  }
  for(let j=0;j<8;j++){
   const a=TAU*j/8;
   add(new T.OctahedronGeometry(1),0x4e6772,sin(a)*.794,1.027,cos(a)*.794,.315,.927,.451,.21,a);
   add(new T.OctahedronGeometry(1),0x6ef7d3,sin(a)*1.11,.98,cos(a)*1.11,.117,.479,.158,.2,a);
  }
 },16);
 bake('ketchup',b=>{
  b(0xb92212,0,0,0,.42,.42,.55);b(0xc0341b,-.18,.19,.16,.24,.24,.28);
  b(W,.14,.34,.104,.09,.068,.12);b(R,.32,-.05,-.47,.096,.096,.14);b(R,-.19,-.17,-.61,.11,.107,.17);
 });
 bake('chunk',(b,d,add)=>add(new T.DodecahedronGeometry(1),0x694632,0,0,0,1,.74,.67),96);
 function begin(){for(const m of Object.values(meshes))m.count=0}
 function end(){for(const m of Object.values(meshes)){m.visible=m.count>0;if(m.count)m.instanceMatrix.needsUpdate=true}}
 function draw(type,x,y,z,yaw,s=1,rx=0,rz=0,stretch=1){
  const m=meshes[type];if(!m||m.count>=m.instanceMatrix.count)return;
  node.position.set(x,y,z);node.rotation.set(rx,yaw,rz,'YXZ');node.scale.set(s,s*stretch,s);node.updateMatrix();m.setMatrixAt(m.count++,node.matrix);
 }
 return {draw,begin,end};
}

const waterAt=(x,z)=>abs(z-.66*sin(x*.46)-.28*cos(x*1.27))<3.15+.32*cos(x*.74)+.13*sin(x*1.67);
const hOf=u=>u?.kind==='minion'?.61:u?.kind==='tower'?4.8:u?.kind==='core'?2.65:(u?.y||0)+1.32;
export function createFX(scene,camera,opts={}){
 const audio=mixer(camera),{sound}=audio;
 const map=makeAtlas(),p=batch(scene,camera,map),glow=batch(scene,camera,map,true),solid=props(scene);
 let rigs,self
 const bits=[],effects=[],history=new Map(),marks=[],recentHits=new Map();
 // Merge clustered hits on one actor. Keep the decisive cast and field shapes
 // visible even when a wave of minions is standing in a persistent ability.
 const lod=(x,z)=>min(1,15/max(1,Math.hypot(x-camera.position.x,z-camera.position.z)));

 // Ground marks persist long enough to show where a fight took place, then wash away.
 function scorch(x,z,size,life=6,opacity=.65){
  if(marks.length===52)marks.shift();
  marks.push({x,z,size,life,opacity,rot:rng(0,TAU),start:t});
 }
 function groundMarks(){
  for(let j=marks.length-1;j>=0;j--){
   const m=marks[j],f=(t-m.start)/m.life;
   if(f>=1){marks[j]=marks[marks.length-1];marks.pop();continue}
   p.sprite(60,m.x,.061,m.z,m.size,m.size*.93,W,m.opacity*min(1,(1-f)*2.2),m.rot,true);
  }
 }
 function blast(x,y,z,size,fire=false){
  effects.push({type:'blast',x,y,z,r:size,fire,age:0,life:fire?.68:.35});
  if(fire)scorch(x,z,size*1.36,9,.88);
  for(let j=0;j<9;j++){
   const d=TAU*j/9+rng(-.31,.31);
   const speed=rng(2.8,6)*sqrt(size);
   spark(-1,x,y,z,rng(.017,.054)*sqrt(size),choose([0xff6a21,Y,W]),rng(.17,.45),sin(d)*speed,rng(2.1,8.5),cos(d)*speed,18,.87);
   if(j%3===0)spark(16+j%4,x,.24,z,size*.73,0x6e5442,.73,sin(d)*2,rng(1,2.5),cos(d)*2,0,.54,rng(-.4,.4),d);
  }
 }
 let t=0,dt=1/60,clips=true
 function mania(x,y,z,n){
  if(!clips||bits.length>470)return
  for(let i=0;i<n;i++){
   const a=i*TAU/n+1.7,r=n>6?6:3.9
   spark(i%3===0?12:5,x+sin(a),y,z+cos(a),i%3===0?1.35:.81,G,.81,sin(a)*r,rng(3,6),cos(a)*r,10,.91,rng(-3,3),a*.08)
  }
 }
 function rake(x,y,z,d,side){
  sound('claw',x,z)
  for(let i=-1;i<=1;i++)swipe(x,y+i*.32,z,4.94+i*.12,d,i?G:Y,side,2.56,.31)
  spores(x+3*sin(d),y,z+3*cos(d),.86,10)
 }
 function slam(x,z,r,heavy){
  shock(x,z,r,G,.44);shock(x,z,r*.78,Y,.37,.29)
  burst(x,.35,z,Y,heavy?33:14,heavy?1.24:.72,4)
  scorch(x,z,r*1.45,4);puff(x,.34,z,r*.42,0x937550,8)
  effects.push({type:'fault',x,y:.14,z,r,c:heavy?Y:O,age:0,life:.83})
 }
 function clear(){
  effects.length=bits.length=marks.length=0;history.clear();recentHits.clear();
  for(const group of [p,glow,solid]){group.begin();group.end()}
 }
 function spark(k,x,y,z,w,c,life,vx=0,vy=0,vz=0,g=0,a=1,spin=0,rot=0){
  if(bits.length>=840)return;
  bits.push({k,x,y,z,w,c,life,age:0,vx,vy,vz,g,a,spin,rot});
 }
 function spores(x,y,z,size=1,n=14){
  for(let i=0;i<n;i++){
   let d=rng(-PI,PI),speed=rng(1.1,5.2)*size;
   const X=x+sin(d)*.18,Z=z+cos(d)*.18;
   if(i%5===0)spark(16+i%4,X,y,Z,1.76*size,0x83a641,rng(.52,.98),sin(d)*speed*.53,rng(.77,1.8),cos(d)*speed*.53,0,.71,rng(-1,1),d);
   if(i%3===0)spark(-3,X,y,Z,rng(.108,.251)*size,G,rng(.56,.97),sin(d)*speed,rng(1.37,5.32),cos(d)*speed,14,1,rng(-15,15),d);
   spark(SPARK,X,y,Z,rng(.1,.26)*size,i%3?G:0xffdf81,rng(.33,.86),sin(d)*speed,rng(.3,3.89),cos(d)*speed,4,.97,rng(-4,4),d);
  }
 }
 function burst(x,y,z,c,count=15,scale=1,style=0){
  count=Math.ceil(count*lod(x,z)*(bits.length>400?.41:.79));
  for(let i=0;i<count;i++){
   let d=rng(0,TAU),speed=rng(2,9)*scale,s=rng(.12,.31)*scale;
   let k=style===5?(i%3===0?-3:i%2===0?SPARK:-1):style===1?DROP:style===2?(i%3?-1:FLAME):style===3?choose([STAR,RAY,SPARK]):style===4?-2:i%7===0?STAR:i%3===0?56+i%4:-1;
   let col=i%3===1?W:i%3===0?(style===2?Y:style===1?c:style===3?M:Y):c;
   spark(k,x,y,z,k===-1?s*.21:k===-2?s*.77:k>=56?s*.67:s,col,rng(.27,.68),sin(d)*speed,rng(1,9)*scale,cos(d)*speed,style===3?3:style===2?5:24,.98,style===2?1.2:rng(-9,9));
  }
 }
 function flash(x,y,z,c,r=1,k=NOVA){
  if(effects.length<114)effects.push({type:'flash',x,y,z,c,r:r*.86,k,age:0,life:.147});
 }
 function shock(x,z,r,c,life=.48,y=.12){
  effects.push({type:'shock',x,y,z,c,r,age:0,life});
 }
 function puff(x,y,z,r,c=0xffe3ae,n=6){
  for(let i=0;i<n;i++){
   let d=rng(0,TAU);
   spark(16+i%4,x+sin(d)*r*.36,y,z+cos(d)*r*.36,rng(1.1,1.73)*r,c,rng(.29,.65),sin(d)*2,rng(.35,2),cos(d)*2,0,.55,rng(-1,1));
  }
 }
 function swipe(x,y,z,r,dir,c,side,arc,duration){
  effects.push({type:'swipe',x,y,z,r,dir,c,side,arc,age:0,life:duration});
 }
 function glowHeal(x,y,z,n){
  for(let i=0;i<n;i++){
   const d=i*2.39996,s=rng(.45,.94);
   spark(SPARK,x+sin(d)*s,y+rng(-.89,.17),z+cos(d)*s,rng(.19,.43),0x83ffbe,.75,0,rng(1.13,2.78),0);
  }
 }
 function chomp(x,y,z,hot,heavy,cheese=0){
  if(Math.hypot(x-camera.position.x,z-camera.position.z)>44)return
  const color=hot?0xff752f:0xffc562
  sound('gnaw',x,z,heavy?.91:.73)
  const m=camera.matrixWorld.elements
  x+=m[8]*1.36;y+=m[9]*1.36;z+=m[10]*1.36
  if(cheese){
   flash(x,y,z,0xffbc15,.8+cheese*.52,NOVA)
   for(let i=0;i<cheese*5;i++){
    const angle=TAU*i/(cheese*5),speed=rng(3,7)+cheese
    spark(STAR,x,y,z,rng(.13,.31),i%2?0xffed55:0xffa417,rng(.17,.41),
      speed*(cos(angle)*m[0]+sin(angle)*m[4]),speed*(cos(angle)*m[1]+sin(angle)*m[5]),speed*(cos(angle)*m[2]+sin(angle)*m[6]),13,1,rng(-8,8))
   }
   if(cheese===3){sound('heavy',x,z,.62);shock(x,z,2.6,0xffc01a,.34)}
  }
  flash(x,y,z,0xfff3cc,heavy?1.84:1.29,STAR)
  // Enamel chips fan sideways along the bite seam.
  for(let i=0;i<(heavy?12:8);i++){
   const speed=(i%2?1:-1)*rng(4,10),up=rng(-3,4)
   spark(i%3?SPARK:STAR,x,y,z,rng(.13,.29),i%3?color:0xfff3cc,rng(.12,.27),
    speed*m[0]+up*m[4],speed*m[1]+up*m[5],speed*m[2]+up*m[6],9,1,rng(-9,9))
  }
 }
 function event(e,state,local=false){
  if(e.type==='destroy'||e.type==='danger')return;
  const src=state.units.find(u=>u.id===e.source),target=state.units.find(u=>u.id===e.target);
  const skill=e.skill||'',type=e.type,u=target||src;
  let x=e.x??u?.x??0,z=e.z??u?.z??0,y=hOf(u),r=e.r||1;
  const c=ink[skill]||ink[src?.hero]||teamColor(e.team??src?.team);
  const dir=e.dx||e.dz?atan2(e.dx,e.dz):src?.yaw||0;
  const mote=src?.kind==='minion',structure=u?.kind==='tower'||u?.kind==='core';
  const style=skill==='sauce'||skill==='burgerball'?1:src?.hero==='pickle'?5:src?.hero==='crab'||src?.hero==='kaiser'?3:0;
  const distance=Math.hypot(x-camera.position.x,z-camera.position.z);
  if(distance>44&&!['death','cast','burst'].includes(type))return;
  if(distance>64)return;
  if(type==='cue'){if(local)sound('cue');return}
  if(type==='pulse'){if(local)sound('heartbeat');return}
  if(type==='strike'||type==='ignite'||type==='misfire'||type==='crash'||type==='brand'){
   sound(type,x,z,.86)
   if(type==='ignite'||type==='strike')flash(x,y,z,0xff8528,type==='strike'?.32:1.4,STAR)
   if(type==='ignite'){
    const col=e.perfect?0xffe484:0xff8528
    shock(x,z,e.perfect?3.1:2.2,col,.38)
    for(let j=0;j<24;j++){
     const a=j*2.4,r=rng(.75,1.65)
     spark(j%4?SPARK:STAR,x+r*sin(a),y+rng(-.55,.62),z+r*cos(a),rng(.1,.25),col,rng(.27,.46),-2.5*r*sin(a),rng(.6,2.9),-2.5*r*cos(a),2,1,a)
    }
   }
   if(type==='brand'){burst(x,y,z,0xff7022,14,.68,2);flash(x,y,z,0xff9f32,.8,STAR)}
   if(type==='crash'||type==='misfire')puff(x,y,z,.59,0x8c8378,4)
   return
  }
  if(type==='stub'){spark(-3,x,1.66,z,.15,0xff7c22,.62,2*sin(dir),.85,2*cos(dir),13,1,11);scorch(x+sin(dir),z+cos(dir),.36,2);return}
  if(type==='nicrush'){
   sound('nicrush',x,z)
   flash(x,1.4,z,0xffd67e,7,NOVA)
   for(let i=0;i<3;i++)shock(x,z,8-i*1.5,i===1?0xe8ff7d:0xff7e30,.43+i*.14,.11+i*.46)
   scorch(x,z,6.2,5,.72)
   for(let i=0;i<(opts.lite?36:72);i++){
    const a=i*2.4
    spark(i%3?SPARK:-3,x,.86,z,.28,i%2?0xff9534:0xffedb4,.74,16*sin(a),rng(3,14),16*cos(a),22,.92,9)
   }
   return
  }
  if(type==='burst'&&skill==='bait'){
   if(src?.nic||src?.hyper){
    shock(x,z,5.6,0xbcea39,.58,.31)
    puff(x,.38,z,2.6,0xa6b354,18)
    for(let i=0;i<16;i++)scorch(x+sin(i*2.4)*i*.27,z+cos(i*2.4)*i*.27,.49,4,.7)
   }
   const reach=e.r||4.6
   shock(x,z,reach,0xffa13e,.46);shock(x,z,reach*.81,0xffefcf,.28,.55)
   flash(x,.89,z,0xffcf72,3.46,STAR)
   scorch(x,z,reach*1.35,3.4,.83)
   effects.push({type:'fault',x,y:.13,z,r:reach,c:0xff8b31,age:0,life:.71})
   for(let i=0;i<12;i++){
     const a=i*TAU/12,l=reach*.39
     puff(x+sin(a)*l,.22,z+cos(a)*l,1.06,0x987e64,2)
     spark(-3,x+sin(a)*.48,.14,z+cos(a)*.48,.26,0x795238,.73,sin(a)*5,rng(5,9),cos(a)*5,22,.99,12)
   }
   sound('heavy',x,z);sound('gnaw',x,z,.59)
   for(let i=0;i<38;i++)spark(SPARK,x,.2,z,.28,i%2?0xffbd7c:0xff6521,.65,sin(i)*9,rng(3,13),cos(i)*9,21,.94,6)
   return
  }
  switch(type){
   case 'reload':
    if(src?.hero==='pickle'){
     sound('reload',x,z);
     for(let j=0;j<4;j++)spark(-3,x+cos(dir)*.56,y,z-sin(dir)*.56,.13,G,.61,rng(-2,2),rng(-.5,2),rng(-2,2),16,1,10);
    }
    break;
   case 'loaded':
    sound('loaded',x,z);flash(x-cos(dir)*.64,y,z+sin(dir)*.64,G,.84,STAR);break;
   case 'combo':
    sound('combo',x,z);
    for(let j=0;j<min(5,e.count||3);j++){
     const a=j*TAU/(e.count||3);
     spark(-1,x,y,z,.053,0xcede47,.31,sin(a)*5,6,cos(a)*5,10);
    }
    effects.push({type:'combo',x,y,z,c:0xc8dc52,age:0,life:.41});
    break;
   case 'jump':
   case 'land':{
    const heavy=type==='land',wet=waterAt(x,z);
    sound(type,x,z);
    if(wet){
     shock(x,z,heavy?1.87:1.29,0x9ce3ee,.39,.083);
     burst(x,.11,z,0x8aceda,heavy?12:5,heavy?.67:.4,1);
     sound('swim',x,z,heavy?1.56:.8);
    }else{
     puff(x,.15,z,heavy?1.07:.69,0xc1a677,heavy?8:4);
     if(heavy)burst(x,.17,z,0xc9ad7c,6,.43,4);
    }
    break;
   }
   case 'cast':{
    y=hOf(src);x=src?.x??x;z=src?.z??z;
    sound(skill==='chill'?'bober':skill==='bait'&&src?.bait?'pounce':skill,x,z);const ult=e.slot===3;
    if(src?.hero==='pickle'){
     mania(x,src.broc?3.9:1.65,z,ult?12:4)
     if(skill==='broc'){
      for(let j=0;j<5;j++){
       const d=TAU*j/5
       effects.push({type:'lightning',x:x+sin(d)*2,z:z+cos(d)*2,y,c:G,age:-.16-j*.207,life:.49})
      }
      break
     }
     break
    }
    if(src?.hero==='rat'&&['dive','swarm'].includes(skill))break
    if(['kaiser','rat','pickle'].includes(src?.hero)){
     const col=src.hero==='kaiser'?spirit:src.hero==='rat'?V:G
     for(let j=0;j<(ult?24:9);j++){
      const d=TAU*j/(ult?24:9),v=ult?6:3.5
      spark(src.hero==='pickle'?-3:src.hero==='rat'?SPARK:STAR,x+sin(d),.31,z+cos(d),.19,col,.52,sin(d)*v,rng(2,7),cos(d)*v,12,1,10)
     }
     if(ult)shock(x,z,5.6,col,.57)
    }
    if(skill==='chud'||skill==='mace'||skill==='shards')break;
    if(skill==='moderator'){
     shock(x,z,2.45,0x62d9ff,.38);
     burst(x,y,z,0x6defff,12,.88,3);
     break;
    }
    if(skill==='spaceglider'){
     effects.push({type:'glide',x,y,z,c,dir,age:0,life:.67});
     break;
    }
    if(skill==='siphon'){
     flash(x,y,z,spirit,1.6,STAR);
     break;
    }
    if(skill==='curse'){
     flash(x,y,z,curse,1.9,STAR);break;
    }
    if(skill==='burgerball'){
     puff(x+sin(dir)*1.3,y,z+cos(dir)*1.3,.84,0xeab675,3);
     break;
    }
    if(skill==='whip'){
     if(src.nicotine){
      swipe(x,y,z,6.6,dir,0xff7229,1,3.12,.42)
      burst(x,y,z,0xff9823,26,.87,5)
     }
     swipe(x,y-.29,z,6.18,dir,V,-1,2.74,.365);
     swipe(x,y+.23,z,5.89,dir,P,-1,2.39,.288);
     for(let j=0;j<24;j++){
      const d=dir+rng(-1.26,1.26),l=rng(4,5.8);
      spark(SPARK,x+sin(d)*l,.19,z+cos(d)*l,.29,choose([P,W,V]),.35,-cos(d)*3,rng(1,4),sin(d)*3,9,.91,3);
     }
    }
    if(skill==='pounce'){puff(x,.26,z,1.34);shock(x,z,2.1,c,.33)}
    if(skill==='dive'){
     burst(x,y,z,0xee813e,11,.47,2);
     puff(x,.56,z,1.65,0x57445d,9);
    }
    if(skill==='drift'){
     effects.push({type:'pillar',x,y,z,r:1.44,c:M,age:0,life:.61});
     glowHeal(x,y,z,13);
    }
    if(skill==='grease'){
     for(let j=0;j<7;j++)scorch(x+sin(dir)*j*2.1,z+cos(dir)*j*2.1,4.8,10,.77);
    }
    if(skill==='buckshot'){
     spores(x+sin(dir)*1.41,y,z+cos(dir)*1.41,1.05,23);
     puff(x+sin(dir)*1.37,y,z+cos(dir)*1.37,1.27,0x636240,6);
    }
    if(skill==='hop'){
     spores(x+sin(dir)*1.2,y,z+cos(dir)*1.2,.95,13);
     sound('pickle',x,z,.82);
    }
    if(skill==='harvest')spores(x,y,z,1.25,24);
    if(ult){
     shock(x,z,5,c,.52);
     effects.push({type:'pillar',x,y,z,r:1.3,c,age:0,life:.44});
    }
    const X=x+sin(dir)*1.25,Z=z+cos(dir)*1.25;
    flash(X,y,Z,c,ult?2.65:1.23,skill==='ketchup'?SPLAT:NOVA);
    burst(X,y,Z,c,ult?25:9,ult?1.15:.63,style);break;
   }
   case 'attack':{
    if(!src)return;
    const {hero,kind}=src;
    const melee=hero==='kaiser'||hero==='rat';
    y=hOf(src);x=src.x;z=src.z;
    if(mote&&distance>14)break;
    if(skill==='claw'){
     rake(x,y+1.11,z,dir,e.combo===2?-1:1)
     if(e.combo===3){rake(x,y+1.11,z,dir,-1);slam(x+3*sin(dir),z+3*cos(dir),2.8,false);sound('slamHit',x,z)}
     break
    }
    if(hero==='pickle'){
     sound('hop',x,z,.43)
     break
    }
    if(hero!=='burger')sound(src.human?'flick':hero||kind,x,z,mote?.45:.89);
    if(mote)break;
    if(hero==='burger'){
     audio.crack(local,e.rapid,e.heavy,x,z)
     const X=x+sin(dir)*1.47-cos(dir)*.45,Z=z+cos(dir)*1.47+sin(dir)*.45
     flash(X,y,Z,e.heavy?W:e.rapid?0x71faff:Y,e.heavy?1.07:.59,STAR)
     spark(-1,X,y,Z,.076,Y,.51,-cos(dir)*3,rng(2,4),sin(dir)*3,16,1,18)
     if(e.rapid)for(let i=0;i<2;i++)spark(SPARK,X,y,Z,.16,i?Y:B,.19,sin(dir)*8+rng(-2,2),rng(-1,3),cos(dir)*8+rng(-2,2))

     break;
    }
    if(melee){
     const m=history.get(src.id);if(m)m.side=-(m.side||1);
     let side=m?.side||1;
     const length=hero==='kaiser'?(src.mog?8.5:4.1):3.46;
     swipe(x,y,z,length,dir,c,side,hero==='rat'?2.43:2.33,.227);
     if(hero==='rat')swipe(x,y+.31,z,length*.88,dir,P,side,1.95,.195);
     else{
      swipe(x,y-.14,z,length*.86,dir,abyss,side,1.98,.19);
     }
    }else{
     const d=mote?.52:kind==='tower'?.1:hero==='pickle'?1.56:1.1;
     if(hero==='pickle'){x-=cos(dir)*.64;z+=sin(dir)*.64;y=1.63+src.y}
     flash(x+sin(dir)*d,y,z+cos(dir)*d,c,kind==='tower'?1.66:.58,hero==='crab'?STAR:NOVA);
    }
    break;
   }
   case 'hit':{
    if(e.impact){
     flash(x,y,z,0xffebbc,2.52,NOVA);shock(x,z,3.55,c,.32)
     for(let i=0;i<18;i++)spark(SPARK,x,y,z,.32,i%2?c:0xffdc92,.35,sin(i*2.4)*10,rng(1,8),cos(i*2.4)*10,18,.89,5)
    }
    if(src?.hero==='rat'&&skill==='attack'){
     if(src.nicotine){
      puff(x,y,z,.64,0xc6b6a2,5)
      burst(x,y,z,0xff8630,8,.38,3)
     }
     flash(x,y,z,0xffaf64,.52,STAR);break
    }
    if(src?.hero==='pickle'){
     const heavy=e.amount>150
     for(let j=0;j<(heavy?24:10);j++){
       const d=TAU*j/11,v=rng(1.4,heavy?8:5)
       spark(j%3===0?-1:j%2?DROP:-3,x,y,z,j%3?.16:.067,j%4?G:Y,rng(.21,.57),v*sin(d),rng(.6,6),v*cos(d),14,.91,10)
     }
     if(heavy){shock(x,z,2.67,Y,.36);flash(x,y,z,G,2.3,NOVA)}
    }
    if(skill==='ink'||skill==='flick')sound('tome',x,z,.69)
    if(skill==='brine'&&src?.hero==='pickle'){
     flash(x,y,z,Y,.95,STAR);burst(x,y,z,G,9,.56,5)
    }
    if(skill==='bober'||skill==='gnaw'){
     sound('gnaw',x,z);flash(x,y,z,Y,.82);burst(x,y,z,0xd79c4c,11,.68,4)
     break
    }
    if(skill==='sauce'){
     if(local)sound('confirm',undefined,undefined,.92)
     const col=e.amount>55?Y:src?.glider?0x7bffff:O
     for(let j=0;j<4;j++)spark(SPARK,x,y,z,.19,col,.21,rng(-6,6),rng(-2,6),rng(-6,6),8)
     flash(x,y,z,col,e.amount>55?1.52:.72,STAR)
     break
    }
    if(skill==='ringGem'||skill==='shatter')break
    const minor=(mote||!src||src?.kind==='tower')&&(!target||target.kind==='minion');
    const major=(e.amount||0)>110||src?.kind==='tower';
    if(structure)y=u.kind==='tower'?2.8:2.25;
    const silent=skill==='plague'||skill==='curse'||skill==='napfield'||skill==='shards'||skill==='harvest';
    const perTarget=minor?.36:silent?.305:skill==='sauce'?.097:.09;
    const stamp=recentHits.get(e.target)??-1;
    if(t-stamp<perTarget&&!major)break;
    recentHits.set(e.target,t);
    if(silent){
     const acid=skill==='plague',col=acid?0xb9ce30:c;
     spark(PUFF,x,y,z,.81,col,.28,0,.95,0,0,.41,rng(-.4,.4));
     if(skill==='curse'&&src&&distance<24)effects.push({type:'drain',x,y,z,c,X:src.x,Y:hOf(src),Z:src.z,age:0,life:.42});
     break;
    }
    if(minor){
     if(distance<12)spark(-1,x,y,z,.048,c,.21,rng(-2,2),3,rng(-2,2));
     break;
    }
    const force=major?1.08:target?.kind==='minion'?.51:skill==='sauce'?.51:.79;
    const dedicated=['chud','mace','burgerball','dive','siphon'].includes(skill);
    if(!dedicated)sound(bodySounds[src?.hero]||(major?'heavy':'hit'),x,z,major?.92:.72);
    if(skill==='siphon'&&src)effects.push({type:'drain',x,y,z,c,X:src.x,Y:hOf(src),Z:src.z,age:0,life:.38});
    if(!dedicated&&!mote)flash(x,y,z,c,force*1.16,style===1?SPLAT:STAR);
    burst(x,y,z,c,major?8:4,force,style);
    if(major&&!dedicated){
     if(src?.kind==='tower')blast(x,y,z,2.01,true);
     else if(distance<16)puff(x,y,z,.62,0x725746,2);
    }
    if(src?.hero==='pickle'&&major)spores(x,y,z,.68,4);
    break;
   }
   case 'burst':{
    if(skill==='gate'){
     sound('iron',x,z,.8);shock(x,z,r,0xffbf63,.4)
     for(let j=0;j<16;j++){
      const a=j*PI/8
      effects.push({type:'drain',x:x+r*cos(a),y:.2,z:z+r*sin(a),X:x,Y:1.2,Z:z,c:0xffaf44,age:0,life:.38})
     }
     break
    }
    if(skill==='sweet'){
      shock(x,z,r,Y,.31);flash(x,1,z,Y,r,STAR);sound('snap',x,z,.73)
      for(let j=0;j<15;j++)spark(-1,x,.6,z,.061,j%3?Y:G,.31,7*sin(j*2.4),rng(2,10),7*cos(j*2.4),10)
      break
    }
    if(skill==='blade'){
      if(src.combo===3){
       slam(x+sin(dir)*3,z+cos(dir)*3,3.55,true);sound('slamHit',x,z)
       shock(x+sin(dir)*3,z+cos(dir)*3,1.85,Y,.42)
      }
      if(src.combo===1)for(let j=1;j<=6;j++)spores(x+sin(dir)*j,.16,z+cos(dir)*j,.4,4)

      swipe(x,1.24+src.y,z,src.combo===2?5.1:4,dir,src.combo===3?Y:G,src.combo===2?-1:1,src.combo===1?1.03:3.4,.27)
      sound('claw',x,z,src.combo===3?1:.74)
      spores(x+sin(dir)*2,1.1,z+cos(dir)*2,.54,6);break
    }
    if(skill==='buckshot'){
      for(let j=2;j<=19;j+=3)slam(x+sin(dir)*j,z+cos(dir)*j,1.46,false)
      sound('slamHit',x,z);break
    }
    if(skill==='jar'||skill==='hop'){
      shock(x,z,r,G,.38)
      for(let j=0;j<4;j++)swipe(x,.48+j*.29,z,r*(1-j*.17),dir+j*1.57,G,1,2.45,.34)
      sound('claw',x,z);break
    }
    if(skill==='claw')break
    if(skill==='gnaw'||skill==='napfield'||skill==='drift'){
     sound(skill==='gnaw'?'gnaw':skill==='napfield'?'tome':'magic',x,z)
     shock(x,z,r,W,.35);shock(x,z,r*.87,R,.39,.28)
     burst(x,.53,z,skill==='gnaw'?Y:M,14,.72,3)
     break
    }
    if(skill==='mower'){rake(x,2.64,z,dir,src?.mower>.25&&src.mower<.57?-1:1);break}
    if(skill==='quake'){
     const step=sin((src?.march||0)*5.23)>0?1:-1
     slam(x+step*cos(dir),z-step*sin(dir),r,false)
     sound('quake',x,z);break
    }
    if(skill==='broc'||skill==='finish'){
     slam(x,z,r,true);sound(skill==='broc'?'roar':'boom',x,z)
     spores(x,1.35,z,1.76,28);mania(x,2.4,z,9)
     if(skill==='finish')blast(x,.36,z,4.4)
     break
    }
    if(skill==='shed'){
     sound(skill,x,z)
     spark(-4,x,3.5,z,.89,G,.98,rng(-4,4),4,-cos(dir)*4,22,1,9)
     break
    }
    if(skill==='shrink'){
     sound(skill,x,z);puff(x,1.44,z,2.4,0x83ba4d,10);spores(x,2.9,z,1.43,13)
     break
    }
    if(skill==='five'||skill==='brine'){
     slam(x,z,r,false);spores(x,.86,z,1.29,18)
     sound('harvestImpact',x,z);flash(x,y,z,W,1.85)
     break
    }
    if(['stand','returnCat','stamp','eagle'].includes(skill)){
     if(skill==='stand'||skill==='eagle')sound(skill,x,z)
     for(let j=0;j<23;j++){
      const d=j*2.4
      spark(j%3?SPARK:STAR,x,.47,z,.31,j%2?0xeb1537:W,.61,sin(d)*r*1.7,rng(1,7),cos(d)*r*1.7,12,.95,6)
     }
     shock(x,z,r,0xff2946,.4);shock(x,z,r*.84,W,.53,.28);flash(x,1,z,Y,1.9)
     break
    }
    if(skill==='ringGem'||skill==='shatter'){
     const gem=skill==='shatter'
     if(gem)sound('shatter',x,z)
     if(gem&&effects.length>47){flash(x,y,z,0xff8bcd,.88,STAR);break}
     shock(x,z,r,gem?0xff75ed:0x39faff,.32)
     shock(x,z,r*.94,gem?Y:W,.35,.36)
     if(gem)flash(x,y,z,W,2.3,STAR)
     for(let j=0;j<16;j++){
      const d=TAU*j/16
      spark(STAR,x,y,z,.22,j%2?0xa875ff:0x72ffff,.36,cos(d)*r*2.9,rng(1,6),sin(d)*r*2.9,14)
     }
     break
    }
    if(skill==='harvest'||skill==='bloom'){
     const big=skill==='harvest'
     sound(big?'harvestImpact':'sprout',x,z)
     shock(x,z,r,big?G:Y,.46)
     spores(x,.54,z,big?1.61:.88,big?28:8)
     puff(x,.28,z,big?2.1:1.03,0x654529,big?8:3)
     flash(x,.8,z,0xcaff88,big?3.6:1.42,STAR)
     break
    }
    if(skill==='chud'||skill==='mace'){
     const iron=skill==='mace';
     sound(iron?'iron':'stomp',x,z);
     const size=r>.5?r:3;
     scorch(x,z,size*1.93,4.3,.79);
     shock(x,z,size,c,.38);
     effects.push({type:'slam',x,y:.104,z,r:size,c,age:0,life:.52});
     if(iron){
      effects.push({type:'lightning',x,y:.22,z,r:size,c:spirit,age:0,life:.33});
      flash(x,.42,z,spirit,1.85,STAR);
     }
     puff(x,.23,z,1.45,iron?0x475d55:0xbda180,5);
     burst(x,.17,z,c,iron?18:10,1.1,4);
     break;
    }
    if(skill==='burgerball'){
     sound('splat',x,z,.91);
     effects.push({type:'splat',x,y:.067,z,r:r*1.64,c:0xb52417,age:0,life:1.6});
     effects.push({type:'liquid',x,y:1.15,z,c:0xd23821,r:r*1.19,age:0,life:.27});
     for(let j=0;j<12;j++)spark(j%4===0?-3:DROP,x,.87,z,rng(.113,.233),j%2?O:R,.49,rng(-4,4),rng(1.2,5.7),rng(-4,4),17,.94,rng(-9,9));
     shock(x,z,r,O,.23);break;
    }
    if(skill==='soul'){
     sound('steal',x,z);
     effects.push({type:'pillar',x,y,z,r:1.35,c:spirit,age:0,life:.8});
     burst(x,.7,z,spirit,14,1,3);break;
    }
    if(skill==='curse'){
     puff(x,1.41,z,1.38,0x4c314d,4);
     break;
    }
    if(skill==='ashtrail'||skill==='dive'){
     shock(x,z,r,0xff9553,.38);puff(x,.76,z,1.7,0x5e5a55,9)
     burst(x,.61,z,0xff9d4d,21,.84,2);sound(skill==='dive'?'ashwind':'heavy',x,z,.48);break
    }
    if(skill==='drift'){shock(x,z,1.82,M,.43);break}
    const swell=min(5.5,r);
    const big=skill==='inferno'||skill==='bigsleep'||skill==='swarm';
    sound(style===1?'splat':style===3?'magic':big?'boom':'surface',x,z);
    flash(x,.9,z,c,min(3.5,r*1.2),style===1?SPLAT:style===3?STAR:NOVA);
    burst(x,.65,z,c,big?42:20,min(1.7,.65+.18*swell),style);
    shock(x,z,swell,c,.4);
    if(big)shock(x,z,swell*.88,W,.55,.21);
    if(style===2||skill==='swarm'){
     blast(x,.71,z,1.4+swell,style===2);
     if(style===2)for(let i=0;i<7;i++){
      const angle=i*TAU/7;
      let X=x+sin(angle)*swell*.7,Z=z+cos(angle)*swell*.7;
      scorch(X,Z,swell*.85,10,.78);
      effects.push({type:'blast',x:X,y:.52,z:Z,r:swell*.71,age:rng(-.133,0),life:rng(.54,.83),fire:true});
     }
    }
    if(skill==='jar'||skill==='brine'){
     spores(x,.68,z,skill==='jar'?1.67:.93,skill==='jar'?48:20);
     scorch(x,z,skill==='jar'?5.2:2.91,4,.71);
     sound('leaves',x,z);
    }else if(style===1)effects.push({type:'liquid',x,y:.97,z,c,r:swell*1.37,age:0,life:.41});
    if(skill==='surface')burst(x,.45,z,c,15,1.1,4);
    if(skill==='ketchup')effects.push({type:'splat',x,y:.06,z,r:swell*2,c:R,age:0,life:2.6});
    break;
   }
   case 'heal':
    if((e.amount||0)<21)break;
    glowHeal(x,y,z,6);
    break;
   case 'death':{
    const tiny=!target||target.kind==='minion',tint=tiny?teamColor(u?.team):structure?O:ink[u?.hero]||W;
    sound(tiny?'poof':structure?'boom':'death',x,z);
    if(tiny){
     if(distance<22)puff(x,.5,z,.61,0x937f69,3);
     break;
    }
    const s=structure?2.45:1.29;
    flash(x,y*.84,z,tint,s*2.65);
    burst(x,y*.8,z,tint,tiny?12:42,s);
    shock(x,z,s*2.35,tint,.62);
    puff(x,y*.6,z,s*1.31,tiny?0xffdcb3:0xfff3dc,tiny?5:13);
    if(!tiny)effects.push({type:'pillar',x,y,z,r:s,c:tint,age:0,life:.87});
    if(structure)burst(x,y*.6,z,O,32,s*.88,4);
    if(!tiny)blast(x,y*.76,z,structure?7:3.7,structure);
    if(!structure)scorch(x,z,s*2.48,6,tiny?.44:.74);
    break;
   }
   case 'spawn':
   case 'augment':{
    if(u&&u.kind!=='champ')break;
    if(type==='spawn')sound('spawn',x,z,.66);
    const color=type==='augment'?Y:M;
    effects.push({type:'pillar',x,y,z,r:1.25,c:color,age:0,life:.72});
    burst(x,.44,z,color,17,.85);shock(x,z,2.45,color,.53);
    break;
   }
  }
 }

 function paintBits(){
  for(let i=bits.length-1;i>=0;i--){
   const b=bits[i];b.age+=dt;
   if(b.age>=b.life){bits[i]=bits[bits.length-1];bits.pop();continue}
   const f=b.age/b.life,o=1-f;
   b.x+=b.vx*dt;b.y+=b.vy*dt;b.z+=b.vz*dt;b.vy-=b.g*dt;b.rot+=dt*b.spin;
   if(b.y<.06&&b.g>0){b.y=.06;b.vy=abs(b.vy)*.36;b.vx*=.72;b.vz*=.72}
   let {x,y,z,w,c,a,rot,k}=b;
   if(k===5||k===12){
    if(!clips)continue
    const size=w*min(1,9*f,3*o)*(1+.13*sin(f*19))
    p.sprite(k===5?5+Math.floor(f*12)%3:12,x,y,z,size,size,W,a,rot)
    continue
   }
   if(k===-1){
    const len=.095*sqrt(o);
    p.line(x,y,z,x-b.vx*len,y-b.vy*len,z-b.vz*len,w*o,c,.96,.003,.18);
    glow.sprite(SOFT,x,y,z,.25,.25,c,.81*o);
    continue;
   }
   if(k===-4){solid.draw('floret',x,y,z,rot,w*sqrt(o),rot*.77,f*8);continue}
   if(k===-3){solid.draw('leaf',x,y,z,rot,w*sqrt(o),rot*.77,f*8);continue}
   if(k===-2){solid.draw('chunk',x,y,z,rot,w*sqrt(o),f*PI,rot);continue}
   if(k===PUFF||k>=16&&k<20){w*=.65+f*1.07;a*=o}
   else if(k>=56){w*=sqrt(o);a*=min(1,o*4);c=0xb6a399}
   else if(k===FLAME){
    w*=1.51*sqrt(o);a*=o;
    p.sprite(20+((f*4)|0),x,y,z,w,w*1.47,0xff6219,a,rot*.12);
    glow.sprite(FLAME,x,y,z,w,w*1.37,Y,a,-rot*.12);
    continue;
   }
   else{w*=sqrt(o);a*=min(1,4*o)}
   p.sprite(k,x,y,z,w,k===FLAME?w*1.5:w,c,a,rot);
  }
 }
 function paintEffects(){
  for(let i=effects.length-1;i>=0;i--){
   const e=effects[i];
   if(e.age>=e.life){effects[i]=effects[effects.length-1];effects.pop();continue}
   if(e.age<0){e.age+=dt;continue}
   const f=e.age/e.life,o=1-f;
   e.age+=dt;
   const {x,y,z,c,r}=e;
   switch(e.type){
    case 'fault':{
     for(let j=0;j<11;j++){
      let X=x,Z=z
      for(let i=1;i<=5;i++){
       const d=j*2.4+.1*sin(i*64+j*7),dist=i*.19*r*min(1,f*5)
       const nextX=x+sin(d)*dist,nextZ=z+cos(d)*dist
       p.line(X,y,Z,nextX,y,nextZ,.13*o,0x170c06,o)
       glow.line(X,y+.02,Z,nextX,y+.02,nextZ,.068*o,c,o)
       X=nextX;Z=nextZ
      }
     }
     break
    }
    case 'lightning':{
     for(let j=0;j<3;j++){
      let A=x,H=.12,B=z;
      for(let i=1;i<=9;i++){
       const a=i*81.1+Math.floor(f*7)*3.1+j*2.51;
       const X=x+.36*sin(a)+i*.12*(j-1),Y=i*.98,Z=z+.39*cos(a);
       glow.line(A,H,B,X,Y,Z,.29,c,.71*o);
       p.line(A,H,B,X,Y,Z,.063,W,.94*o);
       A=X;H=Y;B=Z;
      }
     }
     break;
    }
    case 'drain':{
     for(let j=0;j<3;j++){
      const l=max(0,min(1,f*1.44-.156*j)),d=sin(l*PI);
      const X=x+(e.X-x)*l+.58*sin(7*l+j)*d,Y=y+(e.Y-y)*l+.97*d,Z=z+(e.Z-z)*l+.51*cos(7*l+j)*d;
      p.sprite(PUFF,X,Y,Z,.81,.61,abyss,.62*d,l*2);
      glow.sprite(SOFT,X,Y,Z,.69,.72,c,.95*d);
      glow.sprite(STAR,X,Y,Z,.26,.29,W,.83*d);
     }
     break;
    }
    case 'siphon':{
     const l=r*o**1.58,dir=e.dir;
     for(let j=0;j<18;j++){
      const angle=dir+(j/17-.5)*1.7;
      const h=.29+.87*f+.27*sin(j*3.12);
      const X=x+l*sin(angle),Z=z+l*cos(angle),D=l+sin(PI*f)*3;
      p.line(X,h,Z,x+D*sin(angle),h*.83,z+D*cos(angle),.124,abyss,.87*o,.28,0);
      glow.line(X,h,Z,x+D*sin(angle),h*.83,z+D*cos(angle),.081,spirit,.93,.016,0);
      glow.sprite(SOFT,X,h,Z,.64,.63,spirit,.72);
      p.sprite(17,X,h,Z,1.03,1.22,abyss,.59,f*4);
     }
     p.ring(x,.14,z,l,.197,spirit,.8*o,dir-.85,1.7,true);
     break;
    }
    case 'combo':{
     for(let j=0;j<3;j++){
      const a=j*TAU/3+f*2.36;
      const X=x+sin(a)*o,Z=z+cos(a)*o;
      glow.line(X,y+.57,Z,X-sin(a)*.83,y-.6,Z-cos(a)*.83,.096,c,o,.043,.21*o);
     }
     break;
    }
    case 'glide':{
     const d=e.dir;
     for(let j=0;j<14;j++){
      const s=sin(j*18.3)*1.63,v=f*f*6.1;
      const X=x+cos(d)*s-sin(d)*v,Z=z-sin(d)*s-cos(d)*v,H=y+.88*cos(j*7.56);
      glow.line(X,H,Z,X-sin(d)*2.2,H,Z-cos(d)*2.2,.095,j%2?B:c,o,.001,0);
     }
     break;
    }
    case 'plague':{
     const d=r*min(1,sqrt(1-o**3)),strength=min(1,o*2);
     p.sprite(61,x,y,z,d*2.22,d*2.22,0x5f266c,strength*.92,-f,true);
     glow.sprite(61,x,y+.02,z,d*2.19,d*2.19,0xa4c641,strength*.63,f,true);
     for(let j=0;j<14;j++){
      const angle=j*2.39996;
      p.sprite(16+j%4,x+sin(angle)*d,.17,z+cos(angle)*d,2.29,1.23,0x68506c,strength*.59,angle);
     }
     break;
    }
    case 'slam':{
     const d=r*min(1,1-(1-min(1,f*2.5))**3);
     for(let j=0;j<16;j++){
      let lastX=x,lastZ=z;
      for(let k=1;k<=5;k++){
       const angle=j*TAU/16+.13*cos(k*19+j*4);
       const distance=d*k/5*(.92+.09*cos(j*21));
       const X=x+sin(angle)*distance,Z=z+cos(angle)*distance;
       p.line(lastX,y,lastZ,X,y,Z,.172*o,0x3e241a,.93*o,.082*o,.94*o);
       glow.line(lastX,y+.04,lastZ,X,y+.04,Z,.086*o,c,o,.038*o,.92*o);
       lastX=X;lastZ=Z;
      }
      const h=sin(PI*sqrt(f))*.63;
      p.sprite(16+j%4,lastX,.18+h,lastZ,1.91,1.32,0xa78868,.77*o,j+f);
      glow.sprite(SOFT,lastX,.18,lastZ,2.55,2.15,c,o,0,true);
     }
     p.ring(x,y+.13,z,d,.12,c,.81*o);
     break;
    }
    case 'blast':{
     const d=r*(.8+.33*sqrt(f));
     if(e.fire){
      p.sprite(24+min(15,Math.floor(f*16)),x,y+.42*r*f,z,d,d,0xfff5db,min(1,1.7*o),z);
      glow.sprite(SOFT,x,y,z,d*.91,d*.97,0xff8424,o*o*.66);
     }
     p.sprite(40+min(7,Math.floor(f*8)),x,y,z,d*1.17,d*1.17,0xa89484,.71*sqrt(o),x+f*.2);
     break;
    }
    case 'liquid':
     p.sprite(48+min(7,Math.floor(f*8)),x,y-.67*f,z,r,r,c,.94*sqrt(o),x);
     break;
    case 'flash':{
     const size=r*(.58+.7*sin(f*PI));
     glow.sprite(e.k,x,y,z,size,size,c,o*.87,f*.72);
     glow.sprite(STAR,x,y,z,size*1.45,size*1.45,W,o,-.22-f*.58);
     glow.sprite(SOFT,x,y,z,size*2.2,size*2.2,c,o*.46);
     glow.sprite(62,x,y,z,size*3.31,size*.94,W,o*o*.86);break;
    }
    case 'splat':
     p.sprite(SPLAT,x,y,z,r,r,c,.67*min(1,o*3),z,true);break;
    case 'shock':{
     let l=r*(.12+.88*(1-o*o)),h=.12*r*o;
     p.sprite(61,x,y,z,l*2.27,l*2.27,c,o*.81,0,true);
     glow.sprite(61,x,y+.02,z,l*2.24,l*2.24,c,o*.69,0,true);
     p.sprite(40+Math.min(7,Math.floor(f*8)),x,y+.08,z,l*2.74,l*2.74,0xd7a376,.66*o,f,true);
     break;
    }
    case 'pillar':{
     let a=sin(PI*sqrt(f))*.62;
     const height=r*(2+f*7);
     glow.sprite(SOFT,x,r*.8,z,3.6*r,r*5.9,c,a*.85);
     glow.sprite(SOFT,x,r*.72,z,.86*r,r*9,W,a*.47);
     for(let j=0;j<11;j++){
      const angle=TAU*j/11+f,dist=(.8+.14*sin(j*3))*r,X=x+sin(angle)*dist,Z=z+cos(angle)*dist;
      const top=height*(.51+sin(j*11)*.38);
      glow.line(X,.07,Z,X,top,Z,.052*r,j%3?c:W,a*.71,.003,.07*a);
      p.sprite(STAR,X,top,Z,r*.22,r*.37,W,a);
     }
     glow.sprite(61,x,.09+f*.7,z,r*(2.7+.42*f),r*(2.7+.42*f),c,a,-f,true);
     break;
    }
    case 'swipe':{
     const {dir,side,arc}=e;
     const len=arc*(1-.32*f),angle=dir-len*.5+side*(f-.5)*arc*.51;
     const l=r*(.78+.22*sin(PI*sqrt(f)));
     // Two tapered ribbons animate together, offset in height and radius.
     const steps=26;
     for(let pass=0;pass<2;pass++)for(let j=0;j<steps;j++){
      for(let k=0;k<4;k++){
       const h=(j+(k===1||k===2?1:0))/steps,b=sin(h*PI);
       const d=angle+len*h+.18*side*f;
       const rad=l*(pass?1.01:1)-(k>1?b*r*(pass?.039:.37):0);
       const sy=y+side*(h-.5)*r*.32+sin(f*PI)*.12-.067*pass+(k>1?-.12*b:0);
       p.v(x+sin(d)*rad,sy,z+cos(d)*rad,pass||k>1?c:W,sqrt(b)*min(1,2.35*o)*(pass?.92:k>1?.085:.86));
      }
     }
     for(let j=0;j<4;j++){
      const a=angle+len*(.18+.21*j);
      glow.sprite(62,x+sin(a)*l,y+side*(.21*j-.32)*r*.31,z+cos(a)*l,1.68,.62,W,o,.15*side);
     }
     break;
    }
   }
  }
 }

 function drawShot(s){
  const {x,y,z,dx,dz,type,big,team}=s,c=ink[type]||teamColor(team);
  const yaw=atan2(dx,dz);
  if(type==='bober')return
  if(type==='ink'||type==='flick'){
   const H=y-(s.slope||0)*1.7
   for(const side of [-1,1]){
    const X=x+side*dz*.23,Z=z-side*dx*.23
    glow.line(X,y,Z,X-dx*1.7,H,Z-dz*1.7,.22,side===1?R:W,.91,.02,.02)
   }
   return
  }
  if(type==='five'){
   solid.draw('floret',x,y,z,yaw,2.22,t*8,t*11)
   glow.line(x,y,z,x-dx*3,y,z-dz*3,.69,Y,.92,.11,.06)
   if(clips)p.sprite(12,x-.46*dx,y+.32,z-.46*dz,.99,.99,W,1,t*5)
   if(random()<dt*24)spark(-3,x,y,z,.27,G,.42,rng(-1,1),1,rng(-1,1),9,1,9)
   return
  }
  if(s.page){
   const scale=big||type==='flick'?1.54:1
   solid.draw('page',x,y,z,yaw+t*11,scale,.19,.36*sin(t*19))
   for(const side of [-1,1]){
    const X=x+dz*side*.19,Z=z-dx*side*.19
    glow.line(X,y,Z,X-2*dx,y-.1,Z-2*dz,.145,side===1?0xff164f:W,.91,.005,.01)
   }
   return
  }
  if(type==='burgerball'){
   solid.draw('burgerball',x,y,z,yaw+t*9,1.13,.33*sin(t*14+s.id),.22*cos(t*12+s.id));
   p.sprite(SOFT,x,.106,z,2.15,1.81,0x58200b,.77,0,true);
   p.line(x,y,z,x-dx*2.73,y,z-dz*2.73,.57,O,.43,.08,0);
   if(random()<dt*26)spark(random()<.4?-3:DROP,x,y,z,.12,random()<.5?Y:R,.31,rng(-1,1),rng(-2,1),rng(-1,1),8,.99,7);
   return;
  }
  if(type==='sauce'){
   const len=min(s.pierce?5.9:3.6,(s.pierce?24:17)-s.left+.24)
   const X=x-dx*len,Z=z-dz*len,H=y-(s.slope||0)*len,col=big?0xff872e:s.pierce?0x38faff:0xffb628
   glow.line(x,y,z,X,H,Z,big?.38:.22,col,.92,.02,.05)
   p.line(x,y,z,X,H,Z,big?.138:.075,0xfff9c7,1,.014,.28)
   glow.sprite(STAR,x,y,z,big?.75:.41,.31,col,.94)
   return;
  }
  if(type==='curse'||type==='soul'){
   const size=type==='curse'?1.07:.49;
   p.sprite(17,x,y,z,size*1.7,size*1.7,0x171425,.92,t*3);
   for(let j=0;j<3;j++){
    const a=j*TAU/3+t*7.1,h=.33*size*sin(a),f=.33*size*cos(a);
    const X=x+dz*f,Z=z-dx*f;
    glow.line(X,y+h,Z,x-dx*3,y-h,z-dz*3,size*.16,c,.8,.011,0);
    if(type==='curse')solid.draw('iron',X,y+h,Z,yaw,.61,1.51,a);
   }
   glow.sprite(SOFT,x,y,z,size*1.44,size*1.44,c,.77);
   glow.sprite(14,x,y,z,size*.73,size*.79,W,.85,t*4);
   if(random()<dt*39)spark(16+(s.id%4),x,y,z,size*.93,c,.47,0,.62,0,0,.58,2);
   return;
  }
  if(type==='swarm'){
   // Several independently bounding rows. The front of the pack leads the hit volume.
   const r=s.r||3.8;
   for(let i=0;i<22;i++){
    let j=i%8,frequency=t*18+i*6.9,side=((j-3.5)*.234+sin(frequency*.29)*.07)*r;
    const depth=(Math.floor(i/8)-.77)*1.32+sin(i*2.7)*.36;
    const X=x+dz*side-dx*depth,Z=z-dx*side-dz*depth;
    const size=.89+.23*sin(i*1.3);
    solid.draw(type,X,.05+.28*abs(sin(frequency)),Z,yaw+.12*sin(frequency*.6),size,.26*cos(frequency),0,1+.12*sin(frequency*2));
    p.sprite(SOFT,X,.084,Z,1.52,1.45,0x371436,.78,0,true);
    if(random()<dt*8.3)spark(PUFF,X,.29,Z,1.75,0x836858,.59,0,1.1,0,0,.69);
   }
   p.ring(x,.14,z,r,.26,V,.58,yaw-1.22,2.44,true);
   p.ring(x,.16,z,r+.05,.065,W,.94,yaw-1.22,2.44,true);
   return;
  }
  if(s.blade){
   const rad=s.combo===3?1.9:1.26
   for(let j=-5;j<5;j++){
    const a=j*.22,b=a+.22
    const X=q=>x+rad*(dz*sin(q)+dx*(cos(q)-1)),Z=q=>z+rad*(-dx*sin(q)+dz*(cos(q)-1))
    const Y=q=>y+q*(s.combo===2?-.27:.27)
    glow.line(X(a),Y(a),Z(a),X(b),Y(b),Z(b),.29,G,.83,.01,.04)
    p.line(X(a),Y(a),Z(a),X(b),Y(b),Z(b),.086,W,.97,.01,.02)
   }
   return
  }
  if(type==='brine'||type==='buckshot'){
   if(s.boost||big)glow.line(x,y,z,x-dx*3,y,z-dz*3,.51,Y,.93,.03,.07)
   const size=big?1.48:s.boost?1.05:type==='buckshot'?.67:.79;
   solid.draw('floret',x,y,z,yaw,size,PI*.39+.47*sin(t*20+s.id),t*10+s.id);
   p.line(x,y,z,x-dx*2.2,y,z-dz*2.2,.32*size,0x879943,.67,.007,.04);
   glow.line(x,y,z,x-dx*2.3,y,z-dz*2.3,.14*size,G,.65,.012,.08);
   p.sprite(SOFT,x,.088,z,1.67*size,1.36*size,0x162514,.57,0,true);
   if(random()<dt*35)spark(-3,x,y,z,.094,G,.346,rng(-1,1),rng(-2,2),rng(-1,1),8,1,12);
   return;
  }
  const dr=type==='tower'?.37:type==='minion'?.136:big?.43:.238;
  const prop=['ketchup','chill','bait'].includes(type),sleep=type==='bigsleep';
  const radius=prop?.47:sleep?1.36:dr;
  let len=sleep?4.6:prop?3.3:type==='tower'?2.37:2.14;
  p.line(x,y,z,x-dx*len,y,z-dz*len,radius*1.47,c,.75,.02,0);
  glow.line(x,y,z,x-dx*len,y,z-dz*len,radius*.64,c,.55,.02,0);
  p.sprite(SOFT,x,.084,z,radius*4,radius*4,c,.61,0,true);
  if(prop){
   solid.draw(type,x,y,z,yaw+t*(type==='bait'?16:0),1,type==='chill'?PI/2:sin(t*11)*.18,t*16);
   if(random()<42*dt)spark(type==='chill'?STAR:DROP,x,y,z,rng(.13,.28),c,.3,rng(-2,2),rng(-1,2),rng(-2,2),7);
  }else if(sleep){
   const w=radius*(2.16+.08*sin(t*11));
   p.sprite(SOFT,x,y,z,w*1.72,w*1.72,0x271640,.94);
   p.sprite(PUFF,x,y,z,w*1.46,w*1.46,0x693c96,.93,t*.65);
   p.sprite(61,x,y,z,w*1.08,w*1.08,0x5a28b4,.97,-t*.65);
   p.sprite(SOFT,x,y,z,w,w,0x9f67ea,.86);
   p.sprite(17,x,y,z,w*1.14,w*1.14,0x665f95,.89,-t*.79);
   glow.sprite(63,x,y,z,w,w,M,.91,t*2.63);
   glow.sprite(62,x,y,z,w*1.63,w*.42,W,.73,-.09);
   glow.sprite(61,x,y,z,w*1.11,w*1.11,M,.94,t);
   glow.sprite(SOFT,x,y,z,w*1.65,w*1.65,V,.42);
   for(let i=0;i<10;i++){
    const a=i*TAU/10+t*3.4;
    p.sprite(i%2?STAR:RAY,x+sin(a)*1.39,y+.53*cos(a*2),z+cos(a)*1.39,.34,.37,i%3?W:M,.96,a);
   }
   if(random()<37*dt)spark(choose([SPARK,RAY]),x+rng(-.9,.9),y,z+rng(-.9,.9),rng(.3,.69),choose([V,W,M]),.65,0,rng(1,3),0,0,.97,.4,.16);
  }else{
   p.sprite(SOFT,x,y,z,dr*4.15,dr*4.15,c,.97);
   p.sprite(HALO,x,y,z,dr*2.29,dr*2.29,c,.89);
   glow.sprite(SOFT,x,y,z,dr*2.1,dr*2.1,W,.92);
   glow.sprite(STAR,x,y,z,dr*2.31,dr*2.31,W,.99,t*4);
   glow.sprite(SOFT,x,y,z,dr*5,dr*5,c,.69);
   if(type==='tower'||big){
    p.sprite(HALO,x,y,z,dr*3.1,dr*3.1,c,.91);
    p.sprite(STAR,x,y,z,dr*4.7,dr*4.7,W,.88,t*4.7);
   }
   if(random()<24*dt)spark(STAR,x,y,z,dr*1.1,c,.25,0,rng(-1,2),0,0,.92,2);
  }
 }

 function fire(x,z,h,k,a=1){
  // Each plume cycles two independently rising layers through four noise fields.
  const w=h*1.45,lean=.26*sin(t*4+k*2),base=.72+.14*sin(t*15+k);
  p.sprite(SOFT,x,.11,z,2.08*w,w*1.42,0xff5511,.68*a,0,true);
  for(let j=0;j<2;j++){
   const f=(t*1.51+k*.618+j*.5+43)%1;
   const theta=lean+.13*sin(f*PI+k);
   const alpha=a*sin(PI*f);
   const X=x+lean*f;
   const id=20+((Math.abs(k)+j*3)%4);
   const width=w*(.82+.42*f),height=h*(1.35+.39*f);
   p.sprite(id,X,h*(.45+.28*f),z,width*1.22,height*1.06,0xd0380d,alpha,theta);
   p.sprite(id,X,h*(.46+.23*f),z,width,height,0xff6810,alpha,theta);
   glow.sprite(id,X,h*(.38+.28*f),z,width*.85,height*.87,0xffbb21,alpha,theta);
  }
  glow.sprite(FLAME,x,h*.34,z,w*.63,h*base,0xffe195,a,-.13);
  glow.sprite(SOFT,x,.25,z,w*.98,h*.88,0xff630e,.55*a);
  if(random()<dt*3.26)spark(16+Math.floor(random()*4),x,h*.7,z,w*.84,0x483530,1.1,rng(-.7,.4),rng(.69,2),rng(-.5,.5),0,.49,1.1);
  if(random()<dt*4.7)spark(-1,x,h*.37,z,.026,choose([Y,O,W]),rng(.37,.84),rng(-1.4,1.25),rng(1.5,4.8),rng(-1,1),.66,a);
 }
 function drawZone(q,state){
  if(q.type==='ringGem')return;
  if(q.type==='leaves'||q.type==='napfield'){
   for(let i=0;i<6;i++){
    const d=t*(q.type==='leaves'?5:-2)+i*TAU/6
    const rad=q.r*(q.type==='leaves'?.85:.55+.3*sin(t*4+i))
    const X=q.x+sin(d)*rad,Z=q.z+cos(d)*rad,h=1.1+.56*sin(d*2+t*4)
    solid.draw('page',X,h,Z,d+1.57,1.35,.23,d)
    glow.line(X,h,Z,X-cos(d)*1.6,h-.2,Z+sin(d)*1.6,.18,i%2?0xff2855:W,.85,.01,0)
   }
   if(q.type==='leaves'){p.ring(q.x,.13,q.z,q.r,.065,0xff2541,.8);return}
  }
  if(q.type==='eagle'){
   const f=min(1,q.life/.46),d=atan2(q.dx,q.dz)
   p.ring(q.x,.14,q.z,q.r,.092,q.beat===2?0xff2447:W,.85)
   if(q.life<.46){
     const X=q.x-q.dx*f*5,Z=q.z-q.dz*f*5,h=.64+8*f
     solid.draw('eagle',X,h,Z,d,1+q.beat*.27,.81,.21*sin(t*8))
     for(const side of [-1,1])glow.line(X,h,Z,X+side*3*q.dz,h+3,Z-side*3*q.dx,.55,side===1?W:0xff1043,.87,.026,.1)
   }
   return
  }
  const {x,z,r,type,dx,dz,len,life,team}=q;
  const t0=q.max-life,a=min(1,life*5),c=teamColor(team);
  const unit=state.units.find(u=>u.id===q.src);
  switch(type){
   case 'chud':
   case 'mace':{
    const iron=type==='mace',hue=iron?spirit:0xff622b;
    const angle=atan2(dx||0,dz||0),f=min(1,max(0,life/(iron?.29:.221)));
    const H=(iron?5.17:5.35)*f*f;
    p.ring(x,.084,z,r,r,iron?abyss:0x8a1a11,.29);
    p.ring(x,.123,z,r,.078,hue,.89);
    glow.sprite(61,x,.144,z,r*2.18,r*2.18,hue,.71,angle,true);
    p.sprite(SOFT,x,.133,z,r*1.61,r*1.52,0x1a0e19,.94-f*.61,0,true);
    if(!iron&&f<1){
     solid.draw(iron?'maul':'boot',x,H,z,angle,(iron?1.23:1.46)*min(1,(1-f)*7),iron?f*.31:f*.17,0);
     for(let j=0;j<7;j++){
      const a=j*TAU/7,l=iron?1.26:1.01;
      const X=x+sin(a)*l,Z=z+cos(a)*l;
      glow.line(X,H+.07,Z,X,H+1.97,Z,.079,hue,.71,.022,0);
     }
    }
    break;
   }
   case 'shards':{
    const phase=t*3.1+q.id,fade=min(a,t0*6);
    p.ring(x,.092,z,r,.058,c,.64*fade);
    p.ring(x,.105,z,r-.06,.49,abyss,.27*fade);
    for(let j=0;j<11;j++){
     const angle=phase+TAU*j/11,rad=r*(.85+.085*sin(t*5.3+j*2.4)),h=1+.44*sin(angle*2+t);
     const X=x+rad*sin(angle),Z=z+rad*cos(angle);
     solid.draw('iron',X,h,Z,angle+.7,.72*fade,.46,1.02);
     p.ring(x,h,z,rad,.18,abyss,fade*.77,angle-.56,.58,true);
     glow.line(X,h,Z,x+rad*sin(angle-.36),h-.07,z+rad*cos(angle-.36),.095,spirit,fade*.86,.018,0);
     if(random()<dt*2)spark(PUFF,X,h,Z,.78,abyss,.33,0,.47,0,0,.57,.68);
    }
    break;
   }
   case 'jar':{
    const f=min(1,t0/.415);
    const X=x+((unit?.x??x)-x)*(1-f),Z=z+((unit?.z??z)-z)*(1-f),y=sin(f*PI)*2.5+(1-f)*1.57;
    solid.draw('jar',X,y,Z,q.id,1.064,TAU*f,.1*sin(f*PI),1+.054*sin(t*5.1));
    const pulse=.5+.5*sin(t*9);
    p.ring(x,.11,z,r,.069,c,.89*a);
    p.ring(x,.12,z,r-.07,.17,G,(.29+.41*pulse)*a);
    p.ring(x,.097,z,r,r,G,.14*a);
    p.sprite(SOFT,x,.13,z,2.62,2.62,0x352749,.85,0,true);
    glow.sprite(61,x,.14,z,r*2.2,r*2.2,G,a*(.32+.67*pulse),-t*.66,true);
    p.sprite(60,x,.12,z,r*1.7,r*1.7,0x3c921e,.67*a,t,true);
    if(f===1&&random()<dt*8.2)spark(PUFF,x,.19,z,1.76,0x8ace42,.89,rng(-1,1),rng(.25,.57),rng(-1,1),0,.42,rng(-1,1));
    if(f===1){
     glow.sprite(SOFT,x,1.29,z,.88,.93,G,pulse,t);
     for(let i=0;i<5;i++){
      const d=t*1.52+TAU*i/5;
      glow.sprite(SPARK,x+sin(d)*.56,.47+((t+i*1.6)%1)*1.29,z+cos(d)*.56,.16,.16,G,.81);
     }
     glow.sprite(SOFT,x,1.22,z,.94,.91,G,pulse);
    }
    break;
   }
   case 'napfield':{
    let d=r*min(1,t0*7);
    // Two hinged pages. Draw both surfaces as the covers snap closed.
    const fold=1.5*(1-min(1,t0*4,life*4)),width=d*.78
    for(const side of [-1,1]){
     const angle=side*fold,span=cos(angle)*width,rise=sin(fold)*width
     const sx=side*cos(atan2(dx,dz)),sz=-side*sin(atan2(dx,dz))
     for(const [u,v] of [[0,0],[1,0],[1,1],[0,1]]){
      const depth=(v-.5)*d*1.14
      p.v(x+sx*u*span+dx*depth,.265+rise*u,z+sz*u*span+dz*depth,W,.92,.627+.121*(side>0?u:1-u),.127+.121*(1-v))
     }
     glow.line(x+sx*span-dx*d*.57,.27+rise,z+sz*span-dz*d*.57,x+sx*span+dx*d*.57,.27+rise,z+sz*span+dz*d*.57,.115,M,.94)
    }
    p.ring(x,.09,z,d,d,0x39286e,.38*a);
    p.sprite(60,x,.095,z,d*2.44,d*2.44,0x391f85,.89*a,.25*t,true);
    p.sprite(61,x,.11,z,d*2.26,d*2.26,M,.89*a,-.42*t,true);
    for(let i=0;i<8;i++){
     let angle=t*.68+i*2.399,dist=d*(.38+.18*sin(i*9+t*1.7));
     p.sprite(16+i%4,x+sin(angle)*dist,.37,z+cos(angle)*dist,4.1,1.72,0x5be3de,.41*a,.31*sin(angle));
    }
    p.ring(x,.11,z,d,.13,M,.89*a);
    p.ring(x,.113,z,d+.043,.05,c,.96*a);
    for(let j=0;j<32;j++){
     const u=TAU*j/32,v=TAU*(j+1)/32;
     const h=.31+.11*sin(t*4+u*7);
     p.v(x+sin(u)*d,.12,z+cos(u)*d,M,.53*a);
     p.v(x+sin(v)*d,.12,z+cos(v)*d,M,.53*a);
     p.v(x+sin(v)*d,h,z+cos(v)*d,M,0);
     p.v(x+sin(u)*d,h,z+cos(u)*d,M,0);
    }
    for(let j=0;j<4;j++){
     p.ring(x,.12,z,d*.82,.058,M,.86*a,t*.57+j*PI*.5,1.16,true);
     const h=j*PI*.5-t*.4;
     glow.sprite(63,x,.156,z,d*1.63,d*1.63,0xc2e0bc,a*.44,h,true);
    }
    p.sprite(17,x,.15,z,4.42,4.42,0x665681,a,-t*.32,true);
    for(let i=0;i<19;i++){
     const h=TAU*i/19-t*.24;
     let f=(.467*t+i*1.618)%1,d2=d*(.63+.28*sin(i*17));
     glow.sprite(i%2?STAR:RAY,x+sin(h)*d2,.23+f*2.25,z+cos(h)*d2,.48,.48,i%2?M:W,a*sin(f*PI),sin(h)*.32);
    }
    break;
   }
   case 'inferno':{
    let d=r*(.976+.024*cos(t*7));
    p.sprite(60,x,.101,z,2.46*r,2.46*r,0xff8935,.51*a,-t*.41,true);
    p.ring(x,.104,z,r,r,0xdd6411,.13*a);
    p.ring(x,.106,z,r-.08,.73,0xb02409,.27*a);
    glow.sprite(61,x,.111,z,2.23*r,2.23*r,O,.76*a,t*.4,true);
    p.ring(x,.113,z,r+.036,.064,c,.94*a);
    
    for(let i=0;i<27;i++){
     const angle=TAU*i/27+t*.82;
     const h=1.31+.36*sin(i*4.51+t*9)+.31*cos(i*13+t*13);
     fire(x+sin(angle)*d*.935,z+cos(angle)*d*.935,h,i,a);
     glow.sprite(FLAME,x+sin(angle+.12)*d*.93,.26,z+cos(angle+.12)*d*.93,1.55,1.02,Y,a*.93,-.29);
    }
    break;
   }
   case 'grease':{
    // Rounded ends match the capsule hit test exactly.
    const d=atan2(dx,dz),l=len*min(1,t0*8),X=x+dx*l,Z=z+dz*l;
    function band(left,right,color,alpha){
     p.v(x+dz*left,.097,z-dx*left,color,alpha);
     p.v(X+dz*left,.097,Z-dx*left,color,alpha);
     p.v(X+dz*right,.097,Z-dx*right,color,alpha);
     p.v(x+dz*right,.097,z-dx*right,color,alpha);
    }
    band(-r,r,0x541d0d,a*.3);
    for(let i=0;i<12;i++){
     let f=(i+.5)/12;
     p.sprite(60,x+dx*l*f,.115,z+dz*l*f,3.3,2.8,0x943410,.52*a,i*5.5,true);
    }
    p.ring(x,.099,z,r,r,0x541d0d,a*.3,d+PI*.5,PI);
    p.ring(X,.099,Z,r,r,0x541d0d,a*.3,d-PI*.5,PI);
    for(const s of [-1,1]){
     band(s*r,s*(r-.047),O,.61*a);
     for(let i=0;i<15;i++){
      const f=(i+.5)/15,side=s*r*(.55+.24*sin(i*23+t*2.36));
      const h=1.29+.47*sin(t*9+s*i)+.21*cos(t*14+i*5.65);
      fire(x+dx*l*f+dz*side,z+dz*l*f-dx*side,h,s*i,a*.91);
     }
    }
    break;
   }
   case 'harvest':
   case 'bloom':{
    const big=type==='harvest',f=big?t0/q.max:max(0,(t0-.75)/(q.max-.75))
    if(!big&&t0<.75)break
    const X=q.ox+(x-q.ox)*f,Z=q.oz+(z-q.oz)*f
    const y=(big?q.oy:.5)*(1-f)+sin(f*PI)*(big?5.3:2.2)+.35
    const tint=big?G:0xe8ce54
    p.ring(x,.083,z,r,r,0x425e1c,.27)
    p.ring(x,.103,z,r,.106,tint,.89)
    p.ring(x,.118,z,max(.1,r*(1-f)),.086,W,.7)
    solid.draw('floret',X,y,Z,t*5,big?4.2:1.88,f*PI*2,t*3)
    glow.sprite(SOFT,X,y,Z,big?3.64:1.72,big?3.64:1.72,tint,.48)
    for(let j=0;j<6;j++){
     const phi=j*PI/3+t*.74
     solid.draw('leaf',x+sin(phi)*r*f,.08+.45*f,z+cos(phi)*r*f,phi,.91*f,-f,.26)
    }
    if(random()<dt*26)spark(SPARK,X,y,Z,.19,tint,.4,rng(-1,1),.8,rng(-1,1),2,.89)
    break
   }
  }
 }

 function drawUnit(u,state){
  if(!u.dead&&u.gems&&Object.values(u.gems).some(end=>end>state.time)){
   const H=hOf(u)+.99+.13*sin(t*7)
   solid.draw('prism',u.x,H,u.z,t*4,.58,.15,.21)
   glow.sprite(STAR,u.x,H,u.z,1.45,1.45,0x71ffed,.77,t)
  }
  if(!u.dead&&u.kind==='tower'&&u.target){
   const foe=state.units.find(v=>v.id===u.target)
   if(foe&&!foe.dead&&foe.kind==='champ'){
    const tint=0xff5025,charge=max(0,1-u.attackCd/.85)
    const y=foe.y+(foe.duck?.68:1.07)
    p.line(u.x,4.86,u.z,foe.x,y,foe.z,.035,tint,.64,.014,.55)
    const f=(t*2)%1
    glow.sprite(SOFT,u.x+(foe.x-u.x)*f,4.86+(y-4.86)*f,u.z+(foe.z-u.z)*f,.37,.37,tint,.95)
    p.ring(foe.x,.09,foe.z,1.55-.39*charge,.071,tint,.94,t*4,5.76,true)
   }
  }
  if(u.dead||u.kind!=='champ'){history.delete(u.id);return}
  const {x,z}=u,y=u.y||0,c=ink[u.hero]||W;
  let m=history.get(u.id);
  if(!m){m={x,z,y,step:0,trail:[],side:1};history.set(u.id,m)}
  let dx=x-m.x,dz=z-m.z,dist=Math.hypot(dx,dz);
  if(dist>5){dist=0;m.step=0;m.trail.length=0}
  m.step+=dist;
  if(u.hero==='rat'){
   if(u.channel){
    const wind=1-u.channel*.5
    for(let j=0;j<(opts.lite?18:36);j++){
     const f=(t*(.84+.57*wind)+j*.618)%1,a=j*2.4+f*1.9,r=(1-f)*7.4
     const px=x+r*cos(a),pz=z+r*sin(a)
     glow.sprite(j%4?SPARK:STAR,px,y+.1+f*2,pz,.19,.43,j%2?0xff8f3e:0xfff9c2,sin(f*PI),a)
     if(j%5===0)p.sprite(PUFF,px,y+.1+f*1.8,pz,1.1,1.3,0x957f6a,.32*sin(f*PI),a)
    }
    glow.ring(x,y+.11,z,6*(1-wind)+.42,.15,0xfb7533,.94,t*6,5.5,true)
   }
   if(u.nicotine||u.nic){
    const hue=u.nic?0xff7629:0xffb154
    glow.sprite(SOFT,x,y+.11,z,2.9,2.9,hue,.31+.09*sin(t*18),t,true)
    if(u.nic){
     if(dist>.025&&(t>=(m.echoAt||0))){
       m.echoAt=t+.047
       m.echo??=[];m.echo.push({x,y,z,dir:u.yaw,t})
     }
     if(m.echo){
      m.echo=m.echo.filter(e=>e.t+.19>t)
      for(const e of m.echo){
       const strength=.29*(1-(t-e.t)/.19)
       glow.sprite(SOFT,e.x,e.y+.85,e.z,1.6,1.52,0xff7118,strength)
       glow.sprite(SOFT,e.x+sin(e.dir)*.79,e.y+1.1,e.z+cos(e.dir)*.79,1.2,1.25,0xffbd23,strength)
      }
     }
     for(let j=0;j<13;j++){
      const a=t*7+j*2.4,k=(t*2+j*.412)%1
      glow.sprite(SPARK,x+.88*sin(a),y+.16+2*k,z+.88*cos(a),.18,.63,j%3?hue:Y,sin(k*PI),-.35*sin(a))
     }
     if(dist>.025){
      const vel=Math.hypot(u.vx,u.vz)||1
      for(const side of [-1,1]){
       const ax=x+.44*side*cos(u.yaw),az=z-.44*side*sin(u.yaw)
       glow.line(ax,y+.66,az,ax-u.vx/vel*2.5,y+.26,az-u.vz/vel*2.5,.09,hue,.85)
      }
     }
    }
   }
   if(u.burn)glow.sprite(SOFT,x,y+1.27,z,1.25,1.25,0xff4315,.5+.2*sin(19*t))
  }
  if(u.hero==='pickle'){
   if(u.wind?.skill==='blade'){
    const {dx:X,dz:Z}=u.wind,dir=atan2(X,Z)
    if(u.combo===1){
     for(const side of [-1,1]){
      const a=x+side*Z*1.07,b=z-side*X*1.07
      p.line(a,.13,b,a+6.3*X,.13,b+6.3*Z,.074,G,.94)
     }
     p.line(x+4.35*X,.11,z+4.35*Z,x+6.3*X,.11,z+6.3*Z,2.12,Y,.58)
    }else if(u.combo===2){
     p.ring(x,.11,z,5.1,1.72,Y,.38,dir-1.7,3.4)
     glow.ring(x,.13,z,5.1,.12,Y,.88,dir-1.7,3.4)
    }else{
     p.ring(x+X*3,.12,z+Z*3,3.55,.11,G,.94)
     p.ring(x+X*3,.12,z+Z*3,1.85,1.84,Y,.44)
     glow.ring(x+X*3,.14,z+Z*3,1.85,.12,Y,.96)
    }
   }
   const flow=rigs?.get(u.id)?.a?.sap
   if(flow?.core&&lod(x,z)>.32){
    const {core,ends,beat,phase}=flow, beast=ends.length>1,hot=!!(u.wind||u.mower||u.finish||u.spin||u.march)
    const tint=beast?Y:G
    const strength=beast?2.7:1.22
    glow.sprite(SOFT,core.x,core.y,core.z,strength,strength,beast?G:0xff3757,.16+.35*beat)
    glow.sprite(STAR,core.x,core.y,core.z,strength*beat,strength*beat,Y,.73,t*3)
    if((m.pump??-1)!==Math.floor(phase)){
      m.pump=Math.floor(phase)
      if(u===self&&(hot||beast||u.rage>=50))sound('pulse',core.x,core.z,.44)
      for(let i=0;i<(beast?21:12);i++){
        const d=i*2.4,v=rng(.8,3)
        spark(i%3?DROP:-3,core.x,core.y,core.z,rng(.07,.18),i%4?G:Y,.64,v*sin(d),rng(1.6,4.1),v*cos(d),13,.96,7)
      }
    }
    const last=m.tips||[]
    if(last.length!==ends.length||dist>4)m.streaks=[]
    m.streaks??=[]
    for(const line of m.streaks){
      line.life-=dt
      const f=Math.max(0,line.life/line.max)
      if(f<=0)continue
      const {a,b}=line
      if(line.dirt){
        p.line(a.x,.054,a.z,b.x,.054,b.z,.235,0x231705,.9*f,.235,.9*f)
        p.line(a.x,.069,a.z,b.x,.069,b.z,.063,G,.93*f,.063,.93*f)
        glow.line(a.x,.073,a.z,b.x,.073,b.z,.18,Y,f*f*.74,.18,.71*f*f)
        continue
      }
      p.line(a.x,a.y,a.z,b.x,b.y,b.z,.092*f,tint,.94*f,.01,.04)
      glow.line(a.x,a.y,a.z,b.x,b.y,b.z,.32*f,G,.62*f,.02,.02)
    }
    m.streaks=m.streaks.filter(v=>v.life>0).slice(-94)
    for(let i=0;i<ends.length;i++){
      const end=ends[i],prev=last[i]
      if(!prev||end.distanceTo(prev)>7)continue
      const grounded=end.y<.067&&prev.y<.067
      if(grounded&&dist<.001)continue
      const life=grounded&&!beast?1.18:grounded?.42:.18
      m.streaks.push({a:prev,b:end,life,max:life,dirt:grounded&&!beast})
      if(grounded&&dist>.001){
        if(!beast){
          spark(-3,end.x,.14,end.z,.136,G,.52,rng(-2,2),rng(2,4),rng(-2,2),14,.95,14)
          spark(DROP,end.x,.14,end.z,.124,0x80532a,.32,rng(-2,2),rng(1,3),rng(-2,2),12)
          if(random()<dt*19)scorch(end.x,end.z,.32,1.4,.59)
        }
        glow.sprite(STAR,end.x,.14,end.z,.57,.57,Y,.91,t*6)
        for(let j=0;j<(beast?2:5);j++)spark(j?-1:-3,end.x,.11,end.z,rng(.035,.087),j%2?Y:G,rng(.19,.39),rng(-2,2)-dx*7,rng(1,3.8),rng(-2,2)-dz*7,13,.88,7)
      }else if(hot||u.attackCd>.01){
        spark(-3,end.x,end.y,end.z,.17,G,.44,rng(-3,3),rng(-.6,3),rng(-3,3),10,.92,11)
      }
    }
    m.tips=ends.slice()
   }
   const anger=u.rage||0
   if(anger>=75){

    if(random()<dt*12)spark(17,x+rng(-.53,.53),y+2.21,z,.79,0xf6d08c,.61,0,2.18,0,0,.58)
    if(anger>=100&&(m.rage||0)<100){sound('seethe',x,z);mania(x,2,z,6)}
    if(clips&&anger>=100){
     for(let j=0;j<3;j++){
      const a=t*3+j*TAU/3
      p.sprite(5+Math.floor(t*11)%3,x+1.13*sin(a),y+2.64+.18*cos(a),z+1.13*cos(a),.57,.57,W,.91,a*.29)
     }
    }
   }
   m.rage=anger
   if(u.broc){
    p.ring(x,.094,z,1.66,.07,G,.76,t*4,5.15,true)
    if(random()<dt*17)spark(SPARK,x+rng(-1.3,1.3),.4,z+rng(-1.3,1.3),.14,Y,.6,0,3,0)
   }
  }

  if(u.hero==='crab'&&m.step>2.7){m.step%=2.7;spark(STAR,x,.36,z,.28,c,.46,0,.84,0,.86,1.54)}
  if(u.glider||u.sprinting||u.haste||u.jump){
   if(dist>.01)m.trail.unshift({x,z,y:y+(u.jump?.51:u.glider?.59:1.07),a:1,width:u.glider?.14:.042});
   if(u.glider&&random()<dt*29)spark(u.hero==='crab'?STAR:SPARK,x+rng(-.51,.51),y+.53,z+rng(-.51,.51),.24,c,.36,0,rng(1,2),0,0,.96,4);
  }
  if(m.trail.length){
   const q=m.trail;
   for(let j=0;j<q.length;j++)q[j].a-=dt*5.3;
   while(q.length&&(q.length>17||q[q.length-1].a<=0))q.pop();
   for(let j=1;j<q.length;j++){
    const from=q[j-1],to=q[j],d=atan2(from.x-to.x,from.z-to.z);
    for(let side of [-1,1]){
     const xOffset=cos(d)*.65*side,zOffset=-sin(d)*.65*side;
     p.line(from.x+xOffset,from.y,from.z+zOffset,to.x+xOffset,to.y,to.z+zOffset,from.a*from.width,u.glider?(side===1?B:0xaa74ff):c,from.a*.74,to.a*to.width,to.a*.62);
    }
   }
  }
  if(u.drain||u.mog||u.ascend){
   const tint=u.mog?0xff7721:u.surge?0xffcf60:spirit,R=u.drain?(u.mog?11:7):u.mog?4.6:1.9
   if(u.mog||u.drain){
    p.ring(x,y+.13,z,R,.09,tint,.85,t*2,5.7,true)
    p.ring(x,y+.16,z,R*.91,.05,tint,.72,-t*3,4.1,true)
    for(let j=0;j<28;j++){
     const f=(t*.78+j*.376)%1,a=j*2.4+t*1.2,r=u.mog?2.7+f:R*(1-f)
     glow.sprite(STAR,x+cos(a)*r,y+f*(u.mog?6:1.6),z+sin(a)*r,.21,.66,tint,sin(f*PI))
    }
   }
   p.ring(x,.095,z,R,R,tint,u.mog?.21:.29)
   glow.sprite(SOFT,x,y+.2,z,4,4,tint,.38,t,true)
   for(let i=0;i<17;i++){
    const f=(t*.79+i*.47)%1,a=i*2.4+t*1.3+f,r=R*(1-f)
    glow.sprite(SOFT,x+r*cos(a),y+.17+f*f*1.6,z+r*sin(a),.24,.47,tint,sin(f*PI))
   }
  }
  if(u.ward>0&&u.shield>0){
   // A translucent spherical ward follows the mage through jumps. Its meridians
   // spiral upward, and the far side is naturally occluded by the character.
   const alpha=min(1,u.ward*4.7),R=(u.mog?3.9:1.69)+.035*sin(7*t),cy=y+(u.mog?3:1.31);
   const w=R*2.24;
   glow.sprite(61,x,cy,z,w,w,M,alpha*.76,t*.37);
   p.sprite(63,x,cy,z,w,w,0xabebff,alpha*.85,-t*1.55);
   p.sprite(SOFT,x,cy,z,R*2,R*2,0x4aacc4,.16*alpha);
   for(let i=0;i<24;i++){
    const l=(t*.41+i/24)%1,h=(l*2-1)*R;
    const radius=sqrt(max(0,R*R-h*h)),angle=i*2.39996+t*.63;
    glow.sprite(SPARK,x+radius*sin(angle),cy+h,z+radius*cos(angle),.173,.27,M,alpha*sin(PI*l));
    if(i%6===0)p.ring(x,cy+h,z,radius,.051,M,.73*alpha*sin(PI*l),angle,4.7,true);
   }
  }
  if(m.ward&&!(u.shield>0&&u.ward>0)){
   burst(x,1.31+y,z,M,14,.87,3);sound('magic',x,z,.66);
  }
  m.ward=u.ward>0&&u.shield>0;
  if(u.hero==='pickle'&&u.charged){
   for(const side of [-1,1]){
    const X=x+.67*cos(u.yaw)*side+.42*sin(u.yaw),Z=z-.67*sin(u.yaw)*side+.42*cos(u.yaw);
    glow.sprite(SOFT,X,y+1.27,Z,1.52,1.52,G,.68+.24*sin(t*31));
   }
  }
  if(u.hero==='pickle'&&u.volleyLeft!==m.volley&&m.volley>0&&!u.stun){
   const X=x+sin(u.yaw)*1.15,Z=z+cos(u.yaw)*1.15;
   sound('pickle',x,z,.82);spores(X,y+1.36,Z,.71,6);flash(X,y+1.36,Z,G,.83);
  }
  m.volley=u.volleyLeft;
  if(u.fury&&u.hero==='burger'){
   const beat=4-u.fury
   for(const start of [0,.34,.79]){
    const f=(beat-start)/.58
    if(f>=0&&f<1){
     const radius=.52+f*2.4
     p.ring(x,y+1.57+f*.54,z,radius,.052,W,.76*(1-f))
     glow.sprite(STAR,x,y+2.67,z,.65+f,.65+f,0x9ccfff,.8*(1-f),t*2)
    }
   }
   const phase=t*2.87,h=y+2.01;
   for(const side of [-1,1]){
    const X=x+side*1.14*cos(phase),Z=z+side*1.14*sin(phase);
    solid.draw('prism',X,h+.27*sin(phase*2),Z,phase,.44,.14,.27);
    glow.sprite(SOFT,X,h+.27*sin(phase*2),Z,.81,.91,B,.41);
   }
  }
  if(u.glider){
   const d=u.yaw;
   for(const side of [-1,1]){
    const X=x+cos(d)*side*.65-sin(d)*.41,Z=z-sin(d)*side*.65-cos(d)*.41,H=y+.54;
    const color=side===1?B:0xa57aff;
    const l=1.57+.23*sin(t*13);
    glow.line(X,H,Z,X-sin(d)*l,H-.18,Z-cos(d)*l,.33,color,.79,.013,0);
    glow.sprite(SOFT,X,H,Z,.79,.62,color,.81);
    if(random()<dt*16)spark(SPARK,X,H,Z,.23,color,.33,-sin(d)*4,.78,-cos(d)*4,0,.78);
   }
  }
  if(u.reload>0){
   const f=min(1,u.reload/1.15),X=x-.61*cos(u.yaw),Z=z+.61*sin(u.yaw);
   for(let j=0;j<3;j++){
    const a=t*8+TAU*j/3;
    solid.draw('leaf',X+f*.39*sin(a),y+1.27+f*.27*cos(a),Z,t*6,.14,.6,a);
   }
  }
  if(u.curse>0){
   const opacity=min(1,u.curse*3);
   glow.sprite(61,x,.14,z,2.61,2.61,curse,opacity*.74,t,true);
   for(let j=0;j<4;j++){
    const a=j*TAU/4+t*2.6,X=x+sin(a)*.81,Z=z+cos(a)*.81;
    const h=y+.83+.61*sin(a*2+t);
    p.sprite(17,X,h,Z,.79,1.12,0x381958,.61*opacity,a);
    glow.sprite(SOFT,X,h,Z,.44,.54,curse,.69*opacity);
   }
  }
  if(u.ghost>0&&Number.isFinite(u.ghostX)&&Number.isFinite(u.ghostZ)){
   const X=u.ghostX,Z=u.ghostZ;
   glow.sprite(61,X,.13,Z,2.11,2.11,spirit,min(1,u.ghost*3)*.43,t,true);
   if(random()<dt*13)spark(PUFF,X,.2,Z,1.38,spirit,.52,rng(-.66,.66),.65,rng(-.66,.66),0,.37,1.1);
  }
  if(u.charged||u.haste||u.invincible){
   const color=u.invincible?B:c;
   p.ring(x,y+.12,z,1.07,.094,color,.95,t*3,4.12,true);
   p.ring(x,y+.12,z,1.12,.078,W,.91,t*3+4.12,2.16,true);
   if(u.invincible)glow.sprite(61,x,y+1.27,z,3.5,3.5,color,.49);
  }
  if(u.bait){
   const target=state.units.find(v=>v.id===u.mark);
   if(target&&!target.dead){
    const level=target.kind==='champ'?2.88:1.45;
    solid.draw('bait',target.x,level+.14*sin(t*8)+(target.y||0),target.z,t*3,.77,.37);
    p.ring(target.x,.14,target.z,1.19,.112,Y,.93);
   }
  }
  if(u.plague&&u.plagueStacks){
   for(let j=0;j<u.plagueStacks;j++){
    const a=j*TAU/u.plagueStacks+t*2.76;
    const X=x+sin(a)*.87,Z=z+cos(a)*.87;
    p.sprite(SPARK,X,y+1.28+.38*sin(t*4+j),Z,.21,.24,u.plagueStacks>=3?0xc6dc4a:V,.89,t);
   }
  }
  if(u.plague||u.brine){
   if(random()<dt*5)spark(PUFF,x+rng(-.48,.48),y+.78,z+rng(-.48,.48),1.08,u.plague?0x5f4061:0x658b39,.62,0,rng(.68,1.14),0,0,.61,.45);
   if(random()<dt*10)spark(SPARK,x+rng(-.68,.68),y+.41,z+rng(-.68,.68),.29,u.plague?V:G,.73,0,rng(1.6,2.8),0);
  }
  if(u.stun||u.fear){
   for(let i=0;i<3;i++){
    const d=t*6+i*TAU/3;
    p.sprite(RAY,x+sin(d)*.76,y+2.59+.1*cos(d),z+cos(d)*.76,.45,.45,u.stun?Y:V,1,t*3);
   }
  }
  if(u.sleep){
   if(random()<dt*8)spark(PUFF,x+rng(-.43,.43),y+2.26,z,1.53,0x756180,.91,.43,1.43,0,0,.76,-.45,.2);
   glow.sprite(63,x,y+2.84,z,.89,.89,M,.94,t*3);
  }
  if(u.root){
   for(let i=0;i<6;i++){
    const angle=i*TAU/6;
    solid.draw('leaf',x+sin(angle)*.48,y+.36,z+cos(angle)*.48,angle,.51,-.43,.07);
   }
  }
  if(u.root||u.slow){
   p.ring(x,y+.17,z,.95,.09,u.root?G:B,.94,t*4,5.8,true);
   if(u.root)p.ring(x,y+.43,z,.85,.105,G,.95,-t*4,5.8,true);
  }
  m.x=x;m.y=y;m.z=z;
 }
 const footprints=[]
 function contact(x,z,h,hero){
  footprints.push({x,z,h,hero})
 }
 function update(delta,state,objects,me){
  rigs=objects;self=me
  dt=min(.09,max(0,delta));t+=dt;camera.updateMatrixWorld();
  if(recentHits.size>96)for(const [id,at] of recentHits)if(t-at>1)recentHits.delete(id);
  p.begin();glow.begin();solid.begin();groundMarks();
  for(const {x,z,h,hero} of footprints){
   const w=hero==='rat'?.42:hero==='kaiser'?.83:.64
   p.sprite(SOFT,x,.054,z,w,w,0x160f0d,.79*max(.04,1-3*h),0,true)
  }
  footprints.length=0
  if(state){
   for(const q of state.zones||[])drawZone(q,state);
   for(const s of state.shots||[])drawShot(s);
   for(const u of state.units||[])drawUnit(u,state);
  }
  paintEffects();paintBits();
  p.end();glow.end();solid.end();
 }
 function footstep(u,x,z,side,mode){
  const near=lod(x,z)
  if(near<.74)return
  const weight=(u.duck?.34:u.sprinting?1.15:.88)*(side>0?1:.88)
  if(waterAt(x,z)&&mode!=='hub'){
   shock(x,z,.65*weight,0xc3ffff,.32,.087)
   for(let j=0;j<4;j++)spark(DROP,x,.16,z,rng(.07,.13),j%2?W:B,.26,rng(-1,1),rng(1,3),rng(-1,1),18,.74)
   sound('swim',x,z,weight)
  }else{
   const key={crab:'step',burger:'step',kaiser:'greave',rat:'paw',pickle:'rustle'}[u.hero]||'step'
   sound(key,x,z,weight)
   puff(x,.07,z,(u.hero==='rat'?.21:.37)*weight,0xc3af93,2)
   if(u.hero==='kaiser'&&u.sprinting)spark(SPARK,x,.06,z,.096,0xffbc71,.19,-u.vx*.13,1.26,-u.vz*.13,12,.82)
  }
 }
 return {...audio,puff,chomp,setClips(enabled){clips=!!enabled},event,update,clear,footstep,contact};
}

// Embedded faces/face_sloan.jpg for local play.
const SLOAN="data:image/jpeg;base64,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"
