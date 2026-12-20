import {beginTide,stepTide,titanDamage,tideKill,fly} from './tide.js'
import {bodyHeight} from './aim.js'

// The authoritative battle runs without a renderer, on either a local machine or the room host.
// Unit, zone and shot references in the snapshot are always numeric IDs.
const skill = (id,name,desc,cd,range) => ({id,name,desc,cd,range});
export const ON_FOOT=[
 skill('flick','Hardback','Throw the book for 105 damage and pin enemies.',3.5,18),
 skill('stamp','Knowledge Is Power','Slam the book for 90 damage and launch nearby enemies.',6,5.4),
 skill('coffee','Emergency Pierogi','Heal 90 HP and gain 20% speed for 2 seconds.',12,0),
 skill('returnCat','Return to Monke… Cat','At 100 power jump back onto the book with half cat HP.',0,0)
]
export const BROC_SKILLS=[
 skill('mower','Ripper Rush','Steer a 12m rush. Three wide claw strikes deal 135 each.',4,7),
 skill('quake','Stampede','Four stomps pull enemies in for 100 each. The last launches them.',7,7.5),
 skill('five','Meteor Floret','Tear off a floret. Deal 340 on contact or 190 splash and slow by 40%.',1.8,30),
 skill('finish','Earthshatter','Leap forward and slam for 260 plus 65 per remaining floret. Ends Brocclk.',0,9)
]
export const KITS = {
  burger:{
    name:'Ben Burgerbuns',title:'The Stream Sniper',role:'Skirmisher',
    hp:1610,damage:28,period:.16,range:17,speed:10.1,r:.83,
    passive:{name:'Scroll Wheel',desc:'Spray rapid, light shots. Every sixth shot is a heavy burst that slows its target.'},
    skills:[
      skill('burgerball','Burger Toss','Hurl three burgers in a fan. They burst on contact, slowing enemies in the splash.',4.1,23),
      skill('chud','Chud Attack','Call down four advancing stomps. Each launches foes, interrupting their attacks.',6.8,16),
      skill('moderator','Gem Alarm','Three bell strikes mark nearby enemies. Shoot gems to shatter them for splash damage and a slow. Gain faster movement and fire for 4s.',9,9),
      skill('spaceglider','SPACEGLIDER','Glide 55% faster for 7s. Fire 15 piercing shots per second at full stride. Gem Alarm boosts this to 20.',23,0)
    ]
  },
  pickle:{
    name:'Broccosloan',title:'The Briar Knight',role:'Fighter',
    hp:1550,damage:110,period:.46,range:30,speed:10.6,r:.67,
    passive:{name:'Growing Edge',desc:'Hold attack for a long cut, wide sweep and crushing slam. Hit the gold zones for bonus damage. The slam launches foes in its centre. Each swing sends a 30m wave.'},
    skills:[
      skill('buckshot','Stone Splitter','Cleave a 19m fault through enemies for 245 damage and a knock-up.',5,19),
      skill('jar','Uproot','Hook nearby enemies with roots, pulling them into sword range for 155 damage.',8,8),
      skill('hop','Briar Spiral','Spin forward 7m and cut through enemies for 180 damage.',8,7),
      skill('broc','Incredible Brocclk','At 100 rage, transform for 16s. Gain 650 temporary HP and claws. Lose a floret per 350 incoming damage or throw. R again to slam.',25,0)
    ]
  },
  rat:{
    name:'Daniel the Rat',title:'The Sewer Shiv',role:'Assassin',
    hp:1670,damage:76,period:.295,range:3.6,speed:10.7,r:.77,
    passive:{name:'Max Niccy',desc:'Every fifth light grants 5s of Rush. After 14s without a light, lose 35% damage, 25% bite speed and 1.5% HP/s down to 15%. Each pack strains sprinting. Rest between sprints to avoid coughing.'},
    skills:[
      skill('whip','Tail Whip','3 sweeps, 55 / 70 tip / 90 after burrow. Lit adds 15 and burn. Stack cheese for 4s. Bite for +45 / 125 / 300, or +60 / 155 / 385 lit. Full combo refunds 1.5s.',5,6.4),
      skill('bait','Sewer Dive','Dive 4m. Land on a foe to bury and stun for 1s. Otherwise tunnel for 2s and erupt for 165. Space erupts early for 220. E surfaces quietly.',10,4.6),
      skill('dive','Small Cig','Walk while lighting. Click or tap C in gold. Heal 6% and gain 6s of empowered bites and lashes. Perfect gives 8% and 7s. Rush locks C.',12,7),
      skill('swarm','NICCY RUSH','Channel for 2s with 35% damage reduction. Heal 28% max HP, gain double bite speed, +40% movement and 32m dives for 10s. First contact triggers a 300 damage knock-up.',80,32)
    ]
  },
  crab:{
    name:'Kacper',title:'The Polish Grimoire',role:'Battle mage',
    hp:1150,damage:88,period:.38,range:19,speed:10.5,r:.78,
    passive:{name:'Nine Lives, One Book',desc:'Every third page pierces. At zero cat HP, fight on foot. Earn 100 book power with hits to remount. Your human HP carries over.'},
    skills:[
      skill('chill','BOBER KURWA','Bober runs out and back for 210 / 90 damage. Gnawed foes take 20% more page damage for 4s. Send him through E for an orbit.',5,22),
      skill('napfield','Polish Literature','Pull foes into a giant book for 55 damage every half second for 3s. Bober grows and circles the pages.',8,17),
      skill('drift','Kawaii Overload','Deal 140 damage, push foes 3m and gain 35% speed for 2.5s. Six orbiting pages hit for 38 each. Champion hits refund 2s of Q.',10,5),
      skill('bigsleep','POLSKA GUROM','Call three eagle dives for 480 total damage. Cast while Bober is out for an extra 120 on landing.',24,23)
    ]
  },
  kaiser:{
    name:'Crickykaiser',title:'The Iron Warden',role:'Juggernaut',
    hp:1820,damage:107,period:.46,range:4.2,speed:9.55,r:.98,
    passive:{name:'Soul Forge',desc:'Sweep left, sweep right, then crush. Landing the third hit primes a leaping Q for 2.4s. Hits generate soul.'},
    skills:[
      skill('mace','Fault Line','Launch foes for 280 damage, or 420 against one. After the third hit, leap up to 7m for an extra 180.',4.3,8),
      skill('shards','Hellgate','Pull enemies close and gain 450 shield for 5s. Every blocked hit builds soul. A third strike detonates stored damage.',10,0),
      skill('siphon','Soul Vortex','Toggle at 30 soul. Steal 40 life per tick and slow foes. Restore active shield. Third hits double the drain for 2s. Costs 12 soul/s.',6,6.5),
      skill('curse','Lord Mogkaiser','Summon a fighting shade. On the drop, refill soul and ascend for 10s with +55% damage, +65% attack speed and 30% damage reduction.',38,0)
    ]
  }
};

import {draft as AUGMENTS,grant,items,modify,economy} from './mayhem.js'
export {AUGMENTS}
export const BOUNDS = {duel:{x:34,z:36},sandbox:{x:34,z:36},ffa:{x:34,z:36},siege:{x:16,z:112},coop:{x:34,z:36},hub:{x:16,z:18}};
export const BOSSES=[
  ['Leviathan','Break the shell'],].map(([name,move])=>({name,move}));
const HORDE=99999;
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
const dist=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
const norm=(x,z)=>{const d=Math.hypot(x,z)||1; return [x/d,z/d]};
const side=t=>t===0 ? 1:-1;
const champ=u=>u.kind==='champ';
const structure=u=>u.kind==='core'&&!u.boss||u.kind==='tower';
const hittable=(a,b)=>b&&!b.dead&&a.team!==b.team&&!(a.party&&b.party)&&!b.invincible&&!b.locked;
const blank=()=>({dx:0,dz:0,attack:false,sprint:false,cast:-1});
// Both local and network players supply directions, never positions or speeds.
function readInput(raw,u){
  const finite=v=>Number.isFinite(v)?clamp(v,-1,1):0;
  const [dx,dz]=norm(finite(raw.dx),finite(raw.dz));
  let [fx,fz]=norm(finite(raw.fx),finite(raw.fz));
  if(!fx&&!fz){fx=Math.sin(u.yaw);fz=Math.cos(u.yaw)}
  return {dx,dz,fx,fz,cast:raw.cast,attack:!!raw.attack,sprint:!!raw.sprint,duck:!!raw.duck,jump:!!raw.jump,slope:Number.isFinite(raw.slope)?clamp(raw.slope,-6,6):0,dist:Number.isFinite(raw.dist)?raw.dist:9};
}
const timers=['stun','sleep','slow','root','fear','invincible','plague','brine','hurt','air','push','buried','curse','baited'];
const heroTimers=['fury','haste','charged','ward','jumpCd','glider','busy','attackCd','castDelay','power','reload','shards','ghost'];
const dec=(u,k,d)=>u[k]=Math.max(0,u[k]-d);
const dotAlong=(x,z,dx,dz)=>x*dx+z*dz;
const lineDist=(u,l)=>{
  const x=u.x-l.x,z=u.z-l.z, t=clamp(dotAlong(x,z,l.dx,l.dz),0,l.len);
  return Math.hypot(x-t*l.dx,z-t*l.dz);
};

