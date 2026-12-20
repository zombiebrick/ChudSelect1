// Speed lines live in the outer ellipse so the player's sightline stays clear.
export function rush(g,w,h,u,opts){
 const time=7-u.glider,fade=Math.min(1,u.glider*4),intro=Math.max(0,1-time/1.02)
 const pulse=Math.min(1,u.attackCd*16),hot=u.fury>0
 g.save()
 g.translate(w*.5,h*.43)
 g.save()
 g.scale(w,h)
 const haze=g.createRadialGradient(0,0,.26,0,0,.67)
 haze.addColorStop(0,'transparent')
 haze.addColorStop(.72,hot?'#dc448e24':'#008fb832')
 haze.addColorStop(1,hot?'#ff9338be':'#6d44ffd9')
 g.globalAlpha=fade*(.78+.17*pulse)
 g.fillStyle=haze;g.fillRect(-.5,-.43,1,1)
 const speed=opts.shake?time:0
 for(let i=0;i<(opts.lite?64:116);i++){
  const angle=i*2.39996,l=(i*.618+speed*(.89+i%7*.11))%1
  const x=Math.cos(angle),y=Math.sin(angle)
  const radius=.33+l*.42,sz=.025+(i%8)*.008+.085*pulse+.13*intro
  g.globalAlpha=fade*(.15+.55*Math.sin(Math.PI*l))*(i%3?.6:1)
  g.fillStyle=i%5===0?'#fff9b8':i%2?'#70fff7':hot?'#ffad32':'#ac82ff'
  g.beginPath();g.moveTo(x*radius,y*radius)
  g.lineTo(x*(radius+sz)-.0015*y,y*(radius+sz)+.0015*x)
  g.lineTo(x*(radius+sz)+.0015*y,y*(radius+sz)-.0015*x);g.fill()
 }
 g.restore()
 if(intro>0){
  g.globalAlpha=Math.min(1,intro*3)
  g.translate(0,-h*.218)
  g.rotate(-.06)
  const size=Math.min(w*.075,h*.122)*(1+.3*intro**10)
  g.font='italic 900 '+size+'px Punch';g.textAlign='center'
  g.lineJoin='round';g.strokeStyle='#100b29';g.lineWidth=size*.118
  g.strokeText('SPACEGLIDER',0,0)
  for(const [c,x,y] of [['#8f36ff',-.043,.06],['#00ddea',.035,.035],['#fffbee',0,0]]){
   g.fillStyle=c;g.fillText('SPACEGLIDER',x*size,y*size)
  }
 }
 g.restore()
}
