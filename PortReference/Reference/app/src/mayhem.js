export const items=[
 ['Greasy Cleaver',900,'+12% damage',0,1],
 ['Sesame Plate',950,'+340 health','hp',340],
 ['Brine Blade',950,'+25% attack speed',2,1.25],
 ['Fry Boots',800,'+10% speed · +15% sprint',5,1],
 ['Timer Toque',925,'+25% ability haste',3,1.25],
 ['Onion Cloak',975,'Take 11% less damage','armor',.11],
 ["Mace of Lord Cricky’s Son VIII",1800,'Every third strike hits twice as hard','mace',1],
 ['Bober’s Timber Mill',1450,'+45% vs towers and cores','siege',.45],
 ['Moderator Badge',1500,'+30% against enemies below 40%','execute',.3],
 ['Sloan’s Root System',1350,'+25% damage within 5 m','close',.25],
 ['Kacper’s Atlas',1550,'+25% damage beyond 10 m','far',.25],
 ['Gem Alarm',1650,'Gain 375 shield each spawn','shell',375],
 ['Crown of the Cove',2100,'+600 health','hp',600],
 ['Rat King’s Ledger',1200,'+5 gold per second','income',5],
 ['Chuddle Carapace',1700,'Take 18% less damage','armor',.18],
 ['Spaceglider Soles',2050,'+45% attack speed',2,2.25],
 ['The Eighth Bell',2200,'+50% ability haste',3,2.5],
 ['Forbidden Double Stack',2300,'+27% damage',0,2.25]
]
export const draft=[
 ['Extra crispy','+12% damage',0,1],['Double stack','+300 max HP and a 300 shield','bulk',300],
 ['Flash fry','+20% attack speed',2,1],['Quick serve','+20% ability haste',3,1],
 ['Secret sauce','+200 shield each spawn','shell',200],['Hot wheels','+10% speed · +15% sprint',5,1],
 ['Crown breaker','+40% structure damage','siege',.4],['Floor is lava','+40% damage in midair','sky',.4],
 ['Last order','+35% damage below 35% HP','last',.35],['Shell tax','+28 gold per enemy minion death','tax',28],
 ['Personal space','+30% damage within 5 m','close',.3],['Long receipt','+30% damage beyond 10 m','far',.3],
 ['Third time lucky','Every third strike deals +80%','mace',.8],['Green credentials','Gain 6 extra gold per second','income',6],
 ['Cold leftovers','+28% against slowed targets','chill',.28],['Fast learner','+35% XP gain','study',.35],
 ['Fresh delivery','+40% speed near your base','rush',.4],['Big game','+22% against champions','duel',.22],
 ['Claw insurance','Take 40% less tower damage','turret',.4],['Overtime','Kills refund 50% cooldowns','reset',1],
 ['Plated lunch','Take 12% less damage','armor',.12],['One last bite','+34% vs foes below 40%','execute',.34],
 ['Sour grapes','First hit every 6s slows 1.2s','sour',1],['Crab cracker','+85% against minions','crusher',.85],
 ['Open wide','+30% vs foes above 75%','first',.3],['Second shift','Respawn 25% faster','reviveFast',.25],
 ['Chain mail','Gain 85 shield on cast, 5s CD','mail',85],['Late fee','+20% damage while behind in kills','behind',.2],
 ['Stolen recipe','Instantly pocket 1050 gold','gold',1050],['Green light','+18% damage while shielded','safe',.18],
 ['Ketchup Vampire','Heal 16% on basics, 8% on skills','vamp',.08],
 ['Nothing Ever Happens','Survive lethal hits once per life','miracle',1],
 ['Bubble Wrap','12% shield every 8s, non-stacking','bubble',1],
 ['Big Ult Energy','R recharges 45% sooner','bigR',1],
 ['Lucky Sauce','25% chance to double a basic hit','lucky',1],
 ['Hit and Run','Champion hits grant 1.5s haste','runFast',1],
 ['Nothing Personnel','Execute champions below 8% HP','finishLow',1],
 ['Ricochet','Basics bounce once within 7m','bounce',1],
 ['Patient Zero','Rat infects up to 10 stacks at +50%','carrier',1]
].map(([name,desc,key,val])=>({name,desc,key,val}))
export function grant(u,key,val){
 if(typeof key==='number'){u.perks[key]+=val;return}
 if(key==='hp'||key==='bulk'){
  u.maxHp+=val;if(u.human)u.catMax+=val
  if(!u.out&&!u.dead)u.hp+=val
  if(key==='bulk')u.guard+=val
  return
 }
 if(key==='shell')u.guard+=val
 u[key]=(u[key]||0)+val
}
export const price=u=>90+u.level*17
export function economy(g,u,dt){
 const s=g.state,enemy=s.units[1-u.team],behind=Math.max(0,enemy.level-u.level),gap=Math.max(0,s.scores[1-u.team]-s.scores[u.team])
 u.gold+=dt*(10+(u.income||0)+Math.min(10,2*gap+2*behind))
 u.xp+=dt*(5+Math.min(6,behind*2))*(1+(u.study||0))
 if(u.level<18&&u.xp>=price(u)){
  u.xp-=price(u);u.level++;grant(u,'hp',72)
  if([3,6,9,12,15,18].includes(u.level))u.drafts++
  g.event('rank',u)
 }
 if(u.bubble&&!u.dead&&!(u.wrapAt>s.time)){u.wrapAt=s.time+8;u.guard=Math.max(u.guard,Math.round(u.maxHp*.12))}
 if(u.drafts>u.augments.length&&!u.choices.length)g.offer(u)
 if(!u.dead&&u.z*(u.team?-1:1)<95)u.out=true
}
export function modify(g,a,b,n,skill,d){
 if(b.hero)n*=1-(b.armor||0)
 if(a.kind==='tower')n*=1-(b.turret||0)
 if(!a.hero)return n
 const t=g.state.time
 let k=.04*(a.level-1)+((b.hero?a.duel:b.kind==='minion'?a.crusher:a.siege)||0)
 k=(k||.04*(a.level-1))+(d<=5?a.close||0:d>=10?a.far||0:0)
 if(a.y>.6)k+=a.sky||0
 if(a.hp<a.maxHp*.35)k+=a.last||0
 if(b.hp<b.maxHp*.4)k+=a.execute||0
 if(b.hp>b.maxHp*.75)k+=a.first||0
 if(a.guard||a.shield)k+=a.safe||0
 if(g.state.scores[a.team]<g.state.scores[1-a.team])k+=a.behind||0
 if(b.slow)k+=a.chill||0
 if(n>=15&&skill!=='plague'){
  if(a.mace&&++a.strikes%3===0){k+=a.mace;g.burst(a,b,1.6,'mace')}
  if(a.sour&&b.hero&&!(a.sourAt>t)){a.sourAt=t+6;g.slow(b,.45,1.2)}
 }
 return n*(1+k)
}