export class Battle{
  constructor(mode,heroId,enemyHeroId,emitFunction=()=>{},roster=null,level=1){
    this.emit=emitFunction;
    this.state={mode,time:0,winner:null,units:[],shots:[],zones:[],wave:0,nextWave:10,lost:[0,0]};
    this.uid=0;this.difficulty=1;
    this.ai=[{},{}];
    this.bounds=BOUNDS[mode];

    if(mode==='coop'||mode==='hub'){
      const players=roster||[heroId];
      this.ai=players.map(()=>({}));
      players.forEach((hero,i)=>{
        const a=i*2.39996,r=2.2*Math.sqrt(i);
        const u=this.addHero(i,hero,Math.sin(a)*r,Math.cos(a)*r+(mode==='coop'?8:3));
        u.yaw=Math.PI;
      });
      if(mode==='coop'){
        level=1;
        Object.assign(this.state,{level,waves:3+Math.floor((level-1)/4),bossName:BOSSES[level-1].name,
          bossMove:BOSSES[level-1].move,hazards:[],loot:[],nextWave:0,defeated:0});
        beginTide(this);
      }
      return;
    }
    if(mode==='ffa'){
      const players=roster||[heroId,enemyHeroId,'rat','crab','kaiser'];
      this.ai=players.map(()=>({}));
      players.forEach((hero,i)=>{
        // Spread large parties over the interior instead of stacking at the rim.
        const many=players.length>60;
        const angle=many?i*Math.PI*(3-Math.sqrt(5)):2*Math.PI*i/players.length;
        const radius=many?31*Math.sqrt((i+.5)/players.length):Math.min(29,11+players.length*.65);
        const u=this.addHero(i,hero,Math.sin(angle)*radius,Math.cos(angle)*radius);
        u.yaw=angle+Math.PI;
      });
      this.arena();return;
    }
    const start=mode==='siege'?104:mode==='duel'?11:7;
    const offset=mode==='siege'?3:0;
    this.addHero(0,heroId,offset,start);
    this.addHero(1,enemyHeroId,offset,-start);
    if(mode==='duel')this.arena();
    if(mode==='sandbox'){
      this.addHero(1,'burger',-5,-2);
      this.addHero(1,'rat',5,-2);
      this.addHero(1,'kaiser',8,-9);
    }
    if(mode==='siege'){
      for(let i=2;i<(roster?.length||0);i++)this.addHero(i%2,roster[i],3-3*Math.floor(i/2)%13,start*side(i%2))
      this.state.units.forEach((v,i)=>v.seat=i)
      this.state.scores=[0,0]
      for(const team of [0,1]){
        const s=side(team);
        for(let tier=0;tier<3;tier++){
          const u=this.unit(tier===2?'core':'tower',team,0,[36,62,84][tier]*s,[3200,3900,4900][tier],tier===2?2.55:1.52);
          Object.assign(u,{tier,locked:tier>0,range:tier===2?0:10.5,target:0,streak:0});
        }
      }
      this.state.nextWave=14;this.wave(true);
    }
  }
  arena(){
    const s=this.state;
    const boss=this.unit('core',-1,0,0,s.mode==='ffa'?1050:720,2.38);
    boss.neutral=true;boss.y=.48;
    s.wells=[[-14,-8],[14,8],[-14,8],[14,-8]].map(([x,z])=>({x,z,cd:0}));
  }
  rewards(dt){
    const s=this.state,b=s.units.find(u=>u.neutral);
    if(b.dead&&dec(b,'respawn',dt)<=0){
      b.dead=false;b.hp=b.maxHp;
      this.event('spawn',b);
    }
    b.y=.49+.13*Math.sin(s.time*2.1);
    b.yaw=s.time*.47;
    for(const well of s.wells){
      if(well.cd>0){dec(well,'cd',dt);continue}
      let recipient=null,nearest=1.88;
      for(const u of s.units){
        if(!champ(u)||u.dead||u.hp>=u.maxHp||u.y>1.2)continue;
        const d=dist(well,u);
        if(d<nearest){nearest=d;recipient=u}
      }
      if(recipient){
        this.heal(recipient,Math.round(recipient.maxHp*.14));
        well.cd=20;
        this.event('pickup',recipient);
      }
    }
  }
  unit(kind,team,x,z,hp,r){
    const u={id:++this.uid,kind,team,x,z,y:0,yaw:team?0:Math.PI,hp,maxHp:hp,r,dead:false,respawn:0,attackCd:0,status:''};
    if(!structure(u)) for(const k of timers)u[k]=0;
    this.state.units.push(u);
    return u;
  }
  addHero(team,hero,x,z){
    if(!Object.hasOwn(KITS,hero))hero=team?'pickle':'burger';
    const kit=KITS[hero];
    // First blood has a larger health pool to allow several rounds of abilities.
    const u=this.unit('champ',team,x,z,Math.round(kit.hp*(this.state.mode==='duel'?2:['coop','ffa'].includes(this.state.mode)?1.55:1)),kit.r);
    if(this.state.mode==='coop'||this.state.mode==='hub'){u.party=true;u.revive=0}
    if(this.state.mode==='hub'&&team<this.state.units.length-1&&this.state.units[team]?.disconnected){
      this.state.units.pop();this.state.units[team]=u;
    }
    Object.assign(u,{hero,homeX:x,homeZ:z,range:kit.range,level:1,kills:0,deaths:0,choices:[],augments:[],perks:[0,0,0,0,0,0]});
    if(this.state.mode==='siege')Object.assign(u,{bag:[],gold:1000,xp:0,strikes:0,drafts:1,perks:Array(AUGMENTS.length).fill(0)})
    this.clearHero(u);
    return u;
  }
  clearHero(u){
    if(u.hero==='rat'){
      const pack=u.pack??20,smoked=20-pack
      Object.assign(u,{pack,smoked,composure:14,withdrawal:false,drainClock:0,meter:(smoked%5)*20,batch:1,litCount:0,shortRush:false,window:.19,lungs:u.lungs||0,breath:1,cough:0})
    }
    for(const k of [...timers,...heroTimers]) u[k]=0;
    if(u.human)u.maxHp=u.catMax;
    u.human=false;u.bookCharge=0;u.kaspHP=u.kaspMax=550;u.turnPage=0;u.leaves=u.paws=u.snack=0;u.gems=u.gnawed=null
    if(u.hero==='pickle')Object.assign(u,{range:30,r:.67})
    Object.assign(u,{broc:0,rage:0,florets:0,brocShield:0,shrink:0,combo:0,wind:null,spin:0,chainUntil:0,march:0,mower:0,finish:0,boostShots:0,rageEarned:0,rageWindow:-1})
    u.counter=u.prime=u.surge=u.blow=u.leap=0;u.evade=u.evadeCD=u.vault=u.brackish=0;u.slam=u.souls=u.drain=u.ascend=u.mog=u.healUntil=u.needSoul=0;u.ammo=u.maxAmmo=0;u.scroll=0;u.ghostHero=null;u.curseSrc=0;u.baitSrc=0;
    Object.assign(u,{savedLife:false,riposte:0,guard:u.shell||0,out:false,whips:3,restock:0,cheeseBy:null,channel:0,nic:0,nicotine:0,exhale:0,misfire:0,burn:0,hyper:0,crash:0,dig:0,plunge:0,erupt:0,buried:0,drag:0,escape:0,hp:u.maxHp,y:0,dead:false,respawn:0,cd:[0,0,0,0],yaw:u.team?0:Math.PI,status:'',danger:false,
      duck:false,slope:0,sprinting:false,jump:0,shield:0,volleyLeft:0,buffered:-1,bufferTime:0,calmStacks:0,plagueStacks:0,brineStacks:0,vx:0,vz:0});
  }
  swap(heroId){
    if(this.state.mode!=='sandbox'||!Object.hasOwn(KITS,heroId))return;
    const u=this.state.units[0],k=KITS[heroId];
    Object.assign(u,{human:false,hero:heroId,maxHp:k.hp,range:k.range,r:k.r});
    this.resetSandbox();
  }
  resetSandbox(){
    const s=this.state;
    if(s.mode!=='sandbox')return;
    s.shots=[];s.zones=[];
    for(const u of s.units){
      this.clearHero(u);
      Object.assign(u,{x:u.homeX,z:u.homeZ,kills:0,deaths:0});
    }
  }
  get(id){return this.state.units.find(u=>u.id===id)}
  event(type,u,t=u,extra={}){
    this.emit({type,source:u.id,target:t.id,team:u.team,x:t.x,z:t.z,dx:Math.sin(u.yaw),dz:Math.cos(u.yaw),...extra});
  }
  burst(u,p,r,skill){
    this.event('burst',u,u,{x:p.x,z:p.z,r,skill});
    this.destroy(u,p,r,skill);
  }
  destroy(u,p,r,skill){
    this.event('destroy',u,u,{x:p.x,z:p.z,r,skill});
  }
  wave(initial=false){
    const s=this.state;
    s.wave++;
    for(const team of [0,1]){
      const lost=s.lost[team],sign=side(team);
      const count=s.units.filter(u=>u.kind==='minion'&&u.team===team&&!u.dead).length;
      for(let i=0;i<Math.min(5,18-count);i++){
        const ranged=i>=3;
        const z=sign*((initial?51:78)+(ranged?2:0));
        const h=(ranged?186:252)*(1+.19*lost);
        const m=this.unit('minion',team,(ranged?i-3.5:i-1)*1.7,z,Math.round(h),ranged?.46:.55);
        Object.assign(m,{ranged,range:ranged?7:1.5,attackCd:i*.05,damage:(ranged?23:18)*(1+.17*lost),lane:m.x,buff:lost});
      }
    }
  }
  buy(team,index){
    const u=this.state.units[team]
    if(this.state.mode!=='siege'||!u?.bag||!Number.isInteger(index)||!items[index]||u.bag.length>=6||u.bag.includes(index)||(!u.dead&&(u.out||u.z*side(u.team)<95)))return false
    const [,cost,,key,val]=items[index]
    if(u.gold<cost)return false
    u.gold-=cost;u.bag.push(index);grant(u,key,val)
    this.event('augment',u,u,{index:0});return true
  }
  offer(u){
    const pool=AUGMENTS.map((_,i)=>i).filter(i=>!u.augments.includes(i)&&(u.hero==='rat'||AUGMENTS[i].key!=='carrier'));
    u.choices=[];
    for(let i=0;i<3;i++)u.choices.push(pool.splice(Math.floor(Math.random()*pool.length),1)[0]);
  }
  choose(team,index){
    const u=this.state.units[team];
    if(!u||!champ(u)||!u.choices.includes(index))return false;
    u.choices=[];
    u.augments.push(index);
    grant(u,AUGMENTS[index].key,AUGMENTS[index].val)
    this.event('augment',u,u,{index});
    if(u.augments.length<u.drafts)this.offer(u);
    return true;
  }
  heal(u,n,raidReward=false){
    if(u.dead||u.hp>=u.maxHp)return;
    const amount=Math.min(this.state.tide&&!raidReward?n*.55:n,u.maxHp-u.hp);
    u.hp+=amount;u.healUntil=this.state.time+.76;u.healGain=Math.ceil(amount);
    if(amount>=6)this.event('heal',u,u,{amount:Math.round(amount)});
  }
  chargeBook(a,gain){
    if(!a.human||a.dead||a.bookCharge>=100)return
    a.bookCharge=Math.min(100,a.bookCharge+gain)
    if(a.bookCharge===100)this.event('recharged',a)
  }
  hit(a,b,n,skill,finisher=false,cheese=0){
    const s=this.state;
    if(!hittable(a,b)||s.winner!==null)return;
    if(a.hero==='rat'&&a.withdrawal)n*=.65
    if(b.channel)n*=.65;
    if(!structure(b)&&b.sleep>0&&skill!=='napfield'){
      b.sleep=0;
      const caster=this.get(b.sleepSrc)||a;
      this.burst(caster,b,2,'bigsleep');
      if(b.sleepDamage>180&&!caster.dead)caster.calmStacks=2;
      n+=b.sleepDamage||215;
    }
    if(champ(a)){
      if(champ(b)&&s.mode!=='sandbox')n*=.74;
      n*=(1+.12*a.perks[0])*(a.power?1.35:1);
      if(structure(b)){
        if(!['attack','brine','sauce','calm'].includes(skill))n*=.66;
        if(b.kind==='tower'&&!s.units.some(m=>m.kind==='minion'&&m.team===a.team&&!m.dead&&dist(m,b)<11))n*=.48;
      }
    }
    // Aggression includes a hit absorbed by a ward. Once acquired, ordinary
    // tower targeting keeps the attacker until they leave or become invalid.
    if(s.mode==='siege'&&n>0&&champ(a)&&champ(b)&&!a.dead){
      for(const tower of s.units){
        if(tower.kind!=='tower'||tower.team!==b.team||tower.dead||tower.target===a.id)continue;
        if(dist(tower,a)>tower.range||dist(tower,b)>tower.range||!hittable(tower,a))continue;
        tower.target=a.id;tower.streak=0;
        tower.attackCd=clamp(tower.attackCd,.22,.36);
        this.event('retaliate',tower,a,{r:tower.range});
      }
    }
    if(s.mode==='siege'){
      n=modify(this,a,b,n,skill,dist(a,b))
      if(b.guard){const taken=Math.min(n,b.guard);b.guard-=taken;n-=taken;if(n<=0)return}
    }
    if(a.mog)n*=1.55;else if(a.ascend)n*=1.12;
    if(b.mog)n*=.7;
    if(b.broc)n*=.85
    if(b.ward&&b.shield>0){
      const blocked=Math.min(b.shield,n);
      n-=blocked;b.shield-=blocked;
      if(b.hero==='kaiser'){b.counter=Math.min(350,b.counter+blocked*.65);b.souls=Math.min(100,b.souls+blocked*.12)}
      if(!b.shield){b.ward=0;this.event('burst',b,b,{skill:'drift',r:1.8})}
      if(n<=0)return;
    }
    if(a.human&&!a.dead&&['ink','flick','stamp'].includes(skill)&&!structure(b)&&n>=.5){
      let gain=skill==='ink'?(champ(b)||b.boss?13:7):18
      if(skill==='stamp'){gain=Math.min(12,a.slamLeft||0);a.slamLeft-=gain}
      this.chargeBook(a,gain)
    }
    if(skill==='calm'||skill==='leaves')if(b.gnawed?.[a.id]>s.time)n*=1.2
    if(b.titan)n=titanDamage(s,a,b,n,skill);
    const dealt=Math.min(n,b.hp+(b.brocShield||0))
    if(a.hero==='pickle'&&!structure(b))this.anger(a,dealt*(champ(b)?.06:.02))
    if(b.hero==='pickle'){
      if(!b.broc)this.anger(b,dealt*.08)
      else {
        b.chips+=dealt
        const blocked=Math.min(n,b.brocShield)
        b.brocShield-=blocked;n-=blocked
        while(b.chips>=350&&b.broc&&!b.finish){b.chips-=350;this.shed(b)}
        if(n<=0){this.event('hit',a,b,{skill,amount:Math.round(blocked)});return}
      }
    }
    const basic=skill==='attack'||skill==='sauce'||skill==='brine'||skill==='calm'
    if(a.lucky&&basic&&Math.random()<.25)n*=2
    if(a.finishLow&&champ(b)&&b.hp-n<b.maxHp*.08)n=b.hp
    const amount=Math.round(n)
    if(a.vamp&&!structure(b))this.heal(a,Math.min(amount,b.hp)*a.vamp*(basic?2:1))
    if(a.runFast&&champ(b)&&skill!=='plague')a.haste=1.5
    if(a.bounce&&basic){
      const other=s.units.find(v=>v!==b&&!structure(v)&&hittable(a,v)&&dist(v,b)<7)
      if(other)this.hit(a,other,amount*.6,'bounce')
    }
    if(a.hero==='kaiser'&&!a.dead&&!structure(b)){
      if(skill==='attack'||skill==='mace')a.souls=Math.min(100,a.souls+(skill==='attack'?14:22))
      if(skill==='siphon')this.heal(a,dealt)
    }
    if(champ(a)&&!structure(b)&&a.perks[4])this.heal(a,Math.min(b.hp,amount)*.09*a.perks[4]);
    b.hp=Math.max(0,b.hp-amount);
    if(!structure(b))b.hurt=4;
    const impact=finisher||['mace','bait','bury','hop','bigsleep'].includes(skill)||a.combo===3&&(skill==='brine'||skill==='claw'||skill==='attack'&&a.hero==='kaiser')||cheese===3
    this.event('hit',a,b,{amount,skill,impact:!!impact,...(cheese?{cheese}:{})});
    if(b.hp>0)return;
    if(b.miracle&&!b.savedLife){b.savedLife=true;b.hp=1;b.invincible=1.15;this.burst(b,b,2.8,'drift');return}
    if(b.hero==='crab'&&!b.human&&b.kaspHP>0){
      b.human=true;b.bookCharge=0;b.catMax=b.maxHp;b.maxHp=b.kaspMax;b.hp=b.kaspHP;b.turnPage=1.05;
      b.catReady=s.time+b.cd[3];b.cd=[0,0,0,0];
      b.stun=b.root=b.fear=b.sleep=b.air=b.push=b.jump=b.y=b.ward=b.shield=b.leaves=b.castDelay=b.attackCd=0
      b.invincible=.85;b.buffered=-1;b.calmStacks=0
      this.event('burst',b,b,{skill:'stand',r:3});return
    }
    if(champ(b))this.chargeBook(a,30)
    b.dead=true;b.channel=b.nic=b.nicotine=b.exhale=b.dig=b.plunge=b.hyper=b.burn=0;b.drag=b.escape=0
    if(s.mode==='siege'){
      for(const w of s.units)if(w.bag&&w.team!==b.team){
      const [gold,xp]=champ(b)?[320+Math.min(400,100*Math.max(0,b.kills-w.kills)),95]:structure(b)?[410,130]:[36+(w.tax||0)+(champ(a)?22:0),24]
      w.gold+=gold;w.xp+=xp*(1+(w.study||0))}
    }
    if(b.broc)this.unbroc(b)
    if(a.hero==='pickle'&&(champ(b)||b.boss||b.elite||b.neutral))this.anger(a,champ(b)?20:12)
    b.mog=b.ascend=b.drain=b.slam=b.souls=0;
    b.gems=null;b.curse=b.fury=b.glider=b.shards=b.ghost=b.reload=0;
    if(s.mode==='coop'){
      if(s.tide)tideKill(this,b);
      if(champ(b)){
        b.deaths++;b.revive=0;b.sprinting=false;b.status='Downed';
        b.jump=b.ward=b.volleyLeft=b.y=0;
        if(!s.units.some(u=>champ(u)&&!u.dead))s.winner=-1;
      }else{
        s.defeated++;
        if(champ(a))a.kills++;
        if(!s.tide&&!b.boss&&(s.defeated%3===1||b.elite)){
          const type=['heal','power','heal','haste'][Math.floor(s.defeated/3)%4];
          s.loot.push({id:++this.uid,x:b.x,z:b.z,type,life:24});
        }
      }
    }else if(champ(b)){
      b.deaths++;
      b.respawn=s.mode==='siege'?Math.ceil((6+b.level*1.25)*(1-(b.reviveFast||0))):s.mode==='sandbox'?1.3:0;
      b.sprinting=false;b.danger=false;b.status='';
      b.jump=b.ward=b.volleyLeft=b.y=0;
      const winner=s.mode==='siege'&&a.hero?a:s.mode==='ffa'?s.units[a.team]:s.units[1-b.team];
      if(s.mode==='ffa'){
        this.checkSurvivors();
        if(!winner.dead)this.heal(winner,winner.maxHp*.17);
      }
      winner.kills++;
      if(s.mode==='duel')s.winner=winner.team;
      if(s.mode==='siege'){
        s.scores[winner.team]++;if(winner.reset)winner.cd=winner.cd.map(c=>c*.5)
      }
    }else if(b.neutral){
      b.respawn=26;
      if(champ(a)&&!a.dead){
        this.heal(a,Math.round(a.maxHp*.35));
        this.event('claim',a,b);
      }
    }else if(b.kind==='core'){
      s.winner=a.team;
    }else if(b.kind==='tower'){
      s.lost[b.team]++;
      for(const m of s.units){
        if(m.team!==b.team)continue;
        if(m.tier===b.tier+1)m.locked=false;
        if(m.kind==='minion'&&!m.dead){
          const max=Math.round((m.ranged?186:252)*(1+.19*s.lost[b.team]));
          m.hp+=max-m.maxHp;m.maxHp=max;m.buff=s.lost[b.team];
          m.damage=(m.ranged?23:18)*(1+.17*m.buff);
        }
      }
    }
    this.event('death',a,b,{skill});
  }
  checkSurvivors(){
    const alive=this.state.units.filter(u=>champ(u)&&!u.dead);
    if(alive.length===1)this.state.winner=alive[0].team;
  }
  disconnect(team){
    const s=this.state,u=s.units[team];
    if(!u||u.disconnected||s.winner!==null)return;
    u.disconnected=true;
    if(u.bag){
      u.hp=0;u.dead=true;u.respawn=0
      if(!s.units.some(t=>t.hero&&t.team===u.team&&!t.disconnected))s.winner=1-u.team
      return
    }
    if(u.dead)return;
    u.dead=true;u.hp=0;u.respawn=0;u.status='';
    s.shots=s.shots.filter(p=>p.team!==team);
    s.zones=s.zones.filter(z=>z.team!==team);
    if(s.mode==='hub')return;

    if(s.mode==='coop'){if(!s.units.some(v=>champ(v)&&!v.dead))s.winner=-1;return}
    if(s.mode==='ffa')this.checkSurvivors();
    else s.winner=0;
  }
  respawn(u){
    this.clearHero(u);
    if(this.state.mode==='siege'){u.x=u.homeX;u.z=u.homeZ;u.invincible=2;this.event('spawn',u);return}
    if(this.state.mode==='sandbox'){
      u.x=u.homeX;u.z=u.homeZ;
    }else{
      const s=side(u.team);
      const front=this.state.units.find(t=>structure(t)&&t.team===u.team&&!t.dead);
      const foe=this.state.units[1-u.team];
      const safe=front?front.z*s:37;
      const enemyTower=this.state.units.find(t=>t.kind==='tower'&&t.team!==u.team&&!t.dead);
      const forwardLimit=enemyTower?enemyTower.z*s+enemyTower.range+2.6:-22;
      u.x=foe.x>0?-3:3;
      u.z=s*clamp(foe.z*s+10,forwardLimit,safe+1);
      u.yaw=Math.atan2(foe.x-u.x,foe.z-u.z);
      u.invincible=1.4;
    }
    this.event('spawn',u);
  }
  slow(u,amount,time){
    if(structure(u))return;
    u.slow=Math.max(u.slow,time);
    u.slowBy=Math.max(u.slowBy||0,amount);
  }
  launch(u,height=.7){
    if(structure(u)||u.boss)return;
    u.jump=0;
    u.air=u.airMax=height;
    u.stun=Math.max(u.stun,height);
  }
  plague(a,b,count){
    if(structure(b)||b.dead)return;
    if(!b.plague||b.plagueSrc!==a.id){b.plagueTick=.5;b.plagueStacks=0}
    b.plagueStacks=Math.min(a.carrier?10:5,(b.plagueStacks||0)+count);
    b.plague=4;b.plagueSrc=a.id;
  }
  anger(u,n){
    if(u.dead||u.broc||u.shrink||u.rage>=100)return
    const t=this.state.time
    if(t-u.rageWindow>=1){u.rageWindow=t;u.rageEarned=0}
    const gain=Math.min(22-u.rageEarned,n)
    u.rageEarned+=gain
    u.rage=Math.min(100,u.rage+gain)
    u.coolOff=t+(u.rage>=100?10:8)
  }
  unbroc(u){
    Object.assign(u,{broc:0,wind:null,florets:0,brocShield:0,shrink:.85,r:1.99,range:30,march:0,mower:0,finish:0,y:0,ammo:8})
    u.cd=[0,0,0,25]
    this.event('burst',u,u,{skill:'shrink',r:2})
  }
  shed(u){
    u.florets--
    this.event('burst',u,u,{skill:'shed',r:1})
    if(!u.florets)this.unbroc(u)
  }
  brocStrike(u,skill,r,damage,cone=false,launch=0){
    this.burst(u,u,r,skill)
    for(const v of this.state.units){
      const d=dist(u,v)
      if(!hittable(u,v)||d>r+v.r)continue
      if(cone&&dotAlong(v.x-u.x,v.z-u.z,Math.sin(u.yaw),Math.cos(u.yaw))<d*.34-v.r)continue
      this.hit(u,v,damage,skill)
      if(!v.dead&&!structure(v)){
        if(launch)this.launch(v,launch)
        else if(skill==='quake'&&!v.boss){v.x+=(u.x-v.x)*.38;v.z+=(u.z-v.z)*.38}
      }
    }
  }
  resolveCut(u,w){
    const {skill,dx,dz}=w
    const s=this.state
    if(skill==='claw'){
      this.brocStrike(u,skill,7,u.combo===3?320:215,true,u.combo===3?.38:0);return
    }
    const hit=[]
    this.burst(u,u,skill==='jar'?8:skill==='hop'?4.8:4,skill)
    for(const t of s.units){
      if(!hittable(u,t))continue
      const x=t.x-u.x,z=t.z-u.z,d=Math.hypot(x,z),along=x*dx+z*dz
      if(skill==='buckshot'){
        if(along< -t.r||along>19+t.r||Math.abs(x*dz-z*dx)>1.65+t.r)continue
        this.hit(u,t,245,skill);if(!structure(t)&&!t.dead)this.launch(t,.48)
      }else if(skill==='jar'){
        if(d>8+t.r||structure(t))continue
        this.hit(u,t,155,skill)
        if(!t.boss&&!t.dead){const k=Math.min(1,2.15/Math.max(.01,d));t.x=u.x+x*k;t.z=u.z+z*k;this.launch(t,.28)}
      }else if(skill==='hop'){
        if(d<=4.8+t.r)this.hit(u,t,180,skill)
      }else{
        const side=Math.abs(x*dz-z*dx),centre=Math.hypot(along-3,side)
        const area=u.combo===1?along>=-t.r&&along<=6.3+t.r&&side<=1.07+t.r:
          u.combo===2?d<=5.1+t.r&&along>=-d*.13-t.r:centre<=3.55+t.r
        if(!area||t.y>u.y+2.2)continue
        const edge=u.combo===1?along>=4.35:u.combo===2?d>=3.38:centre<=1.85
        this.hit(u,t,w.damage+45+(edge?[0,61,70,103][u.combo]:0),'brine');hit.push(t.id)
        if(edge&&!t.dead&&!structure(t)){
          if(u.combo===3&&!t.boss)this.launch(t,.58)
          else this.slow(t,.26,.45)
          this.event('burst',u,t,{skill:'sweet',r:u.combo===3?2.4:1.25})
        }
      }
    }
    if(skill==='blade')this.shot(u,'brine',dx,dz,54,30,u.combo===3?.92:.57,w.damage,{hit,pierce:u.combo===3,blade:true,combo:u.combo})
  }
  broccoli(u,dt){
    if(u.spin){
      const step=Math.min(dt,u.spin)*7/.48
      if(!u.root&&!u.stun){u.x+=u.spinX*step;u.z+=u.spinZ*step}
      dec(u,'spin',dt)
    }
    if(u.wind&&(u.wind.delay-=dt)<=1e-6){
      const w=u.wind;u.wind=null
      if(!u.stun&&!u.sleep)this.resolveCut(u,w)
    }
    if(u.shrink){dec(u,'shrink',dt);u.r=.67+1.32*u.shrink/.85}
    if(!u.broc){
      if(u.rage&&this.state.time>=u.coolOff)u.rage=Math.max(0,u.rage-4*dt)
      return
    }
    if(u.finish){
      const f=dec(u,'finish',dt)/.65
      u.y=17*f*(1-f);u.x+=Math.sin(u.yaw)*dt*8;u.z+=Math.cos(u.yaw)*dt*8
      if(!f){this.brocStrike(u,'finish',9,260+65*u.florets,false,.5);this.unbroc(u)}
      return
    }
    const prev=u.broc
    if(!dec(u,'broc',dt)){this.unbroc(u);return}
    if(u.broc>16)u.r=.67+1.32*(17.55-u.broc)/1.55
    if(prev>16&&u.broc<=16){u.r=1.99;this.brocStrike(u,'broc',7,180,false,.42)}
    for(const key of ['march','mower'])if(u[key]){
      const march=key==='march',step=march?.6:.24
      const before=u[key],now=dec(u,key,dt)
      if(Math.floor((before+.52*step+1e-6)/step)>Math.floor((now+.52*step+1e-6)/step))
        this.brocStrike(u,march?'quake':'mower',march?7.5:7,march?100:135,!march,march&&now<step?.42:0)
    }
  }
  status(u,dt){
    if(u.burn>0){
      const src=this.get(u.burnSrc)
      if((u.scorchTick-=dt)<1e-6&&src){u.scorchTick+=.5;this.hit(src,u,Math.round(u.burn*2)%2?12:13,'scorch')}
      if(dec(u,'burn',dt)<1e-6)u.burn=0
      if(u.dead)return
    }
    if(u.plague>0&&(u.plagueTick-=dt)<=1e-6){
      u.plagueTick+=.5;
      this.hit(this.get(u.plagueSrc),u,(this.get(u.plagueSrc)?.carrier?9:6)*u.plagueStacks,'plague');
    }
    if(u.curse>0&&(u.curseTick-=dt)<=1e-6&&!u.dead){
      u.curseTick+=1;
      const caster=this.get(u.curseSrc);
      if(caster&&!caster.disconnected)this.hit(caster,u,Math.min(118,34+u.maxHp*.018),'curse');
    }
    if(u.sleep>0&&u.sleep<=dt&&!u.dead){
      u.sleep=0;
      const a=this.get(u.sleepSrc);
      if(u.sleepDamage>180&&!a.dead)a.calmStacks=2;
      this.burst(a,u,2,'bigsleep');this.hit(a,u,u.sleepDamage||215,'bigsleep');
    }
    if(u.dead)return;
    for(const k of timers)if(u[k]>0)dec(u,k,dt);
    if(u.cheeseBy){
      for(const id in u.cheeseBy)if((u.cheeseBy[id].time-=dt)<1e-6)delete u.cheeseBy[id]
      if(!Object.keys(u.cheeseBy).length)u.cheeseBy=null
    }
    if(!u.slow)u.slowBy=0;
    if(!u.brine)u.brineStacks=0;
    if(!u.plague)u.plagueStacks=0;
    if(u.push){u.x+=u.pushX*dt;u.z+=u.pushZ*dt}
    u.y=u.air?Math.sin(Math.PI*u.air/u.airMax)*1.6:0;
    u.status=u.buried?'Buried':u.sleep?'Asleep':u.air?'Airborne':u.stun?'Stunned':u.fear?'Terrified':u.root?'Rooted':u.curse?'Cursed':u.glider?'SPACEGLIDER':u.reload?'Plucking':u.fury?'Furious':u.shards?'Shards':u.ward?'Shielded':u.slow?'Slowed':u.invincible?'Immune':u.haste?'Haste':u.volleyLeft?'Bloom':'';
  }
  shot(u,type,dx,dz,speed,range,r,damage,extra={}){
    const y=u.kind==='tower'?4.9:u.kind==='minion'?.83:(u.duck?.9:1.35)+u.y;
    const p={id:++this.uid,src:u.id,type,team:u.team,x:u.x,z:u.z,y,dx,dz,r,speed,left:range,damage,...extra};
    p.slope=champ(u)&&type!=='swarm'?u.slope:0;
    this.state.shots.push(p);
    return p;
  }
  zone(u,type,x,z,r,dx,dz,len,life){
    const zone={id:++this.uid,src:u.id,type,team:u.team,x,z,r,dx,dz,len,life,max:life,tick:0};
    this.state.zones.push(zone);
    return zone;
  }
  // A ghost belongs to the caster, never takes a player slot or counts as a survivor.
  stepGhost(u,dt){
    const pos={x:u.ghostX,z:u.ghostZ};
    let target=null,nearest=18;
    for(const t of this.state.units){
      if(!hittable(u,t)||dist(t,u)>22)continue;
      const score=dist(pos,t)+(structure(t)?3:0);
      if(score<nearest){nearest=score;target=t}
    }
    const goal=target||{x:u.x+Math.cos(u.yaw)*2.7,z:u.z-Math.sin(u.yaw)*2.7};
    const [dx,dz]=norm(goal.x-pos.x,goal.z-pos.z);
    const d=dist(pos,goal),step=clamp(d-(target?5:0),0,dt*13);
    u.ghostX+=dx*step;u.ghostZ+=dz*step;
    u.ghostYaw=target?Math.atan2(dx,dz):u.yaw;
    if(dec(u,'ghostCd',dt)<=0&&target&&d<14){
      u.ghostCd=.78;
      const p=this.shot(u,'soul',dx,dz,29,30,.33,66,{target:target.id});
      p.x=u.ghostX;p.z=u.ghostZ;p.y=1.55;p.slope=0;
    }
  }
  attack(u,fx,fz){
    const k=KITS[u.hero];
    if(u.broc){
      if(u.broc>16||u.finish||u.mower||u.march)return
      u.combo=u.combo%3+1;u.attackCd=.62;u.busy=.37;u.invincible=0
      this.event('attack',u,u,{skill:'claw',combo:u.combo})
      u.wind={skill:'claw',delay:.32};u.castDelay=.32
      return
    }
    if(u.reload)return;
    u.busy=.24;
    u.invincible=0;
    const rapid=(u.nic?2:u.withdrawal?.75:u.nicotine?1.35:1)+(u.mog?.65:0)+(u.rage>=75?.10:u.rage>=50?.05:0)+(u.glider?1.15:0)+(u.fury?.4:0);
    u.attackCd=(u.glider?1/(u.fury?20:15):u.human?.46:k.period/rapid)/(1+.2*u.perks[2])-1e-8;
    if(u.hero==='kaiser'){
      u.combo=this.state.time<u.chainUntil?u.combo%3+1:1
      u.chainUntil=this.state.time+1.46
      u.attackCd=u.swingTime=[0,.44,.42,.70][u.combo]/rapid/(1+.2*u.perks[2])
      u.blow=u.swingTime*(u.combo===3?.60:.45);u.castDelay=u.blow
      this.event('attack',u,u,{skill:'attack',combo:u.combo});return
    }
    if(u.hero==='pickle'){
      u.combo=this.state.time<u.chainUntil?u.combo%3+1:1;u.chainUntil=this.state.time+1.65
      u.attackCd=u.swingTime=([0,.48,.54,.76][u.combo])/rapid/(1+.2*u.perks[2])
      u.wind={skill:'blade',delay:u.swingTime*(u.combo===3?.5:.4),dx:fx,dz:fz,damage:[0,108,120,165][u.combo]}
      u.castDelay=u.wind.delay
      this.event('attack',u,u,{skill:'blade',combo:u.combo});return
    }
    if(u.hero==='rat'){u.combo=(u.combo||0)%3+1;u.swingTime=u.attackCd}
    this.event('attack',u,u,{skill:'attack',combo:u.hero==='rat'?u.combo:undefined,heavy:u.hero==='burger'&&u.scroll===5,rapid:!!u.glider});
    let refund=false
    if(k.range>8){
      const dx=fx,dz=fz;
      if(u.hero==='burger'){
        u.scroll=(u.scroll+1)%6;
        const big=u.scroll===0;
        this.shot(u,'sauce',dx,dz,u.glider?74:60,u.glider?24:k.range,big?.61:.33,k.damage+(big?55:0),u.glider?{big,hit:[],pierce:true}:{big});
      }else{
        const big=!u.human&&++u.calmStacks>=3;
        if(big)u.calmStacks=0;
        this.shot(u,u.human?'ink':'calm',dx,dz,54,u.human?14:k.range,big?.88:.45,u.human?48:k.damage+(big?87:0),{big,page:true,...(big?{hit:[]}: {})});
      }
    }else{
      for(const t of this.state.units){
        if(!hittable(u,t))continue;
        const d=dist(u,t);
        if(d>k.range+t.r)continue;
        if(dotAlong(t.x-u.x,t.z-u.z,fx,fz)<.42*d-t.r)continue;
        const marks=u.hero==='rat'?t.cheeseBy?.[u.id]?.count||0:0
        if(marks)delete t.cheeseBy[u.id]
        this.hit(u,t,(u.nicotine||u.nic?92:k.damage)+(u.nicotine||u.nic?[0,60,155,385]:[0,45,125,300])[marks],'attack',false,marks);
        if(marks===3)refund=true
        if(u.hero==='rat')this.plague(u,t,u.nicotine||u.nic?2:1);
      }
    }
    // One refund per swing even when the bite cleaves several marked targets.
    if(refund&&u.restock){
      u.restock=Math.max(0,u.restock-1.5)
      if(!u.restock)u.whips=3
      if(!u.whips||!u.restock)u.cd[0]=u.restock
    }
  }
  cast(u,slot,i,fx,fz){
    const s=this.state,k=KITS[u.hero],a=(u.broc?BROC_SKILLS:u.human?ON_FOOT:k.skills)[slot];
    if(u.bag&&slot===3&&u.level<6)return
    if(u.hero==='pickle'&&(u.broc>16||u.shrink||u.finish||u.mower||u.march||(!u.broc&&slot===3&&u.rage<100)))return;
    if(a.id==='curse'&&(u.ascend||u.mog))return;
    if(a.id==='siphon'&&!u.drain&&u.souls<30){u.needSoul=1;return}
    if(u.hero==='rat'&&(u.drag||u.channel||u.dig||u.plunge||u.nic&&slot>=2||slot>=2&&(u.jump||u.air||u.evade||u.vault)))return
    if(u.cd[slot]>0||(u.human&&slot===3&&u.bookCharge<100))return;
    u.cd[slot]=s.mode==='sandbox'?0:a.cd*(u.bigR&&slot===3?.55:1)/(1+.2*u.perks[3]);
    if(u.nic&&s.mode!=='sandbox'&&slot<2)u.cd[slot]=slot?3:2
    u.invincible=0;
    u.castDelay=s.mode==='sandbox'?0:u.hero==='rat'?.19:.43;
    u.busy=.21;
    if(u.mail&&!(u.mailAt>s.time)){u.mailAt=s.time+5;u.guard+=u.mail}
    const skill=a.id;
    const dx=fx,dz=fz;
    const distance=clamp(i.dist||9,1,a.range);
    this.event('cast',u,u,{skill,slot,dx,dz,r:a.range});
    switch(skill){
      case 'burgerball':
        for(const skew of [-.184,0,.184]){
          const angle=Math.atan2(dx,dz)+skew;
          this.shot(u,skill,Math.sin(angle),Math.cos(angle),39,a.range,.9,93);
        }
        break;
      case 'chud':
        for(let n=0;n<4;n++){
          const d=4*(n+1);
          this.zone(u,skill,u.x+d*dx,u.z+d*dz,3,dx,dz,0,.24+.13*n);
        }
        break;
      case 'moderator':
        u.fury=4;u.attackCd=0;
        for(const [delay,r] of [[.001,6],[.34,7.5],[.79,9]])this.zone(u,'ringGem',u.x,u.z,r,0,0,0,delay);
        break;
      case 'spaceglider':
        u.glider=7;u.attackCd=0;
        this.event('burst',u,u,{skill,r:4.2});break;
      case 'mace':
        u.castDelay=u.slam=.92;u.slamX=dx;u.slamZ=dz;
        u.leap=u.prime>0&&!u.root&&!u.vault
        u.prime=0;u.jump=0;u.chainUntil=0
        u.travel=u.leap?clamp((i.dist||9)-2,2.7,7):2
        u.reach=u.mog?6.25:2.5
        this.zone(u,skill,u.x+dx*(u.travel+u.reach),u.z+dz*(u.travel+u.reach),u.mog?7.6:u.leap?5.1:3.55,dx,dz,0,.552).empowered=u.leap;break;
      case 'shards':
        u.shield=u.mog?750:450;u.ward=5;u.counter=0
        for(const v of s.units)if(hittable(u,v)&&!structure(v)&&dist(u,v)<(u.mog?13:8)+v.r){
          this.hit(u,v,85,skill)
          if(!v.dead&&!v.boss&&!v.egg){v.push=.25;v.pushX=(u.x-v.x)*2.24;v.pushZ=(u.z-v.z)*2.24;this.slow(v,.42,1)}
        }
        this.burst(u,u,u.mog?13:8,'gate');break;
      case 'siphon':
        u.cd[slot]=0;u.drain=!u.drain;u.drainTick=.333;break;
      case 'curse':
        Object.assign(u,{ghost:21.25,ghostHero:'kaiser',ghostX:u.x+2*dz,ghostZ:u.z-2*dx,ghostYaw:u.yaw,ghostCd:.3,invincible:1,ascend:11.25,castDelay:1});break;
      case 'buckshot':case 'jar':case 'hop':{
        const period=[.70,.50,.48][slot]
        u.wind={skill,dx,dz,delay:[.385,.2,.216][slot]}
        u.attackCd=u.castDelay=period
        if(skill==='hop'){u.spin=.48;u.spinX=dx;u.spinZ=dz}
        break
      }
      case 'napfield':{
        const mine=skill==='jar';
        const old=s.zones.filter(z=>z.src===u.id&&z.type===skill);
        if(old.length>=(mine?2:3))s.zones.splice(s.zones.indexOf(old[0]),1);
        const d=distance;
        const x=clamp(u.x+dx*d,-this.bounds.x,this.bounds.x),z=clamp(u.z+dz*d,-this.bounds.z,this.bounds.z);
        const zone=this.zone(u,skill,x,z,mine?2.28:4.5,dx,dz,0,mine?16:3);
        if(mine)zone.tick=.43;
        else this.destroy(u,zone,zone.r,skill);
        break;
      }

      case 'broc':
        Object.assign(u,{rage:0,broc:17.55,brocShield:650,chips:0,florets:6,combo:0,wind:null,spin:0,chainUntil:0,range:7,attackCd:0,boostShots:0,reload:0,cd:[0,0,0,0]})
        break
      case 'quake':u.march=2.4;break
      case 'mower':u.mower=.72;break
      case 'five':
        u.attackCd=.55;u.castDelay=.55
        this.shot(u,'five',dx,dz,42,30,1.1,340,{big:true})
        this.shed(u);break
      case 'finish':u.finish=.65;u.jump=0;break
      case 'whip':{
        if(s.mode!=='sandbox'){
          u.restock=u.cd[0]
          u.cd[0]=--u.whips ? .24 : u.restock
        }
        for(const t of s.units){
          if(!hittable(u,t))continue;
          const d=dist(t,u);
          if(d>a.range+t.r||dotAlong(t.x-u.x,t.z-u.z,fx,fz)<.22*d-t.r)continue;
          const empowered=t.baited&&t.baitSrc===u.id,tip=d>3.65||empowered;
          this.hit(u,t,(empowered?90:tip?70:55)+(u.nicotine||u.nic?15:0),skill);
          if(!structure(t)&&!t.dead){
            t.cheeseBy??={}
            t.cheeseBy[u.id]={count:Math.min(3,1+(t.cheeseBy[u.id]?.count||0)),time:4}
          }
          if((u.nicotine||u.nic)&&!structure(t)&&!t.dead){
            t.burn=3;t.burnSrc=u.id;t.scorchTick=.5;this.slow(t,.3,1.2)
            this.event('brand',u,t)
          }
          if(tip){if(!u.nicotine&&!u.nic)this.slow(t,.45,1.23);u.attackCd=0}
          this.plague(u,t,tip?2:1);
          
        }
        for(let n=-3;n<=3;n++){
          const angle=u.yaw+n*.39;
          this.destroy(u,{x:u.x+Math.sin(angle)*4,z:u.z+Math.cos(angle)*4},2.5,skill);
        }
        break;
      }
      case 'bait':
        u.plunge=.45;u.ex=fx;u.ez=fz;u.invincible=u.castDelay=2.45;u.jump=u.y=0;break
      case 'dive':
        u.drag=u.castDelay=1.8;u.sprinting=u.duck=false
        u.batch=1;u.window=.19;u.igniteAt=1.32
        u.misfire=u.exhale=0;u.nicotine=0;break
      case 'swarm':
        u.channel=u.castDelay=2;u.sprinting=u.duck=false
        // Rush suspends C without altering the pack or meter.
        u.litCount=u.nicotine=u.exhale=u.misfire=0;u.shortRush=false;break
      case 'chill':
        this.shot(u,'bober',dx,dz,26,22,.76,210,{age:0,y:0,phase:'out',hit:[],slope:0})
        break
      case 'drift':{
        u.leaves=3;u.paws=2.5;this.zone(u,'leaves',u.x,u.z,5,0,0,0,3)
        let refund=false
        for(const t of s.units)if(hittable(u,t)&&!structure(t)&&dist(u,t)<=5+t.r){
          const [x,z]=norm(t.x-u.x,t.z-u.z)
          this.hit(u,t,140,skill)
          if(!t.boss){t.push=.26;t.pushX=12*x;t.pushZ=12*z}
          if(champ(t))refund=true
        }
        if(refund)u.cd[0]=Math.max(0,u.cd[0]-2)
        this.event('burst',u,u,{skill,r:5});break
      }
      case 'bigsleep':{
        const pet=s.shots.find(p=>p.src===u.id&&p.type==='bober'&&!p.riding)
        for(let j=0;j<3;j++){
          const q=this.zone(u,'eagle',clamp(u.x+dx*distance,-this.bounds.x,this.bounds.x),clamp(u.z+dz*distance,-this.bounds.z,this.bounds.z),3.7+j*1.12,dx,dz,0,.46+j*.42)
          q.beat=j
          if(pet&&j===2){q.bonus=true;Object.assign(pet,{riding:true,dropX:q.x,dropZ:q.z,dive:q.life,dx,dz})}
        }break
      }
      case 'flick':this.shot(u,skill,dx,dz,54,18,.72,105,{pierce:true,hit:[],page:true});break
      case 'stamp':
        u.slamLeft=24
        for(const t of s.units)if(hittable(u,t)&&!structure(t)&&dist(u,t)<5.4+t.r){this.hit(u,t,90,skill);this.launch(t,.5)}
        this.event('burst',u,u,{skill,r:5.4});break
      case 'coffee':this.heal(u,90);u.snack=2;break
      case 'returnCat':
        u.kaspHP=u.hp;u.kaspMax=u.maxHp;u.human=false;u.bookCharge=0;u.maxHp=u.catMax;u.hp=Math.ceil(u.maxHp*.5);u.turnPage=.92;u.invincible=.85
        u.jump=.72;u.jumpCd=.9;u.cd=[0,0,0,s.mode==='sandbox'?0:Math.max(0,u.catReady-s.time)]
        this.event('burst',u,u,{skill,r:4});break
    }
  }
  stepHero(u,dt,input){
    const s=this.state;
    const i=readInput(input,u);
    const {fx,fz,dx,dz}=i;
    u.slope=i.slope;
    if(u.wind?.skill==='blade'||u.wind?.skill==='buckshot'){u.wind.dx=fx;u.wind.dz=fz}
    if(u.hero==='pickle')this.broccoli(u,dt)
    if(u.hero==='rat'){
      for(const k of heroTimers)if(u[k]>0)dec(u,k,dt)
      for(let slot=0;slot<4;slot++)u.cd[slot]=Math.max(0,u.cd[slot]-dt)
      if(u.restock&&dec(u,'restock',dt)<1e-6){
        u.whips=3;u.restock=u.cd[0]=0
      }
      if(u.lungs){
        if(u.cough){if(dec(u,'cough',dt)<1e-6){u.cough=0;u.breath=1}}
        else if(!u.sprinting||!(dx||dz)||!i.sprint||u.dig||u.drag||u.channel)u.breath=Math.min(1,u.breath+dt*.29)
        else if((u.breath-=dt*(1+.12*(u.lungs-1))/10)<=0){
          u.breath=0;u.cough=1;u.sprinting=false;this.event('cough',u)
        }
      }
      // The room host owns withdrawal. No combat-hit hooks or kill credit.
      if(s.mode!=='hub'&&s.winner===null&&!s.tide?.film&&(!u.bag||u.out)&&!u.nic&&!u.channel){
        u.composure=Math.max(0,u.composure-dt)
        if(u.composure<1e-6){
          if(!u.withdrawal){u.withdrawal=true;u.drainClock=0;this.event('withdraw',u)}
          u.drainClock+=dt
          if(u.drainClock>=1-1e-6){
            u.drainClock=0
            const loss=Math.min(Math.max(0,u.hp-u.maxHp*.15),u.maxHp*.015)
            if(loss>0){u.hp-=loss;this.event('craving',u,u,{amount:Math.round(loss)})}
          }
        }
      }
      if(u.crash)dec(u,'crash',dt)
      if(u.misfire)dec(u,'misfire',dt)
      if(u.nic&&dec(u,'nic',dt)<1e-6){u.nic=0;u.composure=Math.max(8,u.composure);u.crash=.74;u.nicotine=u.litCount=0;u.shortRush=false
        this.event('crash',u)}
      if(u.nicotine&&dec(u,'nicotine',dt)<1e-6){u.nicotine=0;this.event('stub',u)}
      if(u.exhale){
        const prev=u.exhale;dec(u,'exhale',dt)
        if(prev>.36&&u.exhale<=.36){
          this.event('burst',u,u,{skill:'dive',r:1.8})
        }
      }
      if(u.drag||u.channel){
        const stop=u.stun||u.sleep||u.air||u.fear
        if(u.drag){
          if(!stop&&!u.root){
            const walk=KITS.rat.speed*.67*(u.slow?1-u.slowBy:1)*(u.cough?.55:1)
            u.x+=dx*dt*walk;u.z+=dz*dt*walk;u.yaw=Math.atan2(fx,fz)
          }
          const elapsed=1.8-dec(u,'drag',dt)
          for(const beat of [.13,.63,u.igniteAt-.24,u.igniteAt-.105,u.igniteAt])if(elapsed>=beat&&elapsed-dt<beat)this.event('pulse',u)
          if(elapsed>=u.igniteAt-u.window&&elapsed-dt<u.igniteAt-u.window)this.event('cue',u)
          if(elapsed>.66&&elapsed<=.66+dt)this.event('strike',u)
          if(stop||i.cast===2||u.drag<1e-6){
            const timing=Number.isFinite(input?.litTime)?clamp(input.litTime,elapsed-.145,elapsed):elapsed
            const d=Math.abs(timing-u.igniteAt)
            u.drag=u.castDelay=0
            if(!stop&&i.cast===2&&d<=u.window+.00001){
              u.perfect=d<=u.window*.395+.00001;u.nicTotal=u.nicotine=u.perfect?7:6;u.exhale=1;u.composure=14;u.withdrawal=false;u.drainClock=0
              u.pack--;u.litCount=1
              if(!u.pack){u.lungs++;u.pack=20;u.breath=1;this.event('lung',u)}
              u.smoked=20-u.pack;u.meter=(u.smoked%5)*20
              this.heal(u,u.maxHp*(u.perfect?.08:.06))
              this.event('ignite',u,u,{perfect:u.perfect})
              if(u.smoked%5===0){
                u.shortRush=true;u.nic=5;u.whips=3;u.restock=u.cd[0]=u.cd[1]=0
                this.event('nicrush',u,u,{skill:'nicrush',r:5})
              }
            }else{
              u.misfire=.65;u.cd[2]=s.mode==='sandbox'?0:7;this.event('misfire',u)
            }
          }
        }else if(stop){
          u.channel=u.castDelay=0;u.cd[3]=s.mode==='sandbox'?0:12;this.event('misfire',u)
        }else if(dec(u,'channel',dt)<1e-6){
          u.channel=u.castDelay=0;u.nic=10;u.withdrawal=false;u.drainClock=0;u.composure=8;u.whips=3;u.restock=u.cd[0]=u.cd[1]=0
          this.heal(u,u.maxHp*.28)
          this.event('nicrush',u,u,{skill:'nicrush',r:8})
          this.destroy(u,u,6,'nicrush')
        }
        return
      }
      if(u.erupt)dec(u,'erupt',dt)
      if(u.plunge){
        const step=Math.min(dt,u.plunge)*4/.45
        u.x+=u.ex*step;u.z+=u.ez*step;u.yaw=Math.atan2(u.ex,u.ez)
        u.y=2.65*Math.sin(Math.PI*dec(u,'plunge',dt)/.45)
        if(u.plunge<1e-6){
          u.plunge=u.y=0
          const v=s.units.filter(t=>hittable(u,t)&&!structure(t)&&!t.boss&&!t.invincible&&!t.dig&&t.y<2&&dist(u,t)<1.5+t.r)
            .sort((a,b)=>Number(champ(b))-Number(champ(a))||dist(u,a)-dist(u,b))[0]
          if(v&&!u.nic){
            u.castDelay=u.invincible=0;u.erupt=.34
            this.burst(u,v,2,'bait');this.hit(u,v,u.nic?300:136,'bury')
            if(!v.dead){v.stun=Math.max(v.stun||0,1);v.buried=1;v.jump=v.y=v.air=v.push=0;v.baited=2;v.baitSrc=u.id}
          }else{u.hyper=u.nic?1:0;u.dig=u.invincible=u.castDelay=u.hyper?.2:2;u.path=0}
        }
        return
      }
      if(!u.dig)u.hyper=0
      if(u.dig){
        const speed=u.hyper?160:16.05,step=Math.min(dt,u.dig)*speed
        const moving=dx||dz,tx=moving?dx:u.ex,tz=moving?dz:u.ez
        if(u.hyper){
          const turn=Math.atan2(tx*u.ez-tz*u.ex,tx*u.ex+tz*u.ez)
          const a=Math.atan2(u.ex,u.ez)+clamp(turn,-dt*3,dt*3)
          u.ex=Math.sin(a);u.ez=Math.cos(a);u.yaw=a
        }
        const ox=u.x,oz=u.z
        u.x=clamp(u.x+(u.hyper?u.ex:dx)*step,-this.bounds.x,this.bounds.x)
        u.z=clamp(u.z+(u.hyper?u.ez:dz)*step,-this.bounds.z,this.bounds.z)
        u.sprinting=true
        // Sweep the full tunnel step so a target between ticks cannot be skipped.
        let contact=false
        if(u.hyper){
          const vx=u.x-ox,vz=u.z-oz,len=vx*vx+vz*vz
          let first=Infinity
          for(const t of s.units){
            if(!hittable(u,t)||structure(t)||t.invincible||t.dig||t.y>2)continue
            const x=t.x-ox,z=t.z-oz,d=x*x+z*z-(1.25+t.r)**2
            const dot=x*vx+z*vz,disc=dot*dot-len*d
            if(d<=0){first=0;break}
            if(dot>0&&disc>=0)first=Math.min(first,(dot-Math.sqrt(disc))/len)
          }
          if(first<=1){u.x=ox+vx*first;u.z=oz+vz*first;contact=true}
        }
        if(!contact&&i.cast===1&&!i.jump){
          u.hyper=u.dig=u.invincible=u.castDelay=0;u.erupt=.15
          return
        }
        if(contact||i.jump||dec(u,'dig',dt)<1e-6){
          if(contact||i.jump){u.jump=.72;u.jumpCd=.88}

          u.erupt=.45;u.dig=u.invincible=u.castDelay=0;this.burst(u,u,4.6,'bait')
          for(const t of s.units)if(hittable(u,t)&&!structure(t)&&dist(u,t)<=4.6+t.r){
            this.hit(u,t,u.hyper?300:i.jump?220:165,'bait');if(!t.dead&&(u.hyper||u.nicotine))this.plague(u,t,u.hyper?2:1);this.launch(t,u.hyper?1:i.jump?.88:.65);t.baited=2;t.baitSrc=u.id
          }
        }
        return
      }
    }
    const canAct=!(u.broc>16||u.finish||u.shrink||u.mower||u.march)&&!u.stun&&!u.sleep&&!u.fear;
    if(u.paws)dec(u,'paws',dt)
    if(u.snack)dec(u,'snack',dt)
    if(u.turnPage)dec(u,'turnPage',dt)
    if(u.leaves)dec(u,'leaves',dt)
    const plucking=u.reload>0;
    if(u.hero!=='rat')for(const k of heroTimers)if(u[k]>0)dec(u,k,dt);
    if(plucking&&!u.reload){u.ammo=u.maxAmmo;this.event('loaded',u,u,{skill:'brine'})}
    if(u.ghost)this.stepGhost(u,dt);
    if(u.hero!=='rat')for(let slot=0;slot<4;slot++)u.cd[slot]=Math.max(0,u.cd[slot]-dt);
    if(u.hero==='kaiser'){
      if(u.needSoul)dec(u,'needSoul',dt)
      if(u.mog)dec(u,'mog',dt)
      if(u.surge)dec(u,'surge',dt)
      if(u.prime)dec(u,'prime',dt)
      u.range=u.mog?8.5:4.2
      if(u.blow&&dec(u,'blow',dt)===0){
        const end=u.combo===3
        let landed=false
        for(const v of s.units){
          if(!hittable(u,v)||dist(u,v)>u.range+v.r)continue
          if((v.x-u.x)*fx+(v.z-u.z)*fz<dist(u,v)*(end?.42:.14)-v.r)continue
          this.hit(u,v,end?185:100,'attack')
          landed=true
          if(end&&!structure(v)&&!v.dead)this.launch(v,.4)
        }
        if(end){
          this.burst(u,{x:u.x+fx*(u.mog?6.25:2.5),z:u.z+fz*(u.mog?6.25:2.5)},u.mog?6:3,'mace')
          if(landed){
            u.prime=2.4;u.surge=2
            if(u.counter){
              this.burst(u,u,7,'gate')
              for(const v of s.units)if(hittable(u,v)&&!structure(v)&&dist(u,v)<7+v.r)this.hit(u,v,u.counter,'shards')
              u.counter=0
            }
          }
        }
      }
      if(u.ascend&&dec(u,'ascend',dt)===0){
        u.mog=11.1;u.invincible=1.1;u.castDelay=0;u.souls=100
        s.throne??={id:u.id,left:1.1}
        u.range=8.5
        this.burst(u,u,5,'soul')
      }
      if(u.drain){
        u.souls=Math.max(0,u.souls-12*dt)
        if((u.drainTick-=dt)<=1e-6){
          u.drainTick+=1/3
          for(const t of s.units)if(hittable(u,t)&&!structure(t)&&dist(u,t)<=(u.mog?11:7)+t.r){
            this.hit(u,t,u.surge?80:40,'siphon')
            this.slow(t,.32,.55)
            if(u.ward)u.shield=Math.min(u.mog?750:450,u.shield+18)
          }
        }
        if(u.souls<1e-6){u.drain=false;u.souls=0;u.cd[2]=6}
      }
    }
    if(!u.ward)u.shield=0;
    if(i.jump&&canAct&&!u.jumpCd&&!u.jump&&!u.air&&!u.root){
      u.jump=.72;u.jumpCd=.88;
      this.event('jump',u);
    }
    if(u.jump){
      const phase=dec(u,'jump',dt)/.72;
      u.y=8.8*phase*(1-phase);
      if(!u.jump)this.event('land',u);
    }
    u.duck=!!(i.duck&&!u.jump&&!u.air&&canAct);
    if(!u.hurt&&!u.withdrawal&&s.mode!=='sandbox'){
      const regen=(.003)+(u.hero==='crab'&&!u.human?.015:0);
      u.hp=Math.min(u.maxHp,u.hp+u.maxHp*regen*dt*(s.tide?.25:1));
    }
    if(s.tide){
      if(u.evadeCD)dec(u,'evadeCD',dt)
      if(input?.dodge&&canAct&&!u.evadeCD&&!u.slam&&!u.vault&&!u.root&&!u.jump&&!u.air&&u.ascend<=10.25&&u.mog<=10){
        u.evade=.35;u.evadeCD=2.1;u.invincible=Math.max(u.invincible,.28)
        u.eX=dx||dz?dx:-fx;u.eZ=dx||dz?dz:-fz
        this.event('jump',u)
      }
      if(u.evade){
        const f=u.evade/.35
        u.x+=u.eX*(13+16*f)*dt;u.z+=u.eZ*(13+16*f)*dt
        u.duck=true;dec(u,'evade',dt);return
      }
    }
    if(u.slam){
      if(Number.isInteger(i.cast)&&i.cast>0&&i.cast<4){u.buffered=i.cast;u.bufferTime=.23}
      const before=u.slam,after=dec(u,'slam',dt)
      const stride=u.travel*(clamp(before-.368,0,.30)-clamp(after-.368,0,.30))/.30
      if(!u.root){u.x+=stride*u.slamX;u.z+=stride*u.slamZ}
      if(u.leap)u.y=3.7*Math.sin(Math.PI*clamp((.92-after)/.552,0,1))
      u.yaw=Math.atan2(u.slamX,u.slamZ);return
    }
    if(u.ascend>10.25||u.mog>10)return
    if((canAct||u.mower||u.march)&&(fx||fz))u.yaw=Math.atan2(fx,fz);
    // Buffer a tap just before cooldown or the end of a short stun.
    if(Number.isInteger(i.cast)&&i.cast>=0&&i.cast<4){
      u.buffered=i.cast;u.bufferTime=u.hero==="kaiser"&&u.combo===3&&i.cast===0?.47:u.hero==='pickle'&&i.cast===3?.4:.23;
    }
    if(u.bufferTime>0&&dec(u,'bufferTime',dt)<=0)u.buffered=-1;
    if(canAct){
      if(u.human&&u.buffered===3&&u.bookCharge<100)u.buffered=-1;
      if(u.buffered!==-1&&!u.castDelay&&u.cd[u.buffered]<=0){
        this.cast(u,u.buffered,i,fx,fz);
        u.buffered=-1;if(u.channel||u.drag||u.plunge)return
      }else if(i.attack&&!(u.hero==='kaiser'&&u.castDelay)&&!u.attackCd&&!u.volleyLeft)this.attack(u,fx,fz);
    }
    if(!canAct)u.volleyLeft=0;
    if(u.volleyLeft&&(u.volleyTimer-=dt)<=0){
      const x=fx,z=fz;
      this.shot(u,'brine',x,z,50,17,.5,61,{big:--u.volleyLeft===0});
      u.volleyTimer+=.12;
    }
    u.sprinting=false;
    if(u.broc>16||u.shrink||u.finish||u.spin)return
    if((u.march||u.mower)&&!u.root&&!u.sleep&&!u.stun){
      const speed=u.mower?17:8;u.x+=fx*dt*speed;u.z+=fz*dt*speed;return
    }
    if(!u.root&&!u.sleep&&!u.stun){
      if(u.fear){
        const [x,z]=norm(u.x-u.fearX,u.z-u.fearZ);
        u.x+=x*dt*6;u.z+=z*dt*6;
        u.yaw=Math.atan2(x,z);
      }else if(dx||dz){
        u.sprinting=!!(!u.cough&&!u.duck&&i.sprint&&!u.glider&&!i.attack&&!u.busy);
        let v=(u.broc?9.3:KITS[u.hero].speed)*(u.sprinting?1.37:1)*(1+u.perks[5]*(u.sprinting?.15:.1));
        if(u.nic)v*=1.4;if(u.nicotine)v*=1.08;
        if(u.rush&&u.z*side(u.team)>55)v*=1+u.rush; if(u.mog)v*=1.28;
        if(u.human)v*=9/10.5;
        if(u.paws)v*=1.35;else if(u.snack)v*=1.2;
        if(u.duck)v*=.54;
        if(u.cough)v*=u.cough>.86?0:.55;
        if(u.fury)v*=1.13;
        if(u.glider)v*=1.55;
        if(u.haste)v*=1.25;
        if(u.slow)v*=1-u.slowBy;
        if((u.busy||i.attack)&&u.range>8&&!u.glider)v*=.82;
        u.x+=dx*v*dt;u.z+=dz*v*dt;
      }
    }
  }
  stepBober(p,dt){
    const s=this.state,u=this.get(p.src)
    if(!u||u.dead||u.disconnected||(p.age+=dt)>6)return false
    if(p.riding){
      p.dive-=dt
      const f=clamp(p.dive/.46,0,1)
      p.x=p.dropX-p.dx*f*5;p.z=p.dropZ-p.dz*f*5;p.y=1.03+f*8
      return p.dive>0
    }
    let finish=false
    if(p.phase==='orbit'){
      const angle=p.angle+Math.PI*2*Math.min(1,(p.orbit+=dt)/.83)
      p.dx=Math.cos(angle);p.dz=-Math.sin(angle)
      p.x=p.cx+p.radius*Math.sin(angle);p.z=p.cz+p.radius*Math.cos(angle)
      finish=p.orbit>=.83
    }else{
      if(p.phase==='back'){
        const d=dist(u,p)
        if(d<.68)return false
        ;[p.dx,p.dz]=norm(u.x-p.x,u.z-p.z)
        p.left=d
      }
      const step=Math.min(p.left,dt*(p.phase==='back'?31:26))
      p.x+=step*p.dx;p.z+=step*p.dz;p.left-=step
      finish=p.left<.001
      if(!p.enraged){
        const zone=s.zones.find(q=>q.src===u.id&&q.type==='napfield'&&dist(q,p)<=q.r)
        if(zone){
          Object.assign(p,{phase:'orbit',cx:zone.x,cz:zone.z,orbit:0,angle:Math.atan2(p.x-zone.x,p.z-zone.z),radius:2,enraged:true})
          finish=false
        }
      }
    }
    p.y=.11*Math.abs(Math.sin(21*p.age))
    for(const t of s.units){
      if(!hittable(u,t)||p.hit.includes(t.id)||dist(p,t)>t.r+(p.enraged?1.36:.76)||t.y>1.1)continue
      p.hit.push(t.id);this.hit(u,t,p.phase==='back'?90:210,'gnaw')
      if(!structure(t))(t.gnawed??={})[u.id]=s.time+4
      this.event('burst',u,t,{skill:'gnaw',r:1})
    }
    if(finish){
      if(p.phase==='back')return false
      p.phase='back';p.hit=[]
    }
    return true
  }
  stepShot(p,dt){
    if(p.type==='bober')return this.stepBober(p,dt)

    const s=this.state;
    const a=this.get(p.src)||{id:p.src,kind:'minion',team:p.team,yaw:Math.atan2(p.dx,p.dz)};
    const target=p.target?this.get(p.target):null;
    let step=Math.min(p.left,p.speed*dt);
    if(p.target){
      if(!hittable(a,target))return false;
      const d=dist(p,target);
      [p.dx,p.dz]=norm(target.x-p.x,target.z-p.z);
      step=Math.min(step,d);
      p.y+=((target.kind==='minion'?.6:1.3)+target.y-p.y)*step/Math.max(.001,d);
    }
    p.y+=p.slope*step;
    const ground=p.y<.04;
    if(ground){p.y=.04;p.left=0}
    p.x+=p.dx*step;p.z+=p.dz*step;p.left-=step;
    if(p.target){
      if(dist(p,target)<target.r+.26){
        this.hit(a,target,p.damage,p.type);
        return false;
      }
      return p.left>.001;
    }
    if(!['brine','calm','ink','sauce','minion'].includes(p.type)&&(!p.breakTime||s.time>=p.breakTime)){
      this.destroy(a,p,p.r+.45,p.type);p.breakTime=s.time+.046;
    }
    let impacted=false;
    for(const t of s.units){
      if(!hittable(a,t)||p.hit?.includes(t.id)||dist(t,p)>t.r+p.r)continue;
      if(p.type!=='swarm'&&(t.y>p.y+Math.min(p.r,.6)||p.y>t.y+bodyHeight(t)+Math.min(p.r,.6)))continue;
      if(p.type==='burgerball'){impacted=true;break}
      let damage=p.damage;
      if(p.type==='chill'){
        if(t.lastPage===p.volley&&t.pageSrc===a.id)damage*=.32
        else if(s.zones.some(q=>q.src===a.id&&q.type==='napfield'&&dist(q,t)<q.r+t.r))damage+=122
        t.lastPage=p.volley;t.pageSrc=a.id
      }
      if(p.type==='buckshot'){
        if(t.volley===p.volley&&t.volleySrc===a.id)damage*=.41;
        t.volley=p.volley;t.volleySrc=a.id;
      }
      if(p.type==='curse'){
        if(structure(t))continue;
        t.curse=6;t.curseTick=1;t.curseSrc=a.id;
        damage+=Math.min(150,t.maxHp*.034);
      }
      const gem=p.type==='sauce'&&t.gems?.[a.id]>s.time;
      // Lethal hits clear the mark map during death resolution. Consume it first.
      if(gem)delete t.gems[a.id];
      this.hit(a,t,damage,p.type,p.blade&&p.combo===3);
      if(gem){
        this.event('burst',a,t,{skill:'shatter',r:3.3});
        for(const foe of s.units){
          if(!hittable(a,foe)||structure(foe)||dist(foe,t)>3.3+foe.r)continue;
          this.hit(a,foe,foe===t?62:34,'shatter');
          this.slow(foe,.29,.68);
        }
      }
      switch(p.type){
        case 'sauce':if(p.big)this.slow(t,.24,.62);break;
        case 'five':this.slow(t,.4,1.5);p.direct=t.id;break
        case 'brine':p.direct=t.id;break
        case 'calm':if(p.big)this.slow(t,.25,.7);break;
        case 'flick':if(!structure(t)&&!t.boss)t.root=.84;break
        case 'chill':if(!structure(t)&&!a.dead)this.heal(a,29);break
        case 'bait':
          this.plague(a,t,2);
          this.slow(t,.34,1.5);
          if(!structure(t)){t.baited=3;t.baitSrc=a.id;a.haste=Math.max(1.6,a.haste)}
          break;
        case 'bigsleep':
          if((champ(t)||t.team===HORDE)&&!t.dead){t.sleep=t.boss?.65:1.6;t.sleepSrc=a.id;t.sleepDamage=247}
          break;
        case 'swarm':
          if(!structure(t)){
            t.fear=.92;t.fearX=a.x;t.fearZ=a.z;this.plague(a,t,2);
          }
          break;
      }
      if(p.pierce){
        if(!structure(t)&&p.hit.length<3){p.hit.push(t.id);p.damage*=.76;continue}
        impacted=true;break
      }
      if(p.hit&&(p.type==='calm'&&!structure(t)||p.type==='swarm'||!champ(t)&&!t.boss)){p.hit.push(t.id);continue}
      impacted=true;break;
    }
    if(!impacted&&p.left>.001)return true;
    if(p.type==='five'||(p.type==='brine'&&p.big)){
      const five=p.type==='five',r=five?4.8:2.65
      this.burst(a,p,r,p.type)
      for(const t of s.units)if(t.id!==p.direct&&hittable(a,t)&&dist(t,p)<=r+t.r){
        this.hit(a,t,five?190:78,p.type)
        if(five)this.slow(t,.4,1.5)
      }
    }
    if(p.type==='burgerball'){
      this.burst(a,p,3.05,p.type);
      for(const t of s.units)if(hittable(a,t)&&dist(p,t)<=3.05+t.r){
        this.hit(a,t,p.damage,p.type);
        this.slow(t,.36,1.35);
      }
    }else if(p.type==='curse'||p.type==='bigsleep'||p.type==='swarm'||p.type==='chill'||p.type==='bait')this.burst(a,p,p.r+.9,p.type);
    return false;
  }
  stepZone(z,dt){
    const s=this.state,a=this.get(z.src),skill=z.type;
    z.life=Math.max(0,z.life-dt);
    if(skill==='napfield'&&z.life<=1e-6)this.burst(a,z,z.r,skill)
    if(skill==='eagle'){
      if(z.life>1e-6)return true
      this.burst(a,z,z.r,skill)
      for(const t of s.units)if(hittable(a,t)&&dist(z,t)<=z.r+t.r){
        this.hit(a,t,z.beat===2?(z.bonus?360:240):120,skill,z.beat===2)
        if(z.beat===1&&!structure(t)&&!t.boss){t.x+=(z.x-t.x)*.58;t.z+=(z.z-t.z)*.58}
        if(!structure(t)){if(z.beat===2)this.launch(t,.55);else this.slow(t,.54,.65)}
      }
      return false
    }
    if(skill==='leaves'){
      if(!a.leaves||a.dead)return false
      z.x=a.x;z.z=a.z
    }
    if(skill==='ringGem'){
      if(!a||a.dead)return false;
      if(z.life>1e-6)return true;
      this.event('burst',a,a,{skill,r:z.r});
      for(const foe of s.units){
        if(!hittable(a,foe)||structure(foe)||dist(a,foe)>z.r+foe.r)continue;
        this.hit(a,foe,23,skill);
        if(!foe.dead)(foe.gems??={})[a.id]=s.time+2.6;
      }
      return false;
    }
    if(skill==='chud'||skill==='mace'){
      if(skill==='mace'){
        if(!a||a.dead)return false
        if(z.life<=1e-6){z.x=a.x+a.reach*z.dx;z.z=a.z+a.reach*z.dz}
      }
      if(z.life>1e-6)return true;
      const victims=s.units.filter(t=>hittable(a,t)&&dist(t,z)<=z.r+t.r);
      this.burst(a,z,z.r,skill);
      for(const t of victims){
        if(skill==='mace'){
          this.hit(a,t,(victims.length===1?420:280)+(z.empowered?180:0),skill);if(!structure(t)&&!t.dead)this.launch(t,.55);
          this.slow(t,.32,.82);
        }else{
          this.hit(a,t,137,skill);this.launch(t,.43);
        }
      }
      return false;
    }
    if(skill==='shards'){
      if(a.dead)return false;
      z.x=a.x;z.z=a.z;z.dx=Math.sin(a.yaw);z.dz=Math.cos(a.yaw);
    }
    z.tick-=dt;
    if(z.tick<=1e-6&&z.life>1e-6){
      z.tick=skill==='jar'?.05:skill==='shards'?.42:.5;
      if(skill==='shards')this.destroy(a,z,z.r,skill);
      for(const t of s.units){
        if(!hittable(a,t)||lineDist(t,z)>t.r+z.r)continue;
        if(t.jump&&t.y>.65&&skill==='jar')continue;
        switch(skill){
          case 'jar':
            if(!champ(t)&&t.team!==HORDE)continue;
            this.burst(a,z,3,skill);
            if(!a.dead){
              a.ammo=Math.min(a.maxAmmo,a.ammo+3);
              if(a.reload){a.reload=0;this.event('loaded',a,a,{skill:'brine'})}
            }
            for(const m of s.units)if(hittable(a,m)&&dist(m,z)<=m.r+3){
              this.hit(a,m,175,skill);
              if(!structure(m))m.root=1.4;
            }
            return false;
          case 'shards':this.hit(a,t,34,skill);this.slow(t,.18,.5);break;
          case 'leaves':this.hit(a,t,38,skill);break
          case 'napfield':
            if(!structure(t)&&!t.boss){t.x+=(z.x-t.x)*.29;t.z+=(z.z-t.z)*.29}
            this.slow(t,.35,.65);this.hit(a,t,55,skill);break;
        }
      }
    }
    return z.life>1e-6;
  }
  // Co-op waves scale by connected party size. A larger party sees more
  // simultaneous threats as well as a tougher boss.
  spawnCrab(x,z,index,count,elite=false){
    const s=this.state,L=s.level;
    const ranged=!elite&&(index+s.wave)%4===0;
    const size=elite?1.88:ranged?1.06:1.23;
    const hp=(117+L*14+s.wave*24)*(elite?2.25:ranged?.8:1)*Math.pow(count,.32);
    const m=this.unit('minion',HORDE,clamp(x,-33,33),clamp(z,-35,35),Math.round(hp),.55*size);
    Object.assign(m,{ranged,elite,size,speed:(elite?5:6.25)+L*.13,range:elite?2.45:ranged?11:1.62,
      damage:(20+2.05*L+2*s.wave)*(elite?1.95:ranged?1.08:1),attackCd:.9+index*.04});
  }
  reviveHero(u){
    this.clearHero(u);
    u.revive=0;u.hp=Math.round(u.maxHp*.52);u.invincible=2;
    this.event('spawn',u);
  }
  stepMonster(m,dt){
    const s=this.state;
    const t=s.units.reduce((best,u)=>!champ(u)||u.dead?best:!best||dist(u,m)<dist(best,m)?u:best,null);
    if(!t)return;
    const lead=s.tide&&m.ranged?.29:0
    const d=dist(m,t),[dx,dz]=norm(t.x-m.x+(t.vx||0)*lead,t.z-m.z+(t.vz||0)*lead);
    m.yaw=Math.atan2(dx,dz);
    dec(m,'attackCd',dt);
    if(m.stun||m.sleep)return;
    if(d>m.range+t.r||m.fear&&!m.boss){
      if(!m.root||m.boss){
        const speed=m.speed*(m.slow?1-m.slowBy:1)*(m.fear&&!m.boss?-1:1);
        const flank=s.tide&&d>4&&d<13?m.flank*.51:0
        m.x+=(dx-dz*flank)*speed*dt;m.z+=(dz+dx*flank)*speed*dt;
      }
    }else if(!m.attackCd&&!t.invincible){
      m.attackCd=m.boss?1.37:m.ranged?1.65:1.12;
      this.event('attack',m,t,{x:m.x,z:m.z,dx,dz,skill:'minion'});
      if(m.ranged)this.shot(m,'minion',dx,dz,18,22,.27,m.damage);
      else if(t.y<1.5||m.boss)this.hit(m,t,m.damage,'minion');
    }
  }
  stepTower(u,dt){
    dec(u,'attackCd',dt);
    const ready=t=>hittable(u,t)&&!structure(t)&&dist(u,t)<=u.range;
    let target=this.get(u.target);
    if(!ready(target)){
      u.streak=0;
      let best=Infinity;
      for(const t of this.state.units)if(ready(t)){
        const score=dist(u,t)+(champ(t)?15:0);
        if(score<best){best=score;target=t}
      }
      if(best===Infinity){u.target=0;return}
      u.target=target.id;
      u.attackCd=Math.max(.41,u.attackCd);
    }
    if(u.attackCd>0)return;
    u.attackCd=.85;
    const [dx,dz]=norm(target.x-u.x,target.z-u.z);
    const damage=champ(target)?151+Math.min(u.streak++*31,105):105;
    this.event('attack',u,target,{x:u.x,z:u.z,dx,dz,skill:'tower'});
    this.shot(u,'tower',dx,dz,30,42,.33,damage,{target:target.id});
  }
  stepMinion(m,dt){
    dec(m,'attackCd',dt);
    if(m.stun||m.sleep)return;
    if(m.fear){
      const [dx,dz]=norm(m.x-m.fearX,m.z-m.fearZ);
      m.x+=dx*dt*5;m.z+=dz*dt*5;m.yaw=Math.atan2(dx,dz);
      return;
    }
    let best=Infinity,target=null;
    for(const t of this.state.units){
      if(!hittable(m,t))continue;
      const d=dist(m,t)-t.r;
      if(!structure(t)&&d>9.5)continue;
      const score=d-(t.id===m.target?1.35:0)+(champ(t)?1.6:0);
      if(score<best){best=score;target=t}
    }
    if(!target)return;
    m.target=target.id;
    const d=dist(m,target);
    const inRange=d<=m.range+target.r;
    const [dx,dz]=d>10&&structure(target)?norm(m.lane-m.x,target.z-m.z):norm(target.x-m.x,target.z-m.z);
    m.yaw=Math.atan2(dx,dz);
    if(!inRange&&!m.root){
      const v=6.1*(m.slow?1-m.slowBy:1);
      m.x+=dx*v*dt;m.z+=dz*v*dt;
    }else if(inRange&&!m.attackCd){
      m.attackCd=m.ranged?1.02:.79;
      this.event('attack',m,target,{x:m.x,z:m.z,dx,dz,skill:'minion'});
      if(m.ranged)this.shot(m,'minion',dx,dz,21,30,.2,m.damage,{target:target.id});
      else this.hit(m,target,m.damage,'minion');
    }
  }
  // Give movement a gentle slide around allied structures, so minion waves can
  // pass towers and players can run straight back to the fight after a kill.
  collide(dt){
    const units=this.state.units;
    for(let i=0;i<units.length;i++){
      const a=units[i];
      if(a.dead||structure(a))continue;
      for(let j=0;j<units.length;j++){
        const b=units[j];
        if(a.escape||b.escape||a.plunge||b.plunge||a.dig||b.dig||b.dead||(j<=i&&!structure(b)))continue;
        if((a.y>1.1&&b.kind==='minion')||(b.y>1.1&&a.kind==='minion'))continue;
        const gap=a.r+b.r;
        const x=a.x-b.x,z=a.z-b.z;
        if(Math.abs(x)>gap||Math.abs(z)>gap)continue;
        const d=Math.hypot(x,z);
        if(d>=gap)continue;
        let dx=d?x/d:1,dz=d?z/d:0;
        if(a.titan||b.titan){
          const mobile=a.titan?b:a,sign=a.titan?-1:1
          mobile.x+=sign*dx*(gap-d);mobile.z+=sign*dz*(gap-d)
        }else if(structure(b)){
          if(a.team===b.team&&Math.abs(dx)<.68)dx+=dx<0?-.48:.48;
          a.x+=dx*(gap-d);a.z+=dz*(gap-d);
        }else{
          const overlap=(gap-d)*Math.min(1,dt*(champ(a)&&champ(b)?33:18));
          const part=champ(a)&&!champ(b)?.08:.5;
          if(!a.root){a.x+=dx*overlap*part;a.z+=dz*overlap*part}
          if(!b.root){b.x-=dx*overlap*(1-part);b.z-=dz*overlap*(1-part)}
        }
      }
      a.x=clamp(a.x,-this.bounds.x,this.bounds.x);
      a.z=clamp(a.z,-this.bounds.z,this.bounds.z);
    }
  }
  // Bots only issue the same commands available to a human. Difficulty changes
  // aim, reaction times, positioning and choices, never health or damage.
  bot(u){
    const s=this.state,time=s.time,ai=this.ai[u.team],diff=this.difficulty??1;
    const free=s.mode==='ffa'||s.mode==='coop';
    const foe=free?s.units.reduce((best,v)=>v===u||v.dead||(s.mode==='coop'?v.team!==HORDE:!champ(v))?best:!best||dist(v,u)<dist(best,u)?v:best,null):s.units[1-u.team],sign=side(u.team),ranged=u.range>8;
    if(u.choices.length)this.choose(u.seat??u.team,u.choices[0]);
    if(!ai.next){
      ai.next=time+[1.15,.7,.36][diff];ai.ready=ai.next+.12;ai.input=blank();
      ai.side=Math.random()<.5?-1:1;ai.flip=ai.next+.5;
    }
    if(!foe)return blank();
    if(time<ai.next)return {...ai.input,cast:-1,jump:false};
    ai.next=time+[.34,.19,.091][diff]*(.83+Math.random()*.35);
    if(time>ai.flip){ai.side*=-1;ai.flip=time+.6+Math.random()*.9}
    const i=blank(),d=foe.dead?1e4:dist(u,foe),siege=s.mode==='siege';
    const tower=siege?s.units.find(t=>structure(t)&&!t.dead&&t.team!==u.team):null;
    const safe=!tower||tower.kind==='core'||s.units.some(m=>m.team===u.team&&m.kind==='minion'&&!m.dead&&dist(m,tower)<tower.range);
    const nearTower=!safe&&dist(foe,tower)<tower.range-2;
    const attackHero=d<(siege?18:70)&&!foe.invincible&&(!nearTower||ranged||d<6||foe.hp<320);
    let goal=attackHero?foe:tower;
    if(siege&&!attackHero){
      let nearest=tower?dist(u,tower)-tower.r:Infinity;
      for(const m of s.units){
        if(m.dead||m.kind!=='minion'||m.team===u.team)continue;
        const dd=dist(m,u);
        if(dd<nearest&&dd<17){goal=m;nearest=dd}
      }
    }
    if(!goal)goal=foe;
    if(s.wells){
      const boss=s.units.find(t=>t.neutral);
      if(!boss.dead&&((u.hp<u.maxHp*.82&&boss.hp<360)||lineDist(boss,{x:u.x,z:u.z,dx:(foe.x-u.x)/(d||1),dz:(foe.z-u.z)/(d||1),len:d})<2.5))goal=boss;
    }
    const player=champ(goal)||goal.team===HORDE;
    const range=dist(u,goal),k=KITS[u.hero];
    const lead=player&&range>4?Math.min(.4,range/41)*[.14,.58,.94][diff]:0;
    const angle=Math.atan2(goal.x-u.x+(goal.vx||0)*lead,goal.z-u.z+(goal.vz||0)*lead);
    const error=(Math.random()*2-1)*[.25,.115,.034][diff]*(player?1:.25);
    i.fx=Math.sin(angle+error);i.fz=Math.cos(angle+error);i.dist=range;
    const [tx,tz]=norm(goal.x-u.x,goal.z-u.z);
    const preferred=(u.hero==='pickle'&&!u.broc&&player?3.1:ranged?(player?[7.2,9.6,11.8][diff]:11):2.2)+goal.r;
    const toward=range>preferred+.4?1:range<preferred-1.6&&ranged&&player?[-.18,-.55,-1][diff]:0;
    const strafe=player&&range<preferred+2&&range>2.7?ai.side*[.1,.34,.57][diff]:0;
    i.dx=toward*tx-strafe*tz;
    i.dz=toward*tz+strafe*tx;
    if(ranged&&player&&toward<0&&diff===0)i.dx=i.dz=0;
    if(ranged&&player&&range<4&&Math.abs(u.x)>this.bounds.x-4)i.dx=-Math.sign(u.x);
    if(!safe&&dist(u,tower)<tower.range+1.55&&!(player&&foe.hp<315)){
      const [awayX,awayZ]=norm(u.x-tower.x,u.z-tower.z);
      if(dist(u,tower)<tower.range+.6){i.dx=awayX;i.dz=awayZ}
      else if(dotAlong(i.dx,i.dz,awayX,awayZ)<0)i.dx=i.dz=0;
    }
    if(diff>0&&player&&!u.stun){
      for(const z of s.zones)if(z.team!==u.team&&lineDist(u,z)<z.r+.55&&z.type!=='shards'){
        if(z.len){
          const dir=(u.x-z.x)*z.dz-(u.z-z.z)*z.dx>0?1:-1;
          i.dx=dir*z.dz;i.dz=-dir*z.dx;
        }else [i.dx,i.dz]=norm(u.x-z.x,u.z-z.z);
      }
    }
    i.sprint=range>u.range+1&&(!ranged||!player||range>19);
    i.attack=range<u.range+goal.r-.12&&(diff>0||Math.sin(time*2.3)>-.58);
    if(diff>0&&!u.jumpCd&&!u.root){
      const hazard=s.zones.some(z=>z.team!==u.team&&z.type==='jar'&&lineDist(u,z)<z.r+1.2);
      const incoming=s.shots.some(p=>p.team!==u.team&&!p.target&&dist(p,u)<p.speed*.39&&dotAlong(p.dx,p.dz,u.x-p.x,u.z-p.z)>.95*dist(p,u));
      i.jump=hazard||(incoming&&Math.random()<[0,.19,.51][diff]);
    }
    const ult=player&&time>[6,3.4,1.6][diff]&&(foe.hp<foe.maxHp*.87||time>7||diff===2);
    const go=slot=>{if(slot===3&&u.bag&&u.level<6)return;if(i.cast===-1&&u.cd[slot]<=0&&(!u.human||slot!==3||u.bookCharge===100))i.cast=slot};
    if(time>=ai.ready&&!u.stun&&!u.sleep&&!u.volleyLeft){
      if(u.hero==='burger'){
        if(ult&&range<17)go(3);
        if(range<16&&(u.glider||u.hp<u.maxHp*.76))go(2);
        if(range<17&&goal.y<1.2)go(1);
        if(range<k.skills[0].range)go(0);
        if(range<16)go(2);
      }
      if(u.hero==='kaiser'){
        if(ult&&range<19&&!goal.curse)go(3);
        if(range<5.7)go(1);
        if(range<7.6)go(0);
        if(range<7&&!u.drain&&u.souls>=30)go(2);
      }
      if(u.hero==='pickle'){
        if(u.broc){
          if(range<6&&(u.florets<=2||u.broc<2||u.hp<300))go(3)
          if(range<14)go(0)
          if(range<9)go(1)
          if(range>6&&range<22)go(2)
        }else{
        if(u.rage>=100&&range<21)go(3);
        if(range>5&&range<11)go(2);
        if(range<10)go(0);
        if(player&&range<8)go(1);
        if(range<19)go(0);
        }
      }
      if(u.hero==='rat'){
        if(ult&&u.hp<u.maxHp*.35)go(3)
        if(goal.cheeseBy?.[u.id]?.count<3&&u.whips)i.attack=false
        if(range<5.9&&(goal.baited||u.nicotine||goal.cheeseBy?.[u.id]))go(0)
        if(range<8&&player)go(2)
        if(range<5.9)go(0)
        if(range<20&&range>6)go(1)
      }
      if(u.hero==='crab'){
        if(u.human)go(3);
        if(u.hp<u.maxHp*.71&&range<17)go(2);
        if(ult&&range<16&&!goal.sleep&&goal.hp<goal.maxHp*.68)go(3);
        if(range<15.8)go(1);
        if(range<21)go(0);
        if(ult&&range<16&&!goal.sleep)go(3);
        if(u.hp<u.maxHp*.92&&range<16)go(2);
      }
      if(i.cast!==-1)ai.ready=time+[1.6,.81,.38][diff]*(.82+Math.random()*.41);
    }
    if(s.wells&&u.hp<u.maxHp*.65){
      const well=s.wells.filter(w=>w.cd<=0&&dist(w,u)<13).sort((a,b)=>dist(a,u)-dist(b,u))[0];
      if(well){[i.dx,i.dz]=norm(well.x-u.x,well.z-u.z);i.sprint=true;i.attack=false}
    }
    ai.input=i;
    return i;
  }
  step(dt,p1,p2=null){
    const s=this.state;
    if(s.winner!==null)return;
    if(s.throne&&!s.tide?.film){
      const tick=Math.min(dt,s.throne.left)
      for(const u of s.units)if(u.mog>10){
        u.mog=Math.max(10,u.mog-tick);u.invincible=Math.max(0,u.invincible-tick)
      }
      if((s.throne.left-=tick)<1e-6){
        for(const u of s.units)if(u.mog>10)u.mog=10
        s.throne=null
      }
      return
    }
    s.time+=dt;

    if(s.tide){if(stepTide(this,dt))return}
    if(s.wells)this.rewards(dt);
    if(s.mode==='siege'&&s.time>=s.nextWave){
      this.wave();s.nextWave+=14;
    }
    for(const u of s.units){
      if(s.winner!==null)break;
      if(s.mode==='siege'&&champ(u))economy(this,u,dt)
      if(u.dead){
        if(champ(u)&&u.respawn>0&&dec(u,'respawn',dt)<=0)this.respawn(u);
        continue;
      }
      if(structure(u)){
        if(u.kind==='tower')this.stepTower(u,dt);
        continue;
      }
      if(u.egg)continue;
      this.status(u,dt);
      if(u.titan){u.x=0;u.z=-18;continue}
      if(u.dead)continue;
      if(!champ(u)){
        if(s.mode==='coop')this.stepMonster(u,dt);
        else this.stepMinion(u,dt);
        continue;
      }
      const x=u.x,z=u.z;
      const seat=u.seat??u.team
      let input=seat===0?p1:Array.isArray(p2)?p2[seat]:p2;
      if(s.mode==='hub')input={...input,cast:-1,attack:false};

      if(input==null&&['sandbox','coop'].includes(s.mode))input=blank();
      if(u.vault>0)u.y=15.8*Math.min(1,u.vault*4,(2.7-u.vault)*4)
      if(u.bag&&input==null&&!u.out){
        for(const j of [0,6,8,14,15,16])if(this.buy(seat,j))break
      }
      if(input==null&&u.drag)input={...this.ai[u.team]?.input,attack:false,cast:u.drag<=.51?2:-1}
      if(input==null&&u.hero==='rat'&&!u.nic&&!u.channel&&!u.cd[2]&&u.composure<4)input={...this.bot(u),cast:2}
      if(!u.bag||u.bag.length)this.stepHero(u,dt,input??this.bot(u));
      if(u.vault)fly(u,s.units.find(v=>v.titan),dt)
      u.vx=(u.x-x)/dt;u.vz=(u.z-z)/dt;
    }
    if(s.tide?.film)return
    if(s.winner===null){
      this.collide(dt);
      s.shots=s.shots.filter(p=>this.stepShot(p,dt));
      s.zones=s.zones.filter(z=>this.stepZone(z,dt));
      if(s.mode==='siege'){
        for(const u of s.units.filter(champ)){
          if(u.dead)continue;
          const tower=s.units.find(t=>t.kind==='tower'&&!t.dead&&t.team!==u.team&&dist(t,u)<=t.range);
          if(tower&&!u.danger)this.event('danger',tower,u,{r:tower.range});
          u.danger=!!tower;
        }
      }
    }
    s.units=s.units.filter(u=>!u.dead||u.kind!=='minion');
  }
}
