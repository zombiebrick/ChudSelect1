def sleeve(a,c,x,z,w,h):
 loft([grades(c,a,j/10) for j in range(11)],x,0,[(z+h*(j/10-.5),w*(.913+.057*cos(pi*j)),w*(.96+.035*cos(j*pi))) for j in range(11)],black,20)
def cuff(k,x,y,z,w,d,angle):
 rows=[]
 for h,f in [(-.069,.886),(-.043,.967),(-.028,1),(-.011,.991),(.004,1),(.022,.951),(.076,.888)]:
  rows.append([(x+w*f*cos(a),y+d*f*sin(a),z+h+angle*sin(a)) for a in (j*pi/16 for j in range(32))])
 rings(k,rows,[steel,black,gold,iron,steel,blue])
for side in (-1,1):
 q=str(side);x=.313*side
 hip='Hip'+q;knee='Knee'+q;foot='Foot'+q;toe='Toe'+q
 loft(hip,x,0,[(.922,.165,.132,0,-.074),(1.081,.197,.197,0,-.058),(1.39,.231,.204),(1.687,.217,.205),(1.814,.151,.14)],blue,28)
 sleeve('Body',hip,x,1.743,.18,.32)
 sleeve(hip,knee,x,.969,.173,.266)
 loft(knee,x,0,[(.145,.146,.158),(.21,.149,.156),(.348,.146,.166),(.55,.193,.199),(.674,.207,.206),(.76,.193,.179),(.921,.153,.15,0,-.058)],steel,28,True,.017)
 for z,w,d in [(.245,.163,.179),(.733,.219,.207)]:
  cuff(knee,x,0,z,w,d,-.03)
 for z,w in [(.37,.161),(.679,.21)]:
  band(knee,x,0,z,w+.012,w+.006,.036,leather)
  stud(knee,(x+side*w,0,z),.025,gold)
 bead(knee,x,-.117,.946,.201,steel,.192,.211,24)
 for j in range(8):
  a=j*pi/4;stud(knee,(x+.128*cos(a),-.251,.947+.12*sin(a)),.015,edge)
 tube(knee,[(x,-.161,.302),(x,-.195,.508),(x,-.212,.657),(x,-.209,.772)],.012,iron)
 boot(x,side,foot,toe)
 # Upper arm, leather elbow articulation and tapered, rolled forearm plates.
 x=.70*side;arm='Arm'+q;el='Elbow'+q;hand='Hand'+q
 sleeve('Clavicle'+q,arm,x,2.676,.194,.332)
 loft(arm,x,0,[(2.072,.135,.156),(2.183,.173,.18),(2.31,.191,.202),(2.468,.206,.205),(2.723,.172,.173)],black)
 for j in range(3):
  z=2.202+.113*j;w=.186+.013*j
  loft(arm,x,0,[(z,w,.202),(z+.026,w+.01,.209),(z+.048,w,.205),(z+.162,w+.001,.211)],[iron,blue,steel])
 sleeve(arm,el,x,2.115,.16,.354)
 bead(el,x+.082*side,.025,2.094,.142,steel,.178,.177,18)
 stud(el,(x+.222*side,.026,2.099),.036,gold)
 loft(el,x,0,[(1.546,.106,.115),(1.694,.135,.143),(1.92,.177,.18),(2.011,.176,.179),(2.05,.154,.157)],steel,28,True,.025)
 cuff(el,x,0,1.98,.197,.202,.069)
 cuff(el,x,0,1.699,.154,.167,-.039)
 # Chain glove with overlapping scales over the finger joints.
 bead(hand,x,.045,1.5,.147,leather,.11,.159,16)
 for j in range(5):
  z=1.407+j*.059;sg=side if j<4 else -side
  k='Digit'+q+'_'+str(j)
  if j==4:
   tube(k,[(x+sg*.075,.078,z-.066),(x+sg*.102,.003,z-.015),(x+sg*.094,-.081,z)],.049,leather)
   tube(k+'Tip',[(x+sg*.094,-.081,z),(x+sg*.051,-.141,z-.041),(x+sg*.014,-.146,z-.087),(x,-.132,z-.101)],[.044,.041,.034,.018],blue)
   bead(k+'Tip',x+sg*.05,-.151,z-.043,.042,iron,.041,.05,12)
   continue
  # Curled leather beneath individual overlapping, chamfered steel lames.
  length=(2.69,3.05,3.34,3.13)[j]
  def arc(a):
   return V((x+sg*.103*cos(a),-.109*sin(a),z))
  tube(k,[arc(a) for a in (-.45,0,.4,.79)], [.032,.031,.028,.025],blue)
  tube(k+'Tip',[arc(a) for a in (.72,1.24,1.87,2.39,length)],[.026,.026,.025,.022,.016],leather)
  for n,(start,end) in enumerate([(-.32,.78),(.74,1.53),(1.49,2.34),(2.29,length)]):
   rows=[]
   for t,lip in [(0,0),(.12,.005),(.21,.004),(.6,0),(.91,-.002),(1,-.006)]:
    a=start+(end-start)*t
    normal=V((sg*cos(a),-sin(a),0))
    w=.029-.007*(a/length)**2
    rows.append([arc(a)+normal*(h+lip)+Z*(sg*w*d) for h,d in
      [(.003,-.85),(.025,-1),(.039,-.62),(.045,0),(.039,.62),(.025,1),(.003,.85)]])
   rings(k if n==0 else k+'Tip',rows,[blue,gold if n==0 else iron,steel,steel,iron],False)
  stud(k,(x+sg*.109,-.07,z),.014,gold)
 bead(hand,x,.119,1.496,.128,steel,.059,.144,18)



