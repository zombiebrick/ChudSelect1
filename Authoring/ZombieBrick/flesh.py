"""Alley Cat anatomical relief and spill. Executed in build.py's modelling scope.

Folds, eye wells, tooth crowns, ribs and muscle relief belong to the surface.
Paint is registered in the frontal elevation at rest. Positive Z is up.
"""
def make_anatomy():
 from math import exp, sqrt
 def bump(x,w):
  return exp(-(x/w)**2)
 def smooth(v):
  v=max(0,min(1,v))
  return v*v*(3-2*v)
 def loft(n,profile,steps,c,fn):
  # Profile interpolation keeps folds in a single skin rather than piling
  # separate cheek, tooth, muscle or rib meshes on a sphere.
  rows=[]
  for j in range(len(profile)-1):
   p0,p1,p2,p3=[profile[min(len(profile)-1,max(0,j+i))] for i in (-1,0,1,2)]
   count=max(1,round((p2[0]-p1[0])/.021))
   for k in range(count+int(j+2==len(profile))):
    u=k/count
    z,rx,cy,ry=[b+.5*u*(d-a+u*(2*a-5*b+4*d-e+u*(3*b-a-3*d+e))) for a,b,d,e in zip(p0,p1,p2,p3)]
    row=[]
    for i in range(steps):
     angle=tau*i/steps+pi/2
     x,y=rx*cos(angle),cy+ry*sin(angle)
     row.append(fn(x,y,z,smooth(-sin(angle)*1.42)))
    rows.append(row)
  grid(n,rows,c)
 # 1. Cranium tapers into the maxilla with an undercut behind the jaw.
 def skull(x,y,z,f):
  a=abs(x)
  # 2. One raised brow and a smaller receding socket on the other side.
  eyeZ=1.692 if x<0 else 1.68
  d=sqrt(((a-.139)/(.119 if x<0 else .089))**2+((z-eyeZ)/(.092 if x<0 else .074))**2)
  y+=f*(.072*bump(d,1.05)-.026*bump(d-1.24,.29))
  y-=f*(.082*bump(a-.128,.103)*bump(z-1.87+.48*a,.044)+.018*bump(z-1.912+.24*a,.017))
  y+=f*.017*bump(a-.038,.014)*bump(z-1.813,.062)
  # 3. Hollowed nose bridge and split cheekbone.
  y-=f*(.031*bump(x,.036)*bump(z-1.685,.078)+.038*bump(x,.058)*bump(z-1.639,.036))
  y+=f*(.025*bump(a-.034,.016)*bump(z-1.626,.017))
  y-=f*.058*bump(a-.223,.057)*bump(z-1.57,.073)
  y+=f*.025*bump(a-.206+1.23*(z-1.544),.018)*bump(z-1.55,.06)
  # 4. Arcade of teeth cut directly into the muzzle and projected paint.
  crown=1.53-.9*x*x
  y-=f*(.018+.007*cos(x*114))*bump(z-crown,.027)
  y+=f*.022*bump(z-crown-.02,.019)*bump(a-.153,.031)
  z+=f*smooth((1.57-z)/.074)*(.033-.076*smooth(a/.226)-.008*cos(x*114))
  return x,max(-.395,y),z
 loft('Head',[(1.488,.012,-.165,.01),(1.495,.183,-.154,.175),(1.51,.235,-.12,.24),
  (1.559,.274,-.084,.282),(1.621,.34,-.053,.294),(1.73,.365,-.038,.315),
  (1.844,.338,-.03,.285),(1.94,.239,-.019,.202),(1.984,.126,-.016,.11),
  (1.996,.002,-.016,.002)],68,0,skull)
 # 5. Interior shadow panel inside the hood. Keep the receding jaw and
 # temple silhouettes framed by lining when viewed from either side.
 hood=[]
 for j in range(5):
  t=(.002,.45,.75,.92,1.)[j]
  hood.append([(.42*t*cos(i*tau/32),.07-.29*t*t,1.655+.388*t*sin(i*tau/32)) for i in range(32)])
 grid('Head',hood,(2072,283,2266,478),True,True)
 # Dark deep oral cavity underneath the moving lower teeth.
 orb('Head',(0,-.204,1.46),(.203,.093,.119),4,20,8)
 def chin(x,y,z,f):
  y-=f*(.016+.009*cos(x*132))*bump(z-1.48,.031)
  y-=f*.021*bump(z-1.43,.016)
  z+=f*(-.01-.042*smooth(abs(x)/.19)-.007*cos(x*132))*smooth((z-1.407)/.076)
  return x,y,z
 loft('Jaw',[(1.323,.004,-.246,.004),(1.342,.116,-.237,.093),(1.391,.197,-.222,.139),
             (1.437,.213,-.213,.157),(1.478,.155,-.235,.117),(1.495,.085,-.229,.084),
             (1.499,.006,-.21,.006)],46,1,chin)
 # Tongue and taut saliva threads follow the jaw inside the dark cavity.
 orb('Jaw',(.008,-.28,1.456),(.099,.05,.026),(2350,360,2428,417),14,6)
 for sign in (-1,1):
  for i in range(2):
   xx=sign*(.145+.014*i)
   cord('Jaw',[(xx,-.293,1.515),(xx*1.06,-.303,1.466),(xx*.99,-.314,1.414)],
        [.006,.002,.006],(2330,359,2410,419),5)
 for side,s in [('R',-1),('L',1)]:
  cord('Jaw',[(s*.116,-.224,1.357),(s*.195,-.186,1.385),(s*.24,-.139,1.472),(s*.226,-.119,1.554)],
       [.059,.059,.045,.024],0,10)
  # Torn corners can move with the mandible. Sample red tissue directly.
  for j in range(3):
   x=s*(.184+.013*j)
   cord('Jaw',[(x,-.257,1.54),(x+s*.022,-.267,1.474),(x+s*.011,-.281,1.424),
               (x+s*.007,-.295,1.39-.024*j),(x-s*.003,-.283,1.357-.024*j)],
        [.013,.011,.005,.009,.001],(2380,347,2430,402),6)
  # 6. A convex amber iris. Register the actual painted stare to a
  # continuous cap so the pupil and limbal ring follow the eye joint.
  eye='Eye'+side
  lid='Lid'+side
  center=V(points[eye]); r=.099 if s<0 else .073
  orb(eye,center,(r,r,r),9 if s<0 else 3,24,14)
  iris=r*(.88 if s<0 else .795)
  def rim(rad,depth):
   return [center+V((rad*cos(tau*i/24),-depth,rad*sin(tau*i/24))) for i in range(24)]
  start=len(mesh[eye][2])
  rows=[]
  for step in (1,.91,.78,.6,.41,.27,.12,.001):
   rad=iris*step
   rows.append(rim(rad,sqrt(r*r-rad*rad)+(.035-.023*step)*r))
  grid(eye,rows,9)
  vs,fs,uv=mesh[eye]
  for k,vi in enumerate(index for face in fs[start//4:] for index in face):
   v=vs[vi]/iris
   uv[start+k]=(1+(1312.6+16*v.x)/2048,.5-(213-11*v.z)/2048)
  orb(eye,center+V((-.202*r,-r*1.003,.223*r)),(.007,.003,.008),8,7,4)
  orb(eye,center+V((.115*r,-r*1.034,.081*r)),(.003,.002,.003),8,6,4)
  # 7. Lids sweep over the eye and its corneal glint at 76 degrees.
  rows=[]
  for j in range(7):
   a=.56+1.01*j/6
   rows.append([center+V((cos(i*tau/22)*cos(a),sin(i*tau/22)*cos(a),sin(a)))*(r+.016) for i in range(22)])
  grid(lid,rows,13)
  cord(lid,rows[0][11:]+rows[0][:1],.005,3,5)
  cord(lid,rows[0][12:21],.0025,6,5)
 # 8. An open thoracic bowl. The left ribs and tapering obliques are
 # relief carved in this loft, painted in the bind pose by the atlas.
 def trunk(x,y,z,f):
  d=((x-.039)/.213)**2+((z-.931)/.217)**2
  y+=f*(.079*bump(d,.98)-.017*bump(d-1.07,.31))
  y-=f*.03*bump(x+.15,.124)*bump(z-1,.17)*(.65+cos((z-.52*x+1.15*x*x-.81)*76))
  y-=f*.021*bump(z-.76-.34*abs(x),.039)
  return x,y,z
 loft('Chest',[(.551,.008,.003,.005),(.568,.187,.006,.145),(.647,.324,.003,.24),
  (.827,.393,0,.304),(.946,.38,0,.29),(1.09,.328,0,.266),(1.176,.289,.012,.205),
  (1.241,.169,.001,.141),(1.305,.115,-.019,.115),(1.436,.098,-.04,.097)],60,5,trunk)
 # 9. Heart apex, paired ventricles and arterial arch. Shoulder of the
 # organ nests into the bowl, leaving the apex free to beat.
 hull('Heart',[(.804,.141,-.264,.004,.004),(.837,.119,-.26,.052,.038),
  (.887,.085,-.264,.101,.069),(.952,.078,-.256,.132,.081),
  (1.011,.072,-.244,.12,.078),(1.049,.063,-.234,.071,.049),(1.068,.051,-.212,.009,.009)],
  5,24,lambda p,a,j:(p[0],p[1]+.014*cos(3*a+.15*j),p[2]))
 cord('Heart',[(.017,-.245,.96),(-.012,-.258,1.055),(-.047,-.237,1.123),(-.068,-.147,1.133)],
      [.045,.05,.028,.016],3,10)
 for i in range(3):
  x=.043*i
  cord('Heart',[(x,-.31,.996),(x+.033,-.332,.952),(x+.035,-.331,.923),(x+.067,-.307,.884)],
       [.009,.005,.003,.0007],3,5)
 # 10. Long overlapping intestinal folds with narrow supporting fascia.
 # Geometry lives in the fully fallen pose. Guts scale hides it in the
 # abdomen at every nonempty armour count.
 def silk(ctrl,radii,c,steps=10):
  pts=[];sizes=[]
  for j in range(len(ctrl)-1):
   a,b,d,e=[V(ctrl[min(len(ctrl)-1,max(0,j+i))]) for i in (-1,0,1,2)]
   for k in range(3+int(j+2==len(ctrl))):
    u=k/3
    pts.append(b+.5*u*(d-a+u*(2*a-5*b+4*d-e+u*(3*b-a-3*d+e))))
    sizes.append(radii[j]*(1-u)+radii[j+1]*u)
  cord('Guts',pts,sizes,c,steps)
 silk([(-.045,-.22,.845),(-.113,-.306,.805),(-.116,-.356,.725),(-.044,-.39,.674),
       (.054,-.41,.709),(.128,-.408,.674),(.102,-.415,.603),(-.071,-.425,.569),
       (-.142,-.412,.524),(-.115,-.388,.467),(-.023,-.387,.439),(.023,-.395,.375),
       (.087,-.381,.362),(.115,-.339,.439),(.093,-.33,.538),(-.052,-.357,.636),
       (-.031,-.363,.748),(.055,-.239,.839)],
       [.034,.048,.05,.046,.044,.038,.039,.038,.045,.041,.04,.035,.032,.026,.022,.032,.04,.04],5,11)
 silk([(-.052,-.25,.793),(-.15,-.315,.732),(-.17,-.353,.628),(-.108,-.383,.583),
       (-.039,-.393,.521),(.045,-.402,.49),(.088,-.38,.559),(.037,-.342,.64),(.102,-.24,.77)],
       [.02,.023,.019,.034,.029,.03,.032,.027,.03],6,9)
 for i in range(5):
  x=-.118+.054*i
  silk([(x,-.263,.79),(x-.034,-.327,.727),(x-.044,-.352,.615),(x-.015,-.376,.49+.045*sin(i*2)),
     (x+.013,-.367,.521+.093*sin(i*2))],[.019,.013,.004,.006,.001],3 if i%2 else 6,5)
 # Anchored membranes and fine vessels crossing the foremost coil.
 for k in range(4):
  x=-.058+.032*k
  silk([(x,-.412,.67+.008*k),(x+.009,-.425,.631),
        (x-.013,-.454,.584),(x-.036,-.444,.561)],
        [.009,.003,.005,.001],6 if k%2 else 3,5)
 silk([(-.118,-.405,.735),(-.069,-.427,.677),(-.031,-.434,.671),
       (.053,-.454,.716),(.11,-.441,.692),(.134,-.433,.665)],
      [.002,.005,.003,.002,.004,.001],3,5)
make_anatomy()
