"""Crick, the bell keeper. Run on 03-Warden.blend, not on the game reference."""
import bpy as b,sys,math,json,numpy as np
from math import pi,sin,cos,sqrt,radians,atan2
from mathutils import Vector as V,Matrix as M,Quaternion as Q
from pathlib import Path
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from studio import studio,render
mog='mog' in sys.argv
name='Mog' if mog else 'Warden'
s=b.context.scene
b.context.preferences.filepaths.save_version=0
b.context.preferences.filepaths.file_preview_type='NONE'
steel=(.076,.111,.162);blue=(.033,.045,.066);black=(.015,.017,.024);iron=(.24,.28,.32)
gold=(.67,.34,.084);edge=(.95,.625,.205);red=(.34,.012,.023);wine=(.135,.007,.015);ivory=(.72,.602,.411);leather=(.075,.033,.018)
fire=(1,.36,.035);gem=(.86,.038,.014)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
verts=[];faces=[];colors=[];groups={};smooth=[];bones={};T=M.Identity(4)
def bone(k,h,t,p=None):
 bones[k]=V(h),V(t),p
def vertex(k,p):
 i=len(verts);verts.append(T@V(p))
 for n,w in (k.items() if isinstance(k,dict) else [(k,1)]):
  if w>0:groups.setdefault((n,round(w,5)),[]).append(i)
 return i
def face(ids,c,sm=False):
 faces.append(ids);colors.append(c);smooth.append(sm)
def rings(k,rows,c,sm=True,cap=True):
 prev=None
 for i,row in enumerate(rows):
  ids=[vertex(k[i] if isinstance(k,list) else k,p) for p in row]
  if i==0 and cap:face(ids[::-1],c if type(c)!=list else c[0])
  if prev:
   for j in range(len(ids)):face([prev[j-1],prev[j],ids[j],ids[j-1]],c[i-1] if type(c)==list else c,sm)
  prev=ids
 if cap:face(ids,c if type(c)!=list else c[-1])
def loft(k,x,y,prof,c,n=24,sm=True,flute=0):
 rows=[]
 for z,w,d,*offset in prof:
  row=[]
  for j in range(n):
   a=2*pi*j/n;f=1+flute*cos(a*8)
   row.append((x+w*cos(a)*f+(offset[0] if offset else 0),y+d*sin(a)*f+(offset[1] if offset else 0),z))
  rows.append(row)
 rings(k,rows,c,sm)
def band(k,x,y,z,w,d,h=.04,c=gold):
 loft(k,x,y,[(z-h*.5,w*.96,d*.96),(z-h*.32,w,d),(z+h*.32,w,d),(z+h*.5,w*.96,d*.96)],[edge if c==gold else c,c,c],32)
def bar(k,a,bp,r,c,r2=None,n=10):
 a=V(a);bp=V(bp);v=(bp-a).normalized();u=v.orthogonal().normalized();w=v.cross(u)
 rings(k,[[p+rad*(u*cos(j*2*pi/n)+w*sin(j*2*pi/n)) for j in range(n)] for p,rad in [(a,r),(bp,r if r2==None else r2)]],c,False)
def pipe(k,pts,r,c):
 for a,d in zip(pts,pts[1:]):bar(k,a,d,r,c,n=7)
def bead(k,x,y,z,r,c,d=None,h=None,n=10):
 loft(k,x,y,[(z+(h or r)*sin(i*pi/6),r*max(.03,cos(i*pi/6)),(d or r)*max(.03,cos(i*pi/6))) for i in range(-3,4)],c,n)
def shield(k,pts,c,bulge=.025,trim=None):
 pts=[V(p) for p in pts]
 if (pts[1]-pts[0]).cross(pts[2]-pts[1]).y>0:pts.reverse()
 ctr=sum(pts,V())/len(pts)
 ids=[vertex(k,p) for p in pts];mid=vertex(k,ctr-Y*bulge)
 for j in range(len(ids)):face([ids[j-1],ids[j],mid],c)
 if trim:pipe(k,pts+[pts[0]],.011,trim)
def diamond(k,x,y,z,w,h,c,trim=None):
 shield(k,[(x-w,y,z),(x,y,z-h),(x+w,y,z),(x,y,z+h)],c,w*.52,trim)
def cross(k,x,y,z,w,h,c):
 for u,v,a,d in [(x,z,w*.21,h),(x,z+h*.15,w,h*.14)]:
  shield(k,[(u-a,y,v-d),(u+a,y,v-d),(u+a,y,v+d),(u-a,y,v+d)],c,.009)
def halo(k,center,r,th,c,n=64):
 center=V(center)
 rows=[]
 for j in range(n+1):
  v=Z*cos(2*pi*j/n)+X*sin(2*pi*j/n)
  rows.append([center+v*(r+th*cos(i*pi/4))+Y*th*sin(i*pi/4) for i in range(8)])
 rings(k,rows,c,True,False)
