// Engraved skill emblems, painted directly into high-resolution cached PNGs.
const cache=new Map()
const palette={
 bober:['#ca853c','#ffe7b3','#5b3020'],broc:['#82c830','#edffa9','#254c12'],
 mower:['#b9e63b','#f6ffb3','#476511'],quake:['#df8d37','#ffeca0','#70431d'],
 five:['#79c737','#efffa9','#28510d'],finish:['#ff5238','#fff08b','#82121b'],
 burgerball:['#df9041','#ffe690','#a62f25'],chud:['#e04b23','#ffda95','#72251a'],moderator:['#a28ffc','#ccfaff','#42256f'],spaceglider:['#2fa5ff','#c4ffff','#1a3464'],
 mace:['#cc3a2c','#ffc493','#53202b'],shards:['#558781','#9cfff4','#124a56'],siphon:['#66bed6','#bcffee','#19535e'],curse:['#ff474a','#ffe2d8','#802138'],
 ketchup:['#ce4330','#ffb67d','#551611'],grease:['#e48b37','#ffdfa0','#7c301b'],
 rush:['#dc6931','#ffd78a','#792820'],inferno:['#ed5723','#ffcf70','#7f1709'],
 buckshot:['#83ad5c','#d9eb94','#304e30'],jar:['#96aa44','#ebef86','#445424'],
 hop:['#74ba41','#d8ff99','#254c2d'],harvest:['#49cd76','#e4ff90','#167744'],
 whip:['#b76866','#f4bda0','#713934'],bait:['#c99b45','#ffdf90','#805426'],
 dive:['#afc84d','#ebffa6','#3e4b27'],swarm:['#ae3142','#ff7275','#612127'],
 chill:['#4ba7a0','#b0f4e9','#266263'],napfield:['#768be4','#d6e9ff','#333b70'],
 drift:['#72abcd','#d1fcff','#294472'],rebind:['#d99226','#fff5b7','#70301c'],bigsleep:['#ce2941','#ffdde4','#611023'],
 flash:['#cb9038','#fff79e','#9c4313'],heal:['#62ac67','#d5ffbb','#315523']
}
export function uiIcon(id,label){
 const key=id+'|'+(label||'')
 if(cache.has(key))return cache.get(key)
 const cv=document.createElement('canvas')
 cv.width=cv.height=256
 const g=cv.getContext('2d',{willReadFrequently:true})
 g.scale(2,2)
 let seed=7825
 for(const c of String(id))seed=(seed*31+c.charCodeAt(0))%2147483647
 const random=()=>((seed=seed*16807%2147483647)/2147483647)
 const [tone,pale,deep]=palette[id]||['#999982','#f5e6c4','#564d43']
 const dark='#0e1012',ivory='#fff4d8'
 const grad=(gr,...cols)=>{cols.forEach((c,i)=>gr.addColorStop(i/(cols.length-1),c));return gr}
 const linear=(x,y,X,Y,...cols)=>grad(g.createLinearGradient(x,y,X,Y),...cols)
 const radial=(x,y,r,...cols)=>grad(g.createRadialGradient(x,y,0,x,y,r),...cols)
 const path=p=>typeof p==='string'?new Path2D(p):p
 function ellipse(x,y,r,h=r,a=0){const p=new Path2D();p.ellipse(x,y,r,h,a,0,Math.PI*2);return p}
 const fill=(p,c)=>{g.fillStyle=c;g.fill(path(p))}
 function edge(p,c,w=1){g.lineWidth=w;g.strokeStyle=c;g.stroke(path(p))}
 const steel=linear(39,15,92,113,'#766754','#fff7de','#b8a894','#4f4f50','#e2c19a')
 const relief=linear(48,18,80,108,ivory,pale,tone,deep,pale)
 const rim=linear(17,17,112,110,'#fff7ce','#cfb89c','#776758','#ead6ad','#5e5752')
 function cast(p,c=relief,w=1.6){
   p=path(p)
   g.save()
   g.translate(0,2);edge(p,'#090706',w+3.8);g.restore()
   fill(p,c);edge(p,rim,w)
   g.save();g.clip(p);g.translate(1,1.4);edge(p,'#fff6d961',1.7);g.restore()
 }
 function light(x,y,r,c=tone,alpha=.7){
  g.save();g.globalCompositeOperation='lighter';g.globalAlpha=alpha
  g.fillStyle=radial(x,y,r,c,c+'46',c+'00');g.fillRect(x-r,y-r,r*2,r*2);g.restore()
 }
 function star(x,y,r,c=ivory){
  g.save();g.translate(x,y);g.scale(r,r)
  fill('M0 -1 L.105 -.12 1 0 .105 .12 0 1 -.105 .12 -1 0 -.105 -.12Z',c)
  g.restore()
 }
 function ring(x,y,r,h,c=steel,width=2){edge(ellipse(x,y,r,h),c,width)}
 function gleam(x,y,r){light(x,y,r,pale,.6);star(x,y,r*.88)}
 function embers(n=18){
  for(let i=0;i<n;i++){
   const x=7+random()*113,y=9+random()*102
   fill(ellipse(x,y,.36+random()*1.1,.8+random()*2.9,.61),i%3?pale:tone)
  }
 }
 function streaks(){
   fill('M-8 56 L90 42 26 56 71 57 -9 76 46 74 14 85 83 73 -4 103 20 88 -6 88Z',tone+'b6')
   fill('M0 62L73 49 15 63M0 80L88 65 40 77M0 95L100 74 30 95',pale)
 }
 function pool(){
  fill(ellipse(64,86,52,22),dark)
  ring(64,86,51,20,deep,5)
  ring(64,86,52,20,steel,2.4)
  ring(64,86,43,14,tone,1.8)
  ring(64,86,32,9,pale,1.6)
 }
 function leaf(x,y,r,a){
  g.save();g.translate(x,y);g.rotate(a);g.scale(r,r)
  cast('M0 0 Q-21 -18 2 -43 Q20 -15 0 0Z',radial(-4,-30,35,pale,tone,deep),1.3)
  fill('M0 1L-3 -15 -8 -23 -2 -18 2 -38 0 -15 9 -25 2 -10Z',dark)
  g.restore()
 }
 function rat(x,y,s,ang){
  g.save();g.translate(x,y);g.rotate(ang);g.scale(s,s)
  const p='M-15 -23 C-27 -52 -53 -40 -36 -15 L-29 -8 -34 -4 -27 -4 -29 5 -21 3 -23 10 -15 9 -6 27 0 34 7 27 15 9 23 10 21 3 29 5 27 -4 34 -4 29 -8 36 -15 C53 -40 27 -52 15 -23 L0 -30Z'
  cast(p,linear(-24,-30,17,23,'#d8c9b2','#433b3b','#141317','#837568'),1.4)
  for(const d of [-1,1]){
   g.save();g.scale(d,1)
   fill('M20 -17Q32 -37 36 -29L29 -13Z',tone)
   fill('M4 2L21 -11 13 8 6 9 3 17Z',dark)
   fill('M4 2L17 -6 11 4Z','#ff6154')
   fill('M12 9L41 5 15 12 38 14 11 14 42 25 9 16Z','#ddd3bd')
   fill('M0 -24L17 -16 4 -6 8 -16Z','#c7b695')
   light(10,1,9,'#ff201a',.94)
   g.restore()
  }
  fill('M-8 21L0 17 8 21 0 28Z',dark);g.restore()
 }
 // Soot, cast-off light and radial tool marks.
 g.fillStyle=radial(58,49,81,deep,'#242526',dark,'#08090a')
 g.fillRect(0,0,128,128)
 light(54,52,71,tone,.35)
 g.lineJoin='round'
 for(let j=0;j<62;j++){
   g.save();g.translate(60,65);g.rotate(random()*6.28);g.globalAlpha=random()*.12
   fill('M19 0 L93 -1 90 4Z',j%2?pale:dark);g.restore()
 }
 ring(64,63,46,46,'#d6c5a331',.86)
 ring(64,63,48,48,'#c6a57427',.76)
 switch(id){
  case 'burgerball':
   streaks()
   cast('M20 81H108Q108 103 85 104H41Q20 102 20 81Z')
   cast('M16 64H112L106 81H22Z','#7c3524')
   cast('M12 55L116 52 96 67 81 62 60 76 42 64 23 68Z','#ffc654')
   cast('M17 50C18 6 109 6 111 50Z',relief)
   for(let j=0;j<11;j++)fill(ellipse(36+random()*52,29+random()*13,3,1.6,j),ivory)
   break
  case 'chud':
   cast('M36 77Q20 65 23 37L47 19 94 24 107 58 99 86 80 104 39 99Z',steel)
   fill('M24 53L63 61 54 73 28 67ZM69 61L104 52 99 66 78 73Z',deep)
   cast('M15 104L37 68 50 77 57 68 68 75 43 109Z')
   edge('M64 82Q78 91 92 75',dark,4)
   gleam(82,62,15);break
  case 'moderator':
   cast('M23 85Q35 77 34 59Q31 29 61 27L65 17 73 19 75 29Q98 36 93 67L106 86Z',steel)
   cast('M40 52L50 39H78L88 52 64 78Z')
   edge('M40 52H88M56 52L64 78 72 52 64 39Z',ivory,1.5)
   cast(ellipse(64,95,10,7));gleam(71,45,10)
   edge('M26 28Q13 38 15 55M100 27Q116 34 114 54',pale,4);break
  case 'spaceglider':
   streaks();ring(67,63,41,41,pale,2)
   cast('M8 100L108 20 83 111 67 76Z')
   fill('M12 100L108 20 67 76Z',ivory)
   gleam(105,24,19);gleam(39,36,11);break
  case 'mace':
   cast('M16 105L76 39 88 53 26 114Z',steel)
   cast('M49 31L68 33 76 19 87 26 112 11 105 38 114 53 98 62 101 81 80 68 66 73 62 58 47 52 55 43Z',steel)
   cast('M65 47L87 34 96 46 82 62Z');gleam(88,44,10);break
  case 'shards':
   cast('M64 10L112 28Q109 91 64 116Q19 91 16 28Z',steel)
   fill('M64 21L99 35Q94 83 64 101Z',deep)
   cast('M64 27L81 57L64 86L47 57Z');gleam(64,54,15);break
  case 'siphon':
   ring(64,64,43,43,pale,3)
   for(let j=0;j<3;j++){g.save();g.translate(64,64);g.rotate(j*2*Math.PI/3);cast('M0 -49Q59 -40 11 3Q38 -34 0 -49Z');g.restore()}
   cast(ellipse(64,64,15));gleam(60,59,10);break
  case 'curse':
   cast('M23 51C23 4 105 7 105 53L91 77 80 78 75 103 52 103 45 78 30 74Z',steel)
   fill('M32 47L58 56 49 68 37 62ZM98 47L69 55 76 68 90 63ZM64 65L56 81H72Z',dark)
   edge('M61 88V104M70 88V104',deep,3);gleam(43,57,11);gleam(82,57,11);break
  case 'ketchup':
   embers(12)
   fill('M-4 97L59 41 22 82 74 53 17 124 35 85Z',deep)
   cast('M9 107C37 83 8 41 81 15 54 37 76 34 94 31 86 42 111 42 106 64 102 82 81 90 63 85Q42 81 29 106L37 81Z',radial(69,44,50,'#feeac3','#f15c3f','#8b2017','#450d09'))
   fill('M17 89Q19 44 61 29Q26 55 17 89M42 93Q62 76 81 81Q70 96 42 93M52 64Q66 29 89 41Q70 40 52 64',pale)
   fill('M72 63Q103 57 89 48Q119 78 55 75Z',deep)
   for(const [x,y,r] of [[101,19,6],[19,50,5],[73,100,7],[109,82,4],[54,107,3]]){
    cast(ellipse(x,y,r,r*1.3,.67),radial(x-2,y-3,r*1.6,pale,tone,deep),.8)
   }
   gleam(74,39,13);break
  case 'grease':
   pool();embers()
   cast('M66 97C24 96 20 74 32 45Q32 60 46 62Q37 40 65 13Q59 29 79 44Q91 54 83 64Q97 60 99 38C110 79 94 97 66 97Z',linear(64,13,64,97,pale,tone,deep,tone,pale))
   fill('M62 95Q40 91 42 68L53 78Q46 57 65 39Q62 59 78 62Q80 75 73 82L91 68Q86 96 62 95',pale)
   fill('M61 95Q52 87 65 62Q77 81 68 95Z',ivory)
   light(65,82,34,tone,.55);break
  case 'rush':
   embers(19)
   // Griddle Slam. A downward strike, expanding impact wave and split earth.
   ring(64,85,52,21,tone,4)
   ring(64,85,50,19,pale,1.8)
   ring(64,85,36,11,pale,3)
   fill('M64 82L12 40 33 72 9 69 40 88 16 102 51 93 43 119 65 95 79 116 81 93 116 103 91 85 120 62 96 70 111 36Z',tone)
   fill('M63 87L19 57 43 82 20 78 46 91 38 103 61 93 74 107 74 91 100 94 86 83 109 65Z',pale)
   cast('M40 12L89 12 90 34 82 48 45 44 36 23Z',steel)
   fill('M43 19H87V27H47Z',deep)
   cast('M29 49L40 32 87 32 101 57 92 77 39 80Z',relief)
   for(let j=0;j<4;j++){
    g.save();g.translate(31+j*16,58+3*Math.abs(1.5-j))
    cast('M0 -9L7 -14 16 -11 18 11 14 19 1 18 -2 9Z',linear(5,-12,10,21,ivory,pale,tone,deep))
    fill('M1 -8L9 -12 14 -9 6 -7 2 4Z',ivory)
    g.restore()
   }
   cast('M33 43L53 37 71 44 65 55 49 53 40 66 26 58Z',steel)
   light(63,85,38,tone,.72);gleam(63,84,19);break
  case 'inferno':
   embers(19)
   cast('M35 90Q15 82 14 43L29 58Q24 28 17 14L51 39 61 6 75 40Q96 35 102 11L99 58 116 28Q121 74 91 92Z',linear(55,11,62,98,'#fdcf78','#de421c','#8c1207','#201511'))
   cast('M29 48L46 31 66 25 84 32 98 48 91 71 95 83 81 87 76 107 52 107 46 87 33 83 36 69Z',radial(54,37,74,ivory,pale,tone,deep))
   fill('M35 53L61 65 53 76 39 70ZM95 53L69 65 76 76 90 70ZM64 71L71 87 58 87ZM51 89L57 96 57 111 51 106ZM77 89L71 96 71 111 77 106ZM61 93L67 93 64 110Z',dark)
   fill('M42 62L54 66 47 68ZM87 62L75 66 82 68Z',ivory)
   light(47,65,17,tone);light(82,65,17,tone);star(64,38,12);break
  case 'buckshot':
   embers(14)
   cast('M19 17L54 27 92 76 74 89 31 50Z',linear(20,18,72,94,ivory,tone,deep))
   fill('M19 17L81 82 30 48Z',pale)
   cast('M56 96L97 55 92 77 116 101 101 115 78 90Z',linear(67,73,96,112,pale,tone,deep))
   gleam(33,34,18);break
  case 'jar':
   embers(16)
   cast('M63 8C61 27 36 32 36 59Q36 82 64 101Q94 80 92 59C92 34 69 25 63 8Z',radial(57,51,40,pale,tone,deep))
   fill('M63 19Q37 54 63 87Q90 54 63 19Z',dark)
   for(let j=0;j<4;j++){
    const y=36+j*11
    fill(ellipse(63,y,4+(j%2)*1.6),pale);light(63,y,10,tone)
   }
   for(const d of [-1,1]){
    g.save();g.translate(64,0);g.scale(d,1)
    cast('M0 105C28 92 54 78 47 35Q42 54 27 60L32 51Q8 68 0 105Z',linear(27,44,8,106,pale,tone,deep))
    fill('M7 97Q29 86 41 55L30 76 27 69 26 79 15 88Z',dark)
    g.restore()
   }
   gleam(63,49,15);break
  case 'hop':
   embers(11)
   for(let j=0;j<3;j++){
    g.save();g.translate(64,64);g.rotate(2.094*j)
    cast('M-50 27Q-75 -25 -13 -54Q-51 -26 -27 16L-14 7Q-15 35 -50 27Z',linear(-47,-55,-17,23,ivory,tone,deep))
    g.restore()
   }
   gleam(64,64,23);break
  case 'bober':
   streaks()
   for(const x of [33,91])cast(ellipse(x,40,13,16),radial(x,39,14,deep,dark,tone))
   cast('M65 23Q93 21 100 50Q120 70 108 91Q95 108 64 104Q23 111 19 85Q15 66 28 52Q32 26 65 23Z',radial(59,32,68,pale,tone,deep))
   for(const d of [-1,1]){
    g.save();g.translate(64,0);g.scale(d,1)
    cast('M1 78L18 79 15 107 2 108Z',steel)
    fill('M8 46L33 37 26 57 11 56Z',dark)
    fill('M10 48L28 44 22 52Z','#ffaf50')
    cast(ellipse(14,74,22,15),radial(14,71,23,ivory,pale,tone))
    fill('M29 72L57 61 29 75 56 75 30 79 50 87 25 80Z',ivory)
    g.restore()
   }
   cast('M48 62Q64 55 80 62L75 72 64 79 52 72Z',dark)
   gleam(60,62,9);break
  case 'broc':
   embers()
   cast('M30 49L101 48 89 79 97 94 64 110 29 95 38 78Z')
   for(const [x,y,r] of [[28,43,17],[48,31,19],[98,40,17],[74,27,20],[65,44,17]]){
    cast(ellipse(x,y,r),radial(x-5,y-8,r,pale,tone,deep))
   }
   for(const d of [-1,1]){
    g.save();g.translate(64,0);g.scale(d,1)
    fill('M1 73L34 55 23 77 5 77Z',dark)
    fill('M5 72L26 63 19 73Z','#ff4b14');light(17,69,14,'#ff4b14',.85)
    g.restore()
   }
   cast('M40 95Q64 66 88 95L74 91 68 96 55 90Z',dark)
   edge('M44 91L54 84 62 87 72 84 83 91',ivory,3);break
  case 'mower':
   embers()
   for(const x of [-22,0,22]){
    g.save();g.translate(x,0)
    cast('M23 110Q42 35 87 12L90 33Q45 63 23 110Z')
    fill('M23 110Q48 48 89 28L90 33Q45 63 23 110Z',ivory)
    g.restore()
   }
   gleam(69,30,19);break
  case 'quake':
   pool();embers()
   cast('M43 10H84L88 48 107 68 105 82H22L26 65 43 50Z',steel)
   fill('M56 12H79L74 42 64 56Z',deep)
   for(const x of [34,54,74,94])cast('M'+(x-8)+' 68l8 -8 9 10 -7 18Z')
   fill('M17 90L45 94 22 113 62 93 71 117 77 98 111 111 90 92Z',pale)
   gleam(36,83,15);break
  case 'finish':
   embers(28)
   ring(64,95,55,15,pale,3)
   cast('M8 36L46 71 33 21 58 50 63 6 75 49 108 19 86 68 122 47 85 95 49 99Z')
   fill('M41 83L53 86 49 58 66 77 82 48 77 79 98 72 77 96 53 96Z',ivory)
   gleam(63,86,30);break
  case 'five':
   streaks()
  case 'harvest':
   light(64,55,54,tone,.57)
   cast('M57 98L53 66 27 44 54 51 65 31 74 56 101 39 77 73 72 98Z')
   for(const [x,y,r] of [[33,47,17],[50,33,18],[92,45,18],[73,30,20],[63,51,20]]){
    cast(ellipse(x,y,r),radial(x-4,y-7,r,pale,tone,deep))
    gleam(x-5,y-8,5)
   }
   ring(64,98,47,11,pale,2);leaf(20,99,.82,-.55);gleam(92,81,12);break
  case 'whip':
   edge('M7 67Q49 3 112 20M9 95Q35 25 119 33',pale,1.5)
   cast('M8 111C35 19 109 16 111 53C115 95 20 79 93 98Q32 99 72 72Q111 51 87 43C63 36 43 69 40 101Z')
   fill('M20 105Q52 20 98 43Q60 32 34 96ZM71 78Q111 70 103 41Q128 65 71 78Z',deep)
   for(let j=0;j<7;j++)edge('M'+(16+j*6)+' '+(95-j*9)+'l'+(21-j*2)+' '+(6+j),dark,1.6)
   gleam(98,36,22);break
  case 'bait':
   ring(64,91,51,15,pale,3);rat(64,56,1.1,0)
   edge('M10 45L22 71M38 16L42 37M105 67L119 37',ivory,4);break
  case 'dive':
   edge('M91 62C124 37 61 35 105 12M75 49C89 38 50 28 79 13',pale,5)
   cast('M15 92L101 56 109 73 23 110Z',ivory)
   fill('M15 92L40 82 48 100 23 110Z','#df923c');light(105,66,19,'#ff5220',1);break
  case 'swarm':
   streaks();embers();rat(61,54,1.09,.18)
   cast('M37 77L111 93 107 109 34 91Z',ivory)
   fill('M37 77L56 81 52 95 34 91Z','#e3922b')
   light(108,100,24,'#ff5521',1)
   edge('M111 89C91 68 127 57 103 36',pale,4);break
  case 'chill':
   streaks()
   for(let i=-1;i<2;i++){
    g.save();g.translate(42,91);g.rotate(.32+i*.45)
    cast('M-18 0L-10 -68 32 -76 20 -6Z',linear(-8,-67,18,0,ivory,pale,tone,deep))
    fill('M-6 -56L23 -62 20 -56 -6 -50ZM-7 -41L18 -46 16 -41 -7 -36Z',deep);g.restore()
   }
   gleam(89,29,16);break
  case 'napfield':
   pool();embers()
   for(let i=0;i<3;i++){g.save();g.translate(64,60);g.rotate(i*2.094)
    cast('M-7 7Q-38 -13 8 -52Q-52 -30 -39 2Q-29 24 -7 7Z',linear(0,-52,0,17,ivory,pale,tone,deep));g.restore()}
   gleam(64,61,21);break
  case 'drift':
  case 'rebind':
   embers();ring(64,74,56,22,pale,4)
   for(const side of [-1,1]){g.save();g.translate(64,70);g.scale(side,1)
    cast('M0 -12Q21 -35 46 -28L54 16Q24 13 0 33Z',linear(0,-24,0,29,ivory,pale,tone,deep))
    fill('M5 -6L38 -19 39 -14 5 -2ZM6 5L39 -6 40 -1 7 10Z',deep);g.restore()}
   gleam(64,35,28);break
  case 'bigsleep':
   light(64,60,58,'#f51b48',.98);embers()
   for(const side of [-1,1]){g.save();g.translate(64,65);g.scale(side,1)
    cast('M0 -4L21 -30 54 -47 43 -21 56 -29 36 3 48 -1 18 17 10 8 20 39 0 28Z',linear(0,-41,0,31,ivory,ivory,pale,'#bc1a3a'))
    g.restore()}
   cast('M53 59L56 37 76 34 84 43 71 44 73 63 64 83Z',ivory)
   fill('M65 40L72 38 69 44Z',deep);gleam(60,28,13);break
  case 'flash':cast('M71 9L25 70 55 69 42 117 105 47 69 47 92 9Z');break
  case 'heal':cast('M49 16H79V49H112V78H79V111H49V78H16V49H49Z');break
  case 'hook':cast('M54 13L75 11 62 69Q66 96 92 68L76 65 110 39Q115 108 65 106Q31 102 42 61Z');break
  case 'foam':for(const [x,y,r] of [[46,78,28],[77,48,22],[99,91,14],[29,37,12]])cast(ellipse(x,y,r),radial(x-6,y-9,r,pale,deep,tone));break
  case 'shell':cast('M64 12L110 32Q108 89 64 110Q20 90 18 32Z');fill('M64 25L75 78 64 95 53 78Z',dark);break
  case 'tide':cast('M12 99Q42 -5 100 28Q125 49 87 65Q86 37 68 57Q47 91 115 94L111 102Z');break
  default:
   cast('M64 12L112 64 64 114 16 64Z',deep)
   g.textAlign='center';g.font='bold 50px serif';g.fillStyle=ivory
   g.fillText(String(label||id||'?')[0].toUpperCase(),64,80)
 }
 // The edge, parallel scratches and fine metallic grain stay fixed across renders.
 for(let j=0;j<220;j++){
  const x=random()*128,y=random()*128,len=random()*19+2
  g.globalAlpha=random()*.21
  edge('M'+x+' '+y+'l'+len+' '+(-len*.69),j%2?dark:ivory,.25+random()*.52)
 }
 g.globalAlpha=1
 g.fillStyle=radial(64,62,88,'#06070900','#08090b00','#08090b08','#030405a9')
 g.fillRect(0,0,128,128)
 g.strokeStyle=linear(24,0,99,128,'#cfbea0','#413d35','#78684f','#342e22','#bdab8e')
 g.lineWidth=1.8;g.strokeRect(1,1,126,126)
 g.lineWidth=.58;g.strokeRect(4,4,120,120)
 for(let i=0;i<4;i++){
  fill('M5 5L21 5 12 7 5 21Z',rim)
  g.translate(128,0);g.rotate(Math.PI/2)
 }
 const image=g.getImageData(0,0,256,256),pixels=image.data
 for(let i=0;i<pixels.length;i+=4){
  const grain=(random()-.5)*26
  for(let c=0;c<3;c++)pixels[i+c]+=grain
 }
 g.putImageData(image,0,0)
 const png=cv.toDataURL('image/png')
 cache.set(key,png)
 return png
}
