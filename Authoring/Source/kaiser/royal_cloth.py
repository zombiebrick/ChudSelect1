# Crimson split riding coat. Bind each vent to its own leg so cloth clears the knees.
surface=.16
def panel_coord(i,t,u):
 # Release pleats under the leather belt. Keep fullness over the outer thigh
 # where an elliptical section would otherwise expose the steel during flexion.
 ease=min(1,max(0,(t-.018)/.101))
 ease=ease*ease*(3-2*ease)
 a=.047+u*1.603+.129*t
 flow=u*16+.83*sin(t*3+i)+.39*i
 wave=(.029*sin(flow)+.013*sin(u*7.3-t)+.009*sin(2*flow+.4)+.005*sin(u*39+t*2))*(.18+.82*ease)
 w=.439+.175*ease+.139*t**1.2+wave*(.62+t*.5)
 d=.305+.069*ease+.104*t+wave
 z=1.924-t*(1.356-.046*i)+.039*u*t+.096*t*t*(u-.37)**2+.017*t*t*sin(flow+.7)
 return V((i*w*sin(a),-d*cos(a)-.042*t-.036*ease*sin(a*2),z))
def skirt(i,t):
 tag=str(i)
 f=max(0,min(1,(t-.029)*4.6))
 return grades('Body','Hip'+tag,f*f*(3-2*f)) if t<.57 else grades('Hip'+tag,'Knee'+tag,min(.85,(t-.57)*2))
for side in [-1,1]:
 rows=[]
 for h in range(47):
  t=h/46;g=skirt(side,t)
  line=[]
  for j in range(31):
   u=j/30
   line.append(vertex(g,panel_coord(side,t,u)))
  if rows:
   for j in range(30):
    pts=[rows[-1][j],line[j],line[j+1],rows[-1][j+1]]
    c=red
    if h in (1,37,44) or j in (1,28):c=gold
    if h>44 or j==0:c=ivory
    if h==39 or j==29:c=wine
    face(pts if side>0 else pts[::-1],c,True)
  rows.append(line)
 for j in range(8):
  u=.088+j*.116
  loc=panel_coord(side,.891,u);v=V((side*sin(u*1.603+.16),-cos(u*1.603+.16),0))
  loc+=v*.018
  corners=[panel_coord(side,.891-z*.034,u+side*i*.039)+v*.019 for i,z in [(-1,-1),(1,-1),(1,1),(-1,1)]]
  g=skirt(side,.891)
  face([vertex(g,p) for p in corners],blue)
  tube(g,corners+[corners[0]],.006,gold,6)
  stud(g,loc+v*.011,.012,edge)
 for j in range(117):
  t=j/116
  p=panel_coord(side,1,t);g=skirt(side,1)
  bead(g,*p,.015+rng.random()*.011,ivory,.021,.025+rng.random()*.024,5)
 for j in range(67):
  p=panel_coord(side,j/67,0)
  bead(skirt(side,j/67),*p,.014,ivory,.013,.024,5)
# Broad hanging velvet with hand-shaped box pleats.
def sweepCape(t,u):
 w=.574+.31*t**.63
 fold=.064*min(1,t*7)*sin(16*u+.83*sin(3*t))+.025*sin(32*u+t*3)+.013*sin(u*46-t*2)
 return (u*w+.064*sin(t*4)*t,.351+.377*t+.135*t*t+fold*(.72+.41*t)-.209*u**4,2.827-2.559*t-.072*u*u+.114*t**4*u*u+.024*t*sin(u*18))
def capeRig(t):
 if t<.15:return grades('Chest','Cape',t/.15)
 if t<.54:return grades('Cape','CapeMid',(t-.208)/.332)
 return grades('CapeMid','CapeEnd',(t-.54)/.344)
rows=[]
for i in range(51):
 t=i/50;line=[vertex(capeRig(t),sweepCape(t,j/32-1)) for j in range(65)]
 if rows:
  for j in range(64):
   c=wine if i>47 or j in (0,63) else red
   if i==48 or j in (1,62):c=(.433,.194,.041)
   face([rows[-1][j+1],line[j+1],line[j],rows[-1][j]],c,True)
 rows.append(line)
for i in (-1,1):
 for j in range(6):
  f=j/5
  path=[(i*(.241+u*.351),-.251+.58*u,2.91+.033*sin(u*pi)-.123*f-.112*u*u) for u in np.arange(0,1.051,.1)]
  tube('Chest',path,.051,red if j<4 else wine)
surface=.85