def cloth(k,top,bottom,w,d,cols,back=False):
 rows=[];weights=[]
 for i in range(25):
  f=i/24;row=[]
  for j in range(33):
   u=j/16-1
   x=u*w*(.8+f*.28)
   y=d+(.135+.08*cos(u*12+f*2))*f*(1 if back else -1)+.029*cos(u*15)
   z=top+(bottom-top)*f+f**6*(.18*abs(u)+.044*cos(12*u)+.016*sin(44*u))
   row.append(vertex(k[min(i//8,2)],(x,y,z)))
  if rows:
   for j in range(32):
    c=cols[1] if j in (1,30) or i==23 else cols[0]
    if (j in (15,16) and 5<=i<=19) or (10<=j<=21 and i in (8,9)):c=cols[2]
    q=[rows[-1][j],row[j],row[j+1],rows[-1][j+1]]
    face(q[::-1] if back else q,c,True)
  rows.append(row)
# Keep Crick's actual head and eye topology, unrelated armour is discarded.
old=next(o for o in s.objects if o.type=='MESH');m=old.data;mapping={}
for v in m.vertices:
 g=old.vertex_groups[v.groups[0].group].name
 if g in ('Helm','Gaze'):
  mapping[v.index]=vertex(g,(v.co-V((0,-.05,1.92)))*.66+V((0,-.069,2.997)))
attr=m.color_attributes[0]
for f in m.polygons:
 if f.vertices[0] in mapping and all(i in mapping for i in f.vertices):
  col=tuple(attr.data[f.loop_start].color[:3])
  if col[1]>.9 and col[0]<.3:col=fire if mog else (.17,1,.8)
  face([mapping[i] for i in f.vertices],col,f.use_smooth)
for o in list(s.objects):b.data.objects.remove(o,do_unlink=True)
for act in list(b.data.actions):b.data.actions.remove(act)
bone('Root',(0,0,0),(0,0,.2))
bone('Body',(0,0,1.78),(0,0,2.08),'Root')
bone('Spine',(0,0,2.08),(0,0,2.39),'Body')
bone('Chest',(0,0,2.39),(0,0,2.86),'Spine')
bone('Neck',(0,0,2.86),(0,-.04,3.08),'Chest')
bone('Helm',(0,-.04,3.08),(0,-.04,3.5),'Neck')
bone('Gaze',(0,-.2,3.29),(0,-.29,3.29),'Helm')
# The Iron Warden. Layer thick forged plates around the trapped soul.
steel=(.073,.106,.137);blue=(.027,.041,.064);black=(.009,.015,.021)
gold=(.42,.217,.079);edge=(.88,.574,.226);iron=(.29,.351,.381)
soul=(1,.505,.054) if mog else (.054,1,.666)
jade=(.041,.255,.219) if not mog else (.5,.091,.015)
def plate(k,pts,c=steel,trim=gold,ridge=.046):
 pts=[V(p) for p in pts];mid=sum(pts,V())/len(pts)
 if sum((pts[i-1]-mid).cross(pts[i]-mid).y for i in range(len(pts)))>0:pts.reverse()
 rows=[[mid+(p-mid)*scale-Y*d for p in pts] for scale,d in [(.96,-.051),(1,-.011),(.963,0),(.911,.009),(.71,.015),(.031,ridge)]]
 rings(k,rows,[blue,trim,trim,c,c],False)
def spear(k,a,bp,w,d,c=steel,accent=gold):
 a=V(a);bp=V(bp);v=bp-a;u=v.cross(Y).normalized()
 rings(k,[[a+v*m+u*w*f*cos(j*pi/3)+Y*d*f*sin(j*pi/3) for j in range(6)] for m,f in [(0,.5),(.19,.99),(.23,1),(.53,.66),(1,.008)]],[blue,accent,c,c],False)
def seal(k,x,y,z,size):
 for r,th,deep,c in [(1,.12,0,black),(.89,.068,-.07,edge),(.72,.044,-.07,jade)]:
  halo(k,(x,y+size*deep,z),size*r,size*th,c,32)
 bead(k,x,y,z,.71*size,blue,.16*size,.71*size,24)
 diamond(k,x,y-size*.18,z,size*.38,size*.726,soul)
 diamond(k,x,y-size*.36,z,size*.113,size*.34,black)
 for i in range(8):
  t=i*pi/4;bead(k,x+size*.931*cos(t),y-.135*size,z+size*.931*sin(t),.069*size,edge)
loft('Body',0,0,[(1.574,.285,.214),(1.73,.422,.263),(1.954,.36,.22),(2.11,.313,.208)],blue)
loft('Spine',0,0,[(1.87,.286,.21),(2.123,.312,.223),(2.42,.403,.291)],black)
for i in range(3):
 z=2.002+.123*i;w=.339+i*.03;d=.229+i*.027
 loft('Spine',0,0,[(z,w,d),(z+.032,w+.013,d+.013),(z+.148,w+.043,d+.031)],[iron,steel],24,False)
 for side in (-1,1):
  plate('Spine',[(.006*side,-d-.033,z-.045),(.287*side,-d+.061,z+.068),(side*w,-d+.099,z+.19),(.084*side,-d-.047,z+.128),(.006*side,-d-.038,z+.072)],steel,iron,.038)
for i in range(3):diamond('Spine',0,-.302-.025*i,2.042+i*.131,.037,.069,soul)
loft('Body',0,0,[(1.882,.389,.261),(1.916,.397,.27),(2.01,.384,.27),(2.021,.366,.24)],[gold,leather,gold],32)
for side in (-1,1):
 for j in range(5):
  a=side*(.29+j*.276);bead('Body',.395*sin(a),-.267*cos(a),1.96,.019,edge)
 for j in range(3):
  z=1.324+j*.187;x=(.396-j*.035)*side
  plate('Body',[(x,-.253,z-.151),(x+.191*side,-.124,z+.16),(x+.102*side,-.197,z+.362),(x-.181*side,-.282,z+.243),(x-.138*side,-.298,z+.018)],steel,gold)
  spear('Body',(x,-.312,z+.161),(x+.047*side,-.27,z-.094),.052,.014,iron)
 for j in range(4):
  x=side*(.087+j*.048)
  bead('Body',x,-.329,1.764+j*.023,.036,gold,.026,.046)
plate('Body',[(0,-.299,1.28),(.192,-.296,1.601),(.163,-.281,1.907),(0,-.322,1.963),(-.163,-.281,1.907),(-.192,-.296,1.601)],blue,gold,.083)
spear('Body',(0,-.384,1.81),(0,-.325,1.313),.084,.041)
diamond('Body',0,-.36,1.93,.098,.119,gold,iron)
loft('Chest',0,0,[(2.29,.348,.24),(2.48,.47,.317),(2.689,.561,.345),(2.81,.541,.289),(2.92,.337,.214),(2.974,.188,.16)],blue,36)
# Anatomical taper beneath the jaw. The rear collar leaves the throat open.
loft('Neck',0,-.033,[(2.821,.253,.195),(2.952,.181,.164),(3.008,.157,.135),(3.126,.143,.143),(3.202,.152,.142)],(.032,.045,.062),32)
for side in (-1,1):
 sgn=side
 def mirror(pts):return [(x*sgn,y,z) for x,y,z in pts]
 plate('Chest',mirror([(.176,.042,2.836),(.281,.013,3.116),(.486,.094,3.206),(.385,.164,2.768)]),blue,gold)
 plate('Chest',mirror([(.009,-.324,2.305),(.409,-.243,2.488),(.565,-.154,2.818),(.346,-.287,2.944),(.157,-.361,2.858),(.003,-.384,2.644)]),steel,iron,.098)
 for i in range(3):
  z=2.315+i*.115
  plate('Chest',mirror([(.027,-.426,z),(.195,-.423,z+.177),(.554,-.221,z+.329),(.45,-.291,z+.152),(.216,-.395,z+.039)]),steel if i!=1 else blue,gold,.058)
  spear('Chest',(side*.161,-.454,z+.093),(side*.464,-.319,z+.234),.024,.015,edge)
 for i in range(5):
  t=i/4;bead('Chest',side*(.135+t*.283),-.401+t*.078,2.843+.071*t,.022,gold)
 spear('Chest',(side*.078,-.41,2.625),(side*.21,-.303,2.995),.071,.059,blue,edge)
seal('Chest',0,-.476,2.642,.187)
for tag,start,end,d,par in [('Cape',2.824,.712,.346,'Chest'),('Tabard',1.95,.62,-.318,'Body')]:
 chain=[tag,tag+'Mid',tag+'End']
 for i,k in enumerate(chain):
  bone(k,(0,d,start+(end-start)*i/3),(0,d,start+(end-start)*(i+1)/3),par);par=k
# Serrated breast-keel, suspended links and oxidized mantle scales.
for i in (-1,1):
 for j in range(6):
  u=j/5
  x=i*(.184+.256*u);y=-.444+.113*u*u;z=2.694+.132*u**1.8
  halo('Chest',(x,y,z),.03,.0075,edge if j%2 else gold,12)
  bead('Chest',x,y-.004,z,.012,iron)
 for j in range(3):
  x=i*(.23+.036*j)
  spear('Chest',(i*.172,-.396,2.768),(x,-.292+.016*j,2.967+.026*j),.041,.027,steel,iron)
 for j in range(4):
  z=2.089+j*.139
  spear('Spine',(i*.197,-.26,z),(i*.366,-.141,z+.133),.07,.042,steel)
 for j in range(6):
  t=j/5
  y=-.26-.104*sin(t*pi)
  halo('Body',(i*(.154+.246*t),y,1.94-.145*sin(t*pi)-t*.047),.029,.008,gold,12)
 for j in range(2):
  a=i*(.22+j*.051)
  bar('Neck',(i*.097,-.127,3.137),(a,-.152,2.863),.034,steel,.047)
for i in range(8):
 k=['Cape','CapeMid','CapeEnd'][i//3]
 z=2.71-.19*i
 T=M.Rotation(pi,4,'Z')
 plate(k,[(0,-.531,z-.233),(.102,-.446,z+.043),(0,-.436,z+.136),(-.102,-.446,z+.043)],steel,gold)
 diamond(k,0,-.508,z-.009,.038,.066,jade)
 T=M.Identity(4)
for i in range(5):
 t=i/4
 halo('Body',(.32+.177*t,-.19-.129*t,1.978-.054*t-.068*sin(t*pi)),.034,.009,edge,12)


# A split plated mantle rather than a frontal surcoat.
for i in range(9):
 k=['Cape','CapeMid','CapeEnd'][i//3]
 z=2.65-.19*i
 for side in (-1,1):
  x=side*(.215+.021*i)
  T=M.Rotation(pi,4,'Z')
  plate(k,[(x,-.485,z-.31),(x-.214,-.428,z-.052),(x-.197,-.413,z+.21),(x+.197,-.413,z+.21),(x+.214,-.428,z-.052)],blue if i%3 else steel,gold if i%3==0 else iron,.042)
  T=M.Identity(4)



for side in (-1,1):
 q=str(side);x=.275*side
 hip='Hip'+q;knee='Knee'+q;foot='Foot'+q;arm='Arm'+q;el='Elbow'+q;hand='Hand'+q;guard='Guard'+q
 bone(hip,(x,0,1.78),(x,-.081,.968),'Body')
 bone(knee,(x,-.081,.968),(x,0,.18),hip)
 bone(foot,(x,0,.18),(x,-.29,.09),knee)
 bone('Toe'+q,(x,-.29,.09),(x,-.453,.09),foot)
 loft(hip,x,0,[(.91,.141,.13,0,-.076),(1.18,.167,.165,0,-.05),(1.55,.202,.207),(1.77,.174,.169)],black)
 loft(hip,x,-.033,[(1.046,.163,.178),(1.103,.189,.186),(1.402,.211,.207),(1.638,.211,.219)],[gold,steel,blue],24,False)
 for i in range(3):
  z=1.385+i*.122
  shield(hip,[(x+.13*side,-.242,z-.044),(x+.243*side,-.117,z+.02),(x+.176*side,-.129,z+.216),(x-.085*side,-.227,z+.172),(x-.094*side,-.255,z+.058)],steel,.035,gold)
 bead(knee,x,-.083,.961,.179,blue,.178,.185)
 diamond(knee,x,-.243,.986,.189,.223,steel,gold)
 diamond(knee,x,-.324,.976,.068,.125,gold)
 loft(knee,x,0,[(.155,.112,.11),(.322,.124,.145),(.672,.179,.18,0,-.013),(.826,.163,.15,0,-.05),(.93,.132,.142,0,-.062)],steel,24,False,.03)
 shield(knee,[(x,-.158,.223),(x+.126,-.158,.77),(x,-.239,.929),(x-.126,-.158,.77)],blue,.075,gold)
 for z,w in [(.263,.134),(.319,.137),(.789,.179)]:band(knee,x,-.033 if z>.5 else 0,z,w,w+.02,.026)
 loft(foot,x,0,[(.009,.16,.289,0,-.108),(.074,.165,.299,0,-.103),(.145,.157,.279,0,-.091),(.256,.126,.144)],[black,blue,steel])
 for i in range(4):
  bead(foot if i<3 else 'Toe'+q,x,-.156-i*.071,.146-i*.017,.164-i*.003,steel,.127,.088,16)
 bar('Toe'+q,(x-.136,-.41,.074),(x+.136,-.41,.074),.014,gold)
 x=.639*side
 bone('Clavicle'+q,(.113*side,0,2.754),(x,0,2.74),'Chest')
 bone(guard,(x,0,2.74),(x,0,2.978),'Clavicle'+q)
 bone(arm,(x,0,2.74),(x,0,2.155),'Clavicle'+q)
 bone(el,(x,0,2.155),(x,0,1.572),arm)
 bone(hand,(x,0,1.572),(x,0,1.382),el)
 loft(arm,x,0,[(2.088,.115,.124),(2.258,.146,.173),(2.456,.181,.193),(2.756,.155,.15)],black)
 for i in range(3):
  z=2.274+.102*i;w=.154+i*.018
  loft(arm,x,0,[(z,w,.19),(z+.021,w+.009,.198),(z+.169,w+.021,.207)],[gold,steel])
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

 bead(el,x,0,2.141,.162,black,.161,.167)
 loft(el,x,0,[(1.58,.097,.098),(1.676,.121,.128),(1.91,.161,.17),(2.08,.162,.173),(2.123,.132,.142)],steel,24,False,.05)
 for z,r in [(1.629,.119),(1.7,.135),(2.053,.176)]:band(el,x,0,z,r,r+.009,.032)
 diamond(el,x+side*.139,-.067,2.105,.099,.177,blue,gold)
 bead(hand,x,0,1.571,.138,blue,.125,.154)
 # Each finger has proximal and distal links around a shared palm grip.
 for j in range(5):
  h=1.5+.049*j
  k='Digit'+q+'_'+str(j)
  t=-side if j==4 else side
  bone(k,(x+t*.064,0,h),(x+t*.079,-.092,h),hand)
  bone(k+'Tip',(x+t*.079,-.092,h),(x,-.102,h),k)
  bar(k,(x+t*.096,.026,h),(x+t*.079,-.09,h),.033,iron,.032,8)
  bar(k+'Tip',(x+t*.079,-.09,h),(x-t*.071,-.095,h),.032,steel,.03,8)
  bead(k,x+t*.075,-.093,h,.035,gold if j==4 else iron)
# Limb overlays, assembled in bind space. Keep the joints free of rigid bridges.
def warden_limb(side):
    suffix=str(side)
    fore='Elbow'+suffix
    hand='Hand'+suffix
    shin='Knee'+suffix
    foot='Foot'+suffix
    toe='Toe'+suffix
    def at(p):
        return (side*p[0],p[1],p[2])
    def shell(joint,points,metal=steel,lip=iron,ridge=.03):
        plate(joint,[at(p) for p in points],metal,lip,ridge)
    def quill(joint,start,tip,w,d,metal=blue):
        spear(joint,at(start),at(tip),w,d,metal,gold)
    # Scutes over the outside of the forearm and a hooked elbow guard.
    for i in range(3):
        z=1.659+.118*i
        w=.816+.041*i
        shell(fore,[(.605,-.135,z+.022),(.742,-.144,z-.028),
                    (w,-.079,z+.058),(w+.046,.012,z+.221),
                    (.755,-.137,z+.162),(.579,-.163,z+.137)],
              steel if i!=1 else blue,gold if i==2 else iron,.038)
        quill(fore,(.748,-.144,z+.055),(w+.043,-.014,z+.203),.031,.023,iron)
    quill(fore,(.771,-.041,2.037),(.966,.069,2.347),.082,.061)
    shell(fore,[(.536,-.145,2.044),(.604,-.193,2.145),(.748,-.17,2.106),
                (.766,-.152,1.922),(.649,-.155,1.658),(.528,-.149,1.86)],blue,gold,.064)
    quill(fore,(.646,-.227,2.092),(.642,-.169,1.708),.072,.04,steel)
    diamond(fore,side*.645,-.251,2.006,.034,.087,jade)
    diamond(fore,side*.645,-.266,2.017,.012,.052,soul)
    for x in (.569,.723):
        bead(fore,side*x,-.203,2.053,.012,edge,n=7)
    # A narrow raised bridge on each proximal segment, independent of the palm.
    for j in range(5):
        joint='Digit'+suffix+'_'+str(j)
        z=1.5+.049*j
        x=.725 if j!=4 else .554
        shell(joint,[(x-.04,-.112,z),(x-.011,-.127,z-.021),
                     (x+.03,-.108,z-.015),(x+.047,-.072,z),
                     (x+.015,-.109,z+.019),(x-.014,-.128,z+.02)],
              iron,gold if j in (0,4) else steel,.014)
    # Lateral knee deflectors sit outside the articulation envelope.
    shell(shin,[(.334,-.227,.959),(.406,-.153,.822),(.493,-.03,.976),
                (.547,.028,1.163),(.381,-.111,1.077)],steel,gold,.036)
    quill(shin,(.424,-.147,.954),(.542,-.017,1.16),.049,.026,iron)
    shell(shin,[(.103,-.235,1.024),(.275,-.337,.798),(.447,-.237,1.022),
                (.276,-.29,1.161)],blue,iron,.052)
    diamond(shin,.275*side,-.352,.997,.067,.13,steel,gold)
    diamond(shin,.275*side,-.384,1.007,.022,.069,jade)
    for i in range(2):
        z=.394+.165*i
        shell(shin,[(.297,-.196,z),(.43,-.129,z+.081),(.507,-.029,z+.29),
                    (.392,-.154,z+.212),(.289,-.228,z+.163)],steel,iron,.023)
    shell(shin,[(.151,-.171,.812),(.275,-.19,.241),(.407,-.164,.817),
                (.275,-.264,.915)],steel,gold,.042)
    quill(shin,(.275,-.263,.796),(.275,-.209,.291),.047,.035,blue)
    quill(shin,(.275,-.286,.785),(.275,-.252,.549),.018,.012,jade)
    # Fluted sabaton lames. A separate flattened toe cap preserves the sole plane.
    for i in range(3):
        y=-.105-.085*i
        z=.267-.031*i
        shell(foot,[(.117,y,z-.111),(.275,y-.108,z-.014),(.433,y,z-.111),
                    (.405,y+.066,z-.052),(.275,y+.047,z+.022),(.145,y+.066,z-.052)],
              steel,iron if i!=0 else gold,.028)
    loft(toe,.275*side,-.367,[(.023,.147,.108),(.042,.154,.117),
                              (.092,.156,.118),(.132,.129,.099),(.165,.043,.069)],
         [black,blue,iron,steel],12,False)
    quill(toe,(.275,-.394,.168),(.275,-.49,.063),.042,.017,iron)
    bead(foot,.425*side,-.048,.147,.049,gold,.056,.056)
    bead(foot,.448*side,-.049,.146,.036,blue,.038,.038)
for limb_side in (-1,1):
    warden_limb(limb_side)

# Flexible arming suit and mantle hinges under the separate hard shells.
def seam(a,c,origin,at,w,h,length):
 x,y,z=origin
 profile=[];ks=[]
 for i in range(13):
  f=i/12;r=.88+.095*cos(pi*f*2)+.017*cos(12*pi*f)
  profile.append((z+(f-.5)*length,w*r,h*r))
  ks.append({a:f,c:1-f})
 loft(ks,x,y,profile,at,24)
for side in [-1,1]:
 tag=str(side)
 seam('Arm'+tag,'Elbow'+tag,(side*.639,0,2.155),black,.137,.138,.377)
 seam('Hip'+tag,'Knee'+tag,(side*.275,-.07,.969),blue,.149,.153,.386)
 seam('Clavicle'+tag,'Arm'+tag,(side*.571,0,2.698),black,.177,.191,.385)
 seam('Body','Hip'+tag,(side*.254,0,1.72),black,.179,.158,.339)
seam('Neck','Chest',(0,-.023,2.92),blue,.153,.133,.299)
seam('Chest','Spine',(0,0,2.367),black,.345,.224,.398)
seam('Spine','Body',(0,0,2.082),black,.303,.195,.316)
# Dense basal ridges under the jaw catch a thin silver rim on the sides.
for side in [-1,1]:
 plate('Neck',[(side*.026,-.148,2.894),(side*.135,-.112,3.078),(side*.185,-.061,3.055),(side*.184,-.113,2.884)],blue,steel)
 plate('Chest',[(0,-.364,2.734),(side*.257,-.303,2.861),(side*.334,-.194,3.061),(side*.172,-.232,2.958)],blue,iron,.031)
 for i in range(3):
  bar('Chest',(side*(.179+i*.049),-.341+i*.018,2.798+i*.021),(side*(.243+i*.046),-.302+i*.028,2.847+i*.044),.011,edge,.007)


# A heavy reliquary. A floating soul is visible between the four blunt striking jaws.
bone('Mace',(0,0,0),(0,0,1),'Root')
bone('Bell',(0,0,1.94),(0,0,2.57),'Mace')
bone('Impact',(0,0,2.13),(0,0,2.3),'Bell')
k='Mace'
loft(k,0,0,[(-.658,.016,.016),(-.524,.108,.108),(-.458,.08,.08),(.666,.067,.067),(1.36,.092,.092),(1.565,.186,.186)],[gold,iron,leather,blue,gold],12,False)
for i in range(14):
 z=-.421+i*.079
 band(k,0,0,z,.078,.078,.017,blue if i%4 else gold)
for i in range(4):
 T=M.Rotation(pi*i/2,4,'Z')
 spear(k,(0,-.071,1.448),(0,-.083,.682),.059,.045,steel)
 bar(k,(0,-.101,.866),(0,-.116,1.338),.011,jade)
T=M.Identity(4)
k='Bell'
loft(k,0,0,[(1.34,.082,.082),(1.475,.264,.264),(1.594,.336,.336),(1.706,.271,.271),(1.781,.16,.16)],[blue,gold,steel,iron],8,False)
loft(k,0,0,[(2.308,.183,.183),(2.373,.361,.361),(2.498,.386,.386),(2.547,.266,.266),(2.59,.121,.121)],[gold,blue,iron,gold],8,False)
bead(k,0,0,2.043,.24,jade,.24,.318,24)
for i in range(4):
 T=M.Rotation(pi*i/2,4,'Z')
 halo(k,(0,-.262,2.057),.181,.027,blue,32)
 for j in (-1,1):
  # Overlapping stepped cheeks, two reliefs and a raised striking edge on each jaw.
  outline=[(.161,1.521),(.36,1.475),(.482,1.638),(.422,1.87),(.39,2.087),(.517,2.421),(.452,2.563),(.229,2.481),(.222,2.31),(.284,2.086),(.251,1.84)]
  pts=[(j*x,-x*.73-.028,z) for x,z in outline]
  plate(k,pts,steel,gold,.055)
  spear(k,(j*.414,-.376,2.449),(j*.314,-.324,1.803),.073,.068,blue,edge)
  spear(k,(j*.437,-.353,1.63),(j*.316,-.332,1.916),.066,.046,iron)
  for z in (1.61,2.439):bead(k,j*.43,-.394,z,.033,edge)
 T=M.Rotation(pi*i/2+pi/4,4,'Z')
 loft(k,0,0,[(1.469,.079,.091,0,-.39),(1.601,.133,.123,0,-.506),(1.908,.092,.076,0,-.417),(2.099,.086,.083,0,-.418),(2.416,.143,.122,0,-.524),(2.56,.102,.079,0,-.478)],[gold,blue,steel,blue,iron],8,False)
 diamond(k,0,-.551,2.278,.091,.204,gold)
 diamond(k,0,-.599,2.278,.049,.134,soul)
T=M.Identity(4)

# Hooked corner teeth, vented outer rails and split core.
for i in range(4):
 T=M.Rotation(pi*i/2+pi/4,4,'Z')
 for j in range(3):
  z=1.822+j*.119
  plate(k,[(-.091,-.529,z+.06),(0,-.586,z-.056),(.091,-.529,z+.06),(0,-.512,z+.166)],steel,iron)
 spear(k,(0,-.52,2.328),(0,-.624,2.723),.106,.082,iron,gold)
 spear(k,(0,-.507,1.688),(0,-.531,1.307),.092,.075,steel,edge)
 for z in [1.661,2.416]:
  bead(k,0,-.636,z,.044,gold)
 T=M.Rotation(pi*i/2,4,'Z')
 for j in (-1,1):
  bar(k,(j*.19,-.319,1.641),(j*.21,-.362,1.953),.034,iron,.013)
  bar(k,(j*.216,-.352,2.216),(j*.179,-.331,2.437),.024,edge,.049)
  pipe(k,[(j*.237,-.342,2.38),(j*.325,-.348,2.464),(j*.401,-.415,2.422)],.016,gold)
 halo(k,(0,-.299,2.061),.229,.013,gold,32)
 diamond(k,0,-.309,2.064,.073,.164,soul)
 diamond(k,0,-.348,2.064,.021,.089,black)
T=M.Identity(4)
loft(k,0,0,[(2.525,.162,.162),(2.631,.117,.117),(2.808,.007,.007)],[gold,iron],8,False)


# Horned sallet. The hooked jaw hangs from the belt by a short chain.
k='Visor';bone(k,(0,0,0),(0,0,.4),'Root')
loft(k,0,0,[(-.274,.162,.201),(-.154,.219,.257),(.011,.248,.263),(.119,.249,.277),(.25,.211,.236),(.321,.147,.162),(.369,.052,.071)],[blue,steel,black,steel,steel,iron],28)
for side in [-1,1]:
 sg=side
 def mask(p):return [(sg*x,y,z) for x,y,z in p]
 plate(k,mask([(0,-.322,.039),(.246,-.173,.112),(.264,-.102,.209),(.154,-.201,.286),(0,-.293,.204)]),steel,gold,.04)
 plate(k,mask([(0,-.329,-.283),(.182,-.212,-.214),(.253,-.108,.062),(.089,-.281,-.011),(0,-.317,-.046)]),blue,iron,.061)
 plate(k,mask([(.018,-.309,.021),(.202,-.203,.078),(.168,-.263,.02),(.041,-.32,-.012)]),black,black,.005)
 bar(k,(side*.046,-.324,.007),(side*.162,-.256,.051),.011,soul,.002)
 for i in range(3):
  bar(k,(side*(.053+.039*i),-.363+i*.018,-.169+.018*i),(side*(.085+.043*i),-.349+i*.023,-.04+.018*i),.01,black,.006)
 for i in range(3):
  spear(k,(side*.202,.034,-.119+i*.067),(side*(.281+.031*i),.194,.107+i*.121),.077,.068,steel,gold)
 bead(k,side*.249,-.079,.096,.037,gold)
spear(k,(0,-.298,.156),(0,-.386,-.31),.05,.053,steel,gold)
spear(k,(0,-.303,.081),(0,.016,.425),.073,.065,iron,gold)
diamond(k,0,-.337,.168,.036,.069,jade,edge)
T=M.Identity(4)


bone('Eclipse',(0,.625,2.91),(0,.625,3.24),'Chest')
for i in (-1,1):
 bone('Mantle'+str(i),(.47*i,.196,2.66),(.83*i,.35,2.822),'Chest')
 bone('Infernal'+str(i),(.15*i,0,3.357),(.32*i,.03,3.55),'Helm')
# Lamellar back with a protected pivot and paired hooked lames framing the spine.
T=M.Rotation(pi,4,'Z')
for i in (-1,1):
 for j in range(3):
  z=2.52+j*.126;u=.392+j*.127
  plate('Cape',[(i*.028,-.522,z-.12),(i*.356,-.491,z-.049),(i*u,-.335,z+.21),(i*.231,-.498,z+.115)],steel,iron if j else gold,.066)
  spear('Cape',(i*.101,-.528,z-.054),(i*u,-.387,z+.202),.034,.04,gold)
 for j in range(8):
  z=2.448-.184*j;u=.365+.021*j;k=('Cape','CapeMid','CapeEnd')[(j+1)//3]
  plate(k,[(i*(u-.233),-.501,z+.123),(i*(u-.056),-.544,z-.182),(i*(u+.148),-.364,z-.037),(i*(u+.09),-.391,z+.164)],blue if j%2 else steel,iron,.043)
  spear(k,(i*(u-.038),-.523,z+.013),(i*(u+.108),-.402,z-.281),.057,.052,blue,edge)
  bead(k,i*(u-.093),-.564,z-.037,.018,gold)
 for j in range(3):
  z=.416+.137*j
  plate('Knee'+str(-i),[(.275*i,.139,z-.086),(.405*i,.091,z+.07),(.275*i,.182,z+.127),(.145*i,.09,z+.07)],blue,iron)
seal('Cape',0,-.581,2.657,.161)
T=M.Identity(4)
for j in range(12):
 T=M.Rotation(j*pi/6,4,'Z')
 spear('Bell',(0,-.233,2.505),(0,-.037,2.725),.052,.029,steel,iron)
 bead('Bell',0,-.233,2.552,.02,edge)
T=M.Identity(4)


if mog:
 k='Eclipse';center=V((0,.767,2.91))
 for radius,r,c in [(1.018,.014,fire),(1.068,.032,edge),(1.125,.044,blue),(1.163,.019,gold),(1.214,.008,soul)]:halo(k,center,radius,r,c,96)
 for i in range(48):
  t=i*pi/24;v=X*sin(t)+Z*cos(t);u=Z*sin(t)-X*cos(t)
  p=center+v*1.124
  for sign in (-1,1):
   q=p+Y*.048*sign
   bar(k,q-u*.031-v*.031,q+v*.031,.009,edge)
   if not i%2:bar(k,q+v*.031,q+u*.031-v*.031,.009,edge)
  if i%3==0:
   length=.42 if i%12==0 else .239 if i%6==0 else .134
   spear(k,p,p+v*length,.054,.041,gold,iron)
   bead(k,*p,.045,soul)
  else:bar(k,p+v*.037,p+v*.143,.019,edge,.001)
 for i in [-1,1]:
  for j in range(5):
   k='Mantle'+str(i)
   base=V((.32*i,.292,2.594-j*.093))
   end=V((i*(1.58+.086*j),.449,3.757-.481*j-(.395-.086*j if i<0 else 0)))
   v=end-base;u=V((v.z,0,-v.x)).normalized()
   rows=[]
   for f,w in [(0,.053),(.29,.169),(.486,.189),(.531,.193),(.693,.136),(.762,.14),(.84,.103),(.994,.004)]:
    p=base+f*v-Z*.30*sin(f*pi)
    rows.append([p+w*(u*cos(t*pi/4)+Y*.65*sin(t*pi/4)) for t in range(8)])
   rings(k,rows,[blue,steel,gold,blue,gold,iron,edge],False)
   for sg in [-1,1]:
    p=base-Y*.127*sg
    pipe(k,[p+v*f-Z*.30*sin(f*pi) for f in (.28,.41,.54,.66,.78)],.013,soul)
    spear(k,p+v*.45-Z*.29,p+v*.81-Z*.289+u*.085,.067,.038,steel,gold)
  k='Infernal'+str(i)
  rows=[]
  for x,y,z,w in [(.148,.01,3.34,.092),(.224,.051,3.446,.11),(.264,.051,3.494,.104),(.336,.102,3.592,.071),(.355,.128,3.729,.052),(.323,.186,3.91,.001)]:
   rows.append([(x*i+w*cos(t*pi/6),y+w*sin(t*pi/6),z) for t in range(12)])
  rings(k,rows,[blue,gold,steel,iron,edge],False)



mesh=b.data.meshes.new('Cathedral iron');mesh.from_pydata(verts,[],faces);mesh.update()
obj=b.data.objects.new('Crick',mesh);s.collection.objects.link(obj)
mesh.polygons.foreach_set('use_smooth',np.array(smooth,dtype=bool))
attr=mesh.color_attributes.new(name='Color',domain='CORNER',type='FLOAT_COLOR')
counts=np.array([len(f) for f in faces])
arr=np.ones((len(mesh.loops),4),dtype='f');arr[:,:3]=np.repeat(colors,counts,axis=0)
arr[:,3]=1-np.array([1 if c==soul or c==fire else 0 for c in colors]).repeat(counts)
attr.data.foreach_set('color',arr.ravel())
uv=mesh.uv_layers.new(name='Plate');v=np.array(verts)
norm=np.array([tuple(f.normal) for f in mesh.polygons])
idx=np.repeat(np.abs(norm).argmax(1),counts)
vs=v[np.array([j for f in faces for j in f])]
uv.data.foreach_set('uv',np.column_stack([vs[np.arange(len(vs)),(idx+i)%3] for i in [1,2]]).astype('f').ravel()*2.3)
mat=b.data.materials.new('Votive steel');mat.use_nodes=True;tree=mat.node_tree;nodes=tree.nodes
col=nodes.new('ShaderNodeVertexColor');col.layer_name='Color'
tex=nodes.new('ShaderNodeTexImage');tex.image=b.data.images.load(str(root/'Forged.png'));tex.image.pack()
mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
tree.links.new(col.outputs[0],mix.inputs[1]);tree.links.new(tex.outputs[0],mix.inputs[2])
p=nodes.get('Principled BSDF');tree.links.new(mix.outputs[0],p.inputs['Base Color']);p.inputs['Metallic'].default_value=.53;p.inputs['Roughness'].default_value=.336
glow=nodes.new('ShaderNodeMath');glow.operation='SUBTRACT';glow.inputs[0].default_value=1
tree.links.new(col.outputs[1],glow.inputs[1]);tree.links.new(glow.outputs[0],p.inputs['Emission Strength']);tree.links.new(col.outputs[0],p.inputs['Emission Color'])
mesh.materials.append(mat)
data=b.data.armatures.new('Crick');rig=b.data.objects.new('Regalia',data);s.collection.objects.link(rig)
b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT')
for k,(h,t,parent) in bones.items():
 j=data.edit_bones.new(k);j.head=h;j.tail=t
 if parent:j.parent=data.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT')
for k in bones:obj.vertex_groups.new(name=k)
for (k,w),indices in groups.items():obj.vertex_groups[k].add(indices,w,'REPLACE')
obj.parent=rig;obj.modifiers.new('Armour','ARMATURE').object=rig
assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in mesh.vertices)
print(len(verts),len(faces),len(bones),flush=True)
exec((root/'movement.py').read_text())


