// A double heartbeat drives the edge lighting, veins and flying sap.
export function overgrowth(g,w,h,u,flow,impact,cast,time,lite){
 const rage=(u.rage||0)/100,large=!!u.broc,beat=flow?.beat||0
 const charge=large?1:rage
 const energy=Math.min(1,.09+charge*.38+beat*.18+cast*.67+impact*.63)
 const {sin,cos,PI}=Math
 const acid=large?'#faff63':'#adff5b'
 g.save()
 g.translate(w*.5,h*.43);g.scale(w,h)
 const wash=g.createRadialGradient(0,0,.24,0,0,.685)
 wash.addColorStop(0,'#18390b00');wash.addColorStop(.52,large?'#60990026':'#0abb6922')
 wash.addColorStop(1,large?'#c5f026d9':'#36ff78ce')
 g.fillStyle=wash;g.globalAlpha=energy;g.fillRect(-.5,-.43,1,1)
 // Living border. Stay outside the reticle and hotbar.
 for(const dir of [-1,1]){
  g.save();g.scale(dir,1)
  for(let j=0;j<3;j++){
   const x=.498-j*.011
   g.beginPath()
   for(let i=0;i<=60;i++){
    const y=i/60,travel=(y*3+time*1.5+j*.31)%1
    const a=x-.013*sin(y*13+j+time)-.009*sin(y*50+j*8)-.02*beat*(1-travel)
    g.lineTo(a,y-.43)
   }
   g.strokeStyle=j===1?'#ff587e':acid;g.lineWidth=.0026-j*.00063;g.globalAlpha=energy*.67;g.stroke()
  }
  g.restore()
 }
 for(let i=0;i<(lite?54:142);i++){
  const angle=i*2.399963,dx=cos(angle),dy=sin(angle)
  const f=(i*.647+time*(.42+.073*(i%7)))%1
  const radius=.305+.46*f
  const l=(.017+.005*(i%9)+impact*.12+cast*.12),b=.0006+.0012*(i%4)
  const x=dx*radius,y=dy*radius
  g.globalAlpha=energy*(.15+.83*sin(PI*f))
  g.fillStyle=i%6===0?'#ff5b71':i%3===0?'#fff7bf':acid
  g.beginPath();g.moveTo(x,y);g.lineTo(x+dx*l-dy*b,y+dy*l+dx*b)
  g.lineTo(x+dx*l+dy*b,y+dy*l-dx*b);g.fill()
  if(i%5===0){
   g.beginPath();g.ellipse(x-dy*.01,y,.008*energy,.019*energy,angle+time*2,0,2*PI);g.fill()
  }
 }
 // Impact splatter drips toward the bottom of the screen over time.
 if(impact>0||cast>0){
  const dose=Math.max(impact,cast)
  for(let i=0;i<30;i++){
   const q=i*27.98,sz=.004+(i%6)*.0026
   const x=.461*cos(q),y=.422*sin(q)+(1-dose)**2*.081
   g.globalAlpha=.66*dose;g.fillStyle=i%4?'#a8ff38':'#efff91'
   g.beginPath();g.ellipse(x,y,sz,sz*(1.5+2*(1-dose)),.23*sin(q),0,PI*2);g.fill()
   g.fillRect(x+sz*.35,y-sz,.002,.005)
  }
 }
 g.restore()
}
