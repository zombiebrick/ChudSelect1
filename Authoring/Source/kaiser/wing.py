 # Forged drake. The blunt shoulder has a sloped seat for the haft.
 def forge_guard(k,side):
  start=len(verts)
  loaded=side<0
  def cast(pts,c=steel,trim=gold,ridge=.045):
   plate(k,[(side*u,v,w) for u,v,w in pts],c,trim,ridge)
  # Continuous convex shell under the sliding lames, front and back.
  loft(k,.687*side,.02,[(2.416,.195,.207),(2.498,.277,.273),(2.693,.363,.339),(2.812,.375,.338),(2.934,.272,.254),(2.98,.124,.182)], [blue,steel,blue,steel,blue],28,False)
  for i in range(3):
   z=2.384+i*.109
   tip=.962+i*.091
   cast([(.521,-.263,z+.135),(.744,-.333,z-.038),(tip,-.242,z+.068),(tip+.059,-.17,z+.22),(.751,-.317,z+.264)],steel if i!=1 else blue,iron,.047)
   cast([(.755,-.384,z+.017),(tip,-.272,z+.129),(.892,-.378,z+.098)],iron if i!=1 else gold,blue,.018)
   # Behind the crest each blade narrows to a swept point.
   spear(k,(side*.692,.149,z+.145),(side*(tip+.049),.381,z+.349),.127,.092,steel,gold)
  # Sculpted animal brow framing one long inset luminous eye.
  cast([(.42,-.201,2.909),(.474,-.334,2.696),(.65,-.433,2.582),(.946,-.359,2.725),(1.066,-.221,2.961),(.761,-.213,3.09)],blue,gold,.076)
  cast([(.498,-.369,2.681),(.616,-.489,2.603),(.782,-.463,2.699),(.597,-.49,2.824)],steel,iron,.045)
  cast([(.597,-.506,2.759),(.835,-.469,2.766),(.98,-.402,2.902),(.81,-.465,2.921)],black,blue,.018)
  cast([(.631,-.534,2.761),(.812,-.501,2.791),(.921,-.457,2.889),(.75,-.527,2.838)],jade,gold,.013)
  cast([(.658,-.548,2.774),(.789,-.535,2.816),(.87,-.49,2.865),(.759,-.547,2.826)],soul,jade,.007)
  cast([(.464,-.341,2.841),(.584,-.49,2.755),(.78,-.483,2.868),(1.061,-.308,3.028),(.771,-.345,3.092),(.587,-.317,3.042)],steel,gold,.064)
  cast([(.516,-.406,2.878),(.608,-.49,2.797),(.737,-.485,2.903),(.843,-.403,3.05),(.668,-.439,2.971)],blue,iron,.031)
  for j in range(2):
   u=.64+.104*j
   spear(k,(side*u,-.457+ .015*j,2.684+.036*j),(side*(u-.081),-.481+.033*j,2.459+.093*j),.048,.034,edge,gold)
  # Fluted curved horns sweep backwards from a chased ferrule.
  for i in range(2):
   path=[(.801,.015,2.847,.11),(.94,.05,2.931,.132),(1.022,.081,2.98,.129),(1.065,.108,2.999,.128),(1.181,.17,3.06,.088),(1.274,.245,3.184,.055),(1.296,.344,3.371,.002)]
   rows=[]
   for a0,(u,v,w,r) in enumerate(path):
    u0,_,w0,_=path[max(0,a0-1)]
    u1,_,w1,_=path[min(a0+1,len(path)-1)]
    axis=V((w1-w0,0,u0-u1)).normalized()
    row=[]
    for n in range(12):
     ang=n*pi/6
     p=V((u-.147*i,v+.144*i,w+.119*i))+r*(.89 if n%2 else 1)*(.76 if i else 1)*(axis*cos(ang)+Y*sin(ang))
     row.append((side*p.x,p.y,p.z))
    rows.append(row if side>0 else row[::-1])
   rings(k,rows,[blue,gold,edge,steel,steel,iron],False)
  # The shaft travels outwards behind the head. Draw the loaded plates down
  # into a compact saddle without cutting the seam between contiguous rows.
  if loaded:
   for p in verts[start:]:
    p.x=-.65+(p.x+.65)*.775
    u=-p.x
    recess=max(0,min(1,(u-.50)/.225))
    top=2.898+.467*p.y
    if p.z>top:p.z-=(p.z-top)*recess*.94
 forge_guard(guard,side)
