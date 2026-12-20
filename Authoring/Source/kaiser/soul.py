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
seal('Body',0,-.358,1.922,.103)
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
# A split plated mantle rather than a frontal surcoat.
for i in range(9):
 k=['Cape','CapeMid','CapeEnd'][i//3]
 z=2.65-.19*i
 for side in (-1,1):
  x=side*(.215+.021*i)
  T=M.Rotation(pi,4,'Z')
  plate(k,[(x,-.485,z-.31),(x-.214,-.428,z-.052),(x-.197,-.413,z+.21),(x+.197,-.413,z+.21),(x+.214,-.428,z-.052)],blue if i%3 else steel,gold if i%3==0 else iron,.042)
  T=M.Identity(4)


