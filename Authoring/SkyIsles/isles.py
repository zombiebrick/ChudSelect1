"""Bells above the sea. Artist coordinates are X right, Y up, Z forward."""
from pathlib import Path
import bpy,random,sys
from mathutils import Vector
from math import pi,cos,sin,sqrt
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(1745)
stone,trim,gold,black,glass,silk,wax,fire,tile,blue,rock,grass,pine,oak,river,falls,foam,clay,birds=range(19)
mats=[]
for name,rgb in zip(('Sandstone','Ivory','Bronze','Obsidian','Stained glass','Velvet','Wax','Fire','Marble','Slate','Basalt','Moss','Pine','Alder','River','Falls','Foam','Scarlet','Swallow','Sky','Autumn','Fir'),[(.69,.54,.39),(.95,.84,.59),(.91,.53,.13),(.05,.03,.09),(.98,.58,.23),(.8,.04,.024),(.88,.76,.67),(1,.39,.14),(.45,.31,.27),(.031,.089,.23),(.15,.12,.21),(.36,.46,.08),(.03,.17,.12),(.8,.29,.045),(.04,.64,.78),(.18,.74,.84),(.94,1,1),(.57,.057,.008),(.04,.04,.1),(.3,.6,.9),(.77,.24,.05),(.05,.2,.09)]):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);mats.append(m)
parts={}
V=Vector
def face(mat,*pts):
    arr=parts.setdefault(group,[])
    arr.append((mat,pts))
def box(x,y,z,a,b,c,m=stone):
    pts=[(x+i*a*.5,y+j*b*.5,z+k*c*.5) for i in [-1,1] for j in [-1,1] for k in [-1,1]]
    for ids in [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]:face(m,*(pts[i] for i in ids))
def spire(x,y,z,r,h,m=gold,n=8,top=0):
    for i in range(n):
        a=i*2*pi/n;b=a+2*pi/n
        c=(x+cos(a)*r,y,z+sin(a)*r);d=(x+cos(b)*r,y,z+sin(b)*r)
        e=(x+cos(b)*top,y+h,z+sin(b)*top);f=(x+cos(a)*top,y+h,z+sin(a)*top)
        if top:face(m,c,d,e,f)
        else:face(m,c,d,e)
def rod(x,y,z,r,h,m=stone,n=10):spire(x,y,z,r,h,m,n,r)
def mould(path,r,m=stone,n=6):
    rows=[]
    for i,pt in enumerate(path):
        d=(V(path[min(i+1,len(path)-1)])-V(path[max(i-1,0)])).normalized()
        a=d.cross(V((0,0,1)) if abs(d.z)<.97 else V((1,0,0))).normalized()
        b=d.cross(a)
        rows.append([tuple(V(pt)+r*(a*cos(k*2*pi/n)+b*sin(k*2*pi/n))) for k in range(n)])
    for a,b in zip(rows,rows[1:]):
        for j in range(n):face(m,a[j-1],b[j-1],b[j],a[j])

R=random.uniform
T=2*pi

def crag(x,y,z,rx,ry,rz,m,n=6):
    ph=R(0,T)
    ring=[];ring2=[]
    for j in range(n):
        a=j*T/n+ph
        b=R(.75,1.29)
        ring.append((x+rx*b*cos(a),y+ry*R(-.5,.17),z+rz*b*sin(a)))
        ring2.append((x+rx*.61*cos(a+.14),y+ry*R(.4,.9),z+rz*.61*sin(a+.14)))
    for j in range(n):
        face(m,ring[j-1],ring[j],ring2[j],ring2[j-1])
        face(m,ring2[j-1],ring2[j],(x+.12*rx,y+ry,z))
        face(m,ring[j-1],ring[j],(x-.19*rx,y-ry,z+.18*rz))

def tree(x,y,z,h):
    angle=R(0,T);lean=R(-.16,.16)
    kind=random.choice([pine,pine,oak])
    foot=(x,y-.06*h,z)
    fork=(x+h*lean*.34,y+.38*h,z+.04*h)
    crown=(x+h*lean,y+.88*h,z+.09*h)
    mould([foot,fork,crown],.034*h,black,5)
    detail=z<11 or (z<32 and h>1.25)
    for i in range(7 if detail else 4):
        a=angle+i*2.4
        v=.32+i*(.081 if detail else .142)
        start=(x+h*lean*v,y+h*v,z+.09*h*v)
        d=h*(1-v)*R(.38,.60)
        end=(start[0]+d*cos(a),start[1]+h*R(.11,.23),start[2]+d*sin(a))
        mould([start,end],.017*h,black,4)
        r=h*R(.124,.223)
        for k in range(6 if detail else 3):
            angle=a+k*2.4
            base=V(end)
            up=V((cos(angle)*.54,R(.18,1.11),sin(angle)*.54)).normalized()*r*R(1.45,2.39)
            wide=V((-sin(angle)*.62+.27,.08,cos(angle)*.5)).normalized()*up.length*.52
            face(20 if kind==oak else 21,base-wide,base+wide,base+wide+up,base-wide+up)
            if k<2:mould([end,tuple(base+up*.45)],h*.009,black,3)
    for a in [0,1.2,2.2,3.8]:
        dx=.16*h*cos(a);dz=.16*h*sin(a)
        face(20 if kind==oak else 21,(crown[0]-dx,crown[1]-.11*h,crown[2]-dz),(crown[0]+dx,crown[1]-.11*h,crown[2]+dz),(crown[0]+dx,crown[1]+.21*h,crown[2]+dz),(crown[0]-dx,crown[1]+.21*h,crown[2]-dz))

def island(x,y,z,r,trees=30):
    n=69 if z<32 else 26
    ph=R(0,T)
    def edge(i,j):
        a=T*i/n
        rr=r*(1+.054*sin(7*a+ph)+.047*cos(3*a+ph)+.048*sin(34*a+ph))
        rr*=[1,1.004,.961,.995,.87,.9,.73,.63,.49,.31,.174,.036][j]+.064*cos(13*a+j*.4)
        h=y-r*([0,.036,.097,.135,.269,.321,.57,.62,.8,.96,1.13,1.21][j]+.014*sin(21*a+j)+j*.012*sin(11*a))
        return x+rr*cos(a),h,z+rr*sin(a)
    for i in range(n):
        face(grass,(x,y,z),edge(i,0),edge(i+1,0))
        for j in range(11):
            a,b,c,d=edge(i,j),edge(i+1,j),edge(i+1,j+1),edge(i,j+1)
            m=grass if j==0 else rock
            face(m,a,b,d);face(m,b,c,d)
        xx,yy,zz=edge(i,1)
        if z<32 and zz<z:
            for j in [1,3,5,6]:
                ax,ay,az=edge(i,j)
                crag(ax,ay,az,.071*r,r*R(.05,.19),.069*r,rock,5)
            crag(xx,yy+.021*r,zz,.053*r,.042*r,.046*r,grass,5)
            for j in range(3):
                ax=xx+R(-.23,.23)
                face(pine,(ax,yy,zz),(ax+.12,yy,zz),(ax+.06,yy-R(.11,.94),zz-.27))
        if i%6==1:
            crag(x+1.18*(xx-x),y-r*R(.34,1.33),z+1.16*(zz-z),.018*r,.037*r,.021*r,rock,5)
        if z<32 and zz<z:
            rng=random.Random(117*i+int(z*113))
            for j in range(9):
                bx,by,bz=edge(i,rng.choice([0,0,1,2,4,6]))
                bx+=rng.uniform(-.38,.38)
                bz-=rng.uniform(.06,.38)
                s=rng.uniform(.22,.73)
                rise=s*(1.52 if j%3 else -1.92)
                face(20,(bx-s,by,bz),(bx+s,by,bz),(bx+s,by+rise,bz-.37),(bx-s,by+rise,bz-.37))
    for i in range(trees):
        a=R(0,T); d=r*R(.62,.91)
        if sin(a)<-.61: continue
        tree(x+cos(a)*d,y-.026*r,z+sin(a)*d,r*R(.14,.429))

def waterfall(x,y,z,r,dx,w):
    rim=z-r*sqrt(1-(dx/r)**2)-r*.128
    xx=x+dx
    box(xx,y+.052,(z+rim)/2,w,.069,z-rim,river)
    n=30
    def strand(i,j):
        t=j/20; a=i/n
        return (xx+(a-.5)*w*(1+.46*t)+.11*sin(a*32+t*13)*t+.044*sin(12*t+a*41),
            y+.09-(r*1.95+1.17*sin(a*30)+.63*cos(a*19))*t*t,
            rim-r*(.38*t+.069*sin(t*3))+.118*cos(a*27)+.067*sin(a*53-t*7))
    for i in range(n):
        for j in range(20):
            if abs(i-n*.5)>n*.39 and j>R(3,17): continue
            face(falls,strand(i,j),strand(i+1,j),strand(i+1,j+1),strand(i,j+1))
        for j in [0,1,2]:
            p=strand(i,j)
            crag(p[0],p[1],p[2],.089,.081,.121,foam,5)
        for j in range(7):
            p=strand(i,R(1,17))
            h=R(.05,.43)
            xx1=p[0]+R(-.19,.19)
            face(foam,(xx1,p[1],p[2]-.23),(xx1+.028,p[1],p[2]-.23),(xx1,p[1]-h,p[2]-.23))
    for side in [-1,1]:
        for j in range(7):
            crag(xx+side*w*R(.51,.83),y+.063,rim+R(.18,1.46),.23,.21,.34,rock)
    
def cross(x,y,z,h):
    box(x,y+h*.5,z,h*.104,h,h*.12,gold)
    box(x,y+h*.67,z,h*.61,h*.105,h*.12,gold)
    for dx in [-.32,.32]:
        box(x+h*dx,y+h*.67,z,h*.11,h*.19,h*.126,gold)
    box(x,y+h,z,h*.196,h*.104,h*.126,gold)

def tower(x,y,z,r,h,roof=blue,church=False):
    rod(x,y,z,r,h,stone,10)
    for u,s,m in [(0,1.17,tile),(.09,1.09,trim),(.63,1.05,trim),(.86,1.12,tile),(.88,1.16,trim),(.96,1.19,gold)]:
        rod(x,y+h*u,z,r*s,.042*h,m)
    if z<34:
        for u,q in [(.18,1.13),(.224,1.12),(.61,1.18),(.84,1.13)]:
            rod(x,y+h*u,z,r*q,h*.018,trim)
            rod(x,y+h*(u+.018),z,r*q,h*.009,gold)
        for i in range(10):
            a=i*T/10
            dx=x+cos(a)*r;dz=z+sin(a)*r
            rod(dx,y,dz,r*.087,h*.89,trim,5)
            spire(dx,y+h*.592,dz,r*.106,.38,blue,5)
            rod(x+cos(a)*r*1.1,y+h*.61,z+sin(a)*r*1.1,.029,.33,stone,5)
            spire(x+cos(a)*r*1.1,y+h*.61+.33,z+sin(a)*r*1.1,.066,.16,gold,5)
            mould([(x+cos(a)*r*1.19,y+h+r*.33,z+sin(a)*r*1.19),
                   (x+cos(a)*r*.855,y+h+r*.62,z+sin(a)*r*.855),
                   (x,y+h+r*2.73,z)],r*.022,gold,4)
    for i in range(10):
        a=(i+.5)*T/10
        def pt(d,q,b):
            return (x+cos(a)*d-sin(a)*b,y+h*q,z+sin(a)*d+cos(a)*b)
        for v in [.32,.69]:
            for f,m,d in [(1,black,.955),(.62,glass,.961)]:
                k=r*.114*f
                face(m,pt(d*r,v,-k),pt(d*r,v,k),pt(d*r,v+.112,k),pt(d*r,v+.112,-k))
                face(m,pt(d*r,v+.112,-k),pt(d*r,v+.112,k),pt(d*r,v+.149,0))
        if i%2==0:
            spire(*pt(r,.934,0),r*.21,r*.91,roof)
    crown=y+h
    spire(x,crown,z,1.31*r,r*.59,roof,10,r*.83)
    spire(x,crown+.59*r,z,.83*r,r*2.12,roof,10)
    spire(x,crown+2.35*r,z,.16*r,r*.45,gold)
    if church: cross(x,crown+2.71*r,z,1.26*r)
    else:
        rod(x,crown+2.51*r,z,.031*r,1.36*r,gold)
        face(silk,(x,crown+3.25*r,z),(x,crown+3.91*r,z),(x+1.56*r,crown+3.43*r,z))

def basilica(x,y,z):
    box(x,y+1.94,z,4.5,3.9,5.4,trim)
    for a in [-1,1]:
        face(blue,(x,y+5.89,z-2.94),(x,y+5.89,z+2.94),(x+a*2.56,y+3.74,z+2.94),(x+a*2.56,y+3.74,z-2.94))
        face(stone,(x,y+5.89,z+2.7*a),(x-2.3,y+3.82,z+2.7*a),(x+2.3,y+3.82,z+2.7*a))
        tower(x+2*a,y,z-2.44,.619,5.35,blue,True)
        for j in range(5):
            box(x+a*2.28,y+1.79,z-1.86+j*1.12,.35,3.58,.29,stone)
            spire(x+a*2.28,y+3.58,z-1.86+j*1.12,.23,.68,gold)
    for j in range(9):
        box(x,y+.045*j,z-4.62+j*.21,2.55,.081,.29,trim)
    for sign in [-1,1]:
        for dx in [.97,1.37]:
            rod(x+sign*dx,y,z-2.93,.073,3.64,stone)
            spire(x+sign*dx,y+3.64,z-2.93,.127,.67,gold)
        for j in range(4):
            dz=z-1.71+j*1.15
            mould([(x+sign*2.26,y+3.33,dz),(x+sign*2.87,y+2.42,dz),(x+sign*3.41,y+2.19,dz)],.103,trim)
            rod(x+sign*3.41,y,dz,.144,2.39,stone)
            spire(x+sign*3.41,y+2.39,dz,.203,.78,blue)
        tower(x+sign*2.07,y,z+2,.48,4.81,blue,True)
    cross(x,y+5.82,z-2.9,.94)
    tower(x,y,z+1.26,.84,6.51,blue,True)
    box(x,y+1,z-2.72,1.26,2,.09,black)
    for r in [.84,1.01]:
        mould([(x+r*cos(T*j/40),y+3.49+r*sin(T*j/40),z-2.83) for j in range(41)],.049,gold)
    def rosette(cx,cy,r,depth,count):
        def point(a):return (cx+r*cos(a),cy+r*sin(a),z-depth)
        for i in range(count):
            a=i*T/count
            face(glass if i%2 else silk,point(a),point(a+T/count),(cx,cy,z-depth))
        mould([point(i*T/count) for i in range(count+1)],.032,gold,5)
    for i in range(32):
        a=i*T/32
        face(blue,(x+.93*cos(a),y+3.49+.93*sin(a),z-2.74),(x+.93*cos(a+T/32),y+3.49+.93*sin(a+T/32),z-2.74),(x,y+3.49,z-2.74))
    for i in range(10):
        rosette(x+.62*cos(i*T/10),y+3.49+.62*sin(i*T/10),.161,2.79,10)
    rosette(x,y+3.49,.33,2.84,16)
    for sign in [-1,1]:
        mould([(x+sign*.77,y,z-2.85),(x+sign*.77,y+1.7,z-2.85),(x,y+2.45,z-2.85)],.12,tile)

def castle(x,y,z):
    box(x,y+2.19,z,7.5,4.41,4.84,stone)
    for i in range(14):
        dx=i*.55-3.55
        box(x+dx,y+4.52,z-2.42,.36,.33,.37,trim)
        box(x+dx,y+3.22,z-2.45,.11,.46,.056,black)
    for a in [-1,1]:
        tower(x+3.56*a,y,z-2.21,.944,4.52,clay)
        tower(x+2.55*a,y,z+1.51,.74,7.93+a*.52,blue)
        tower(x+1.25*a,y,z-2.61,.57,4.74,blue)
    for side in [-1,1]:
        for j in range(6):
            xx=x+side*(1.04+j*.41)
            box(xx,y+2.18,z-2.57,.29,.74,.27,stone)
            box(xx,y+2.59,z-2.63,.38,.12,.35,trim)
            box(xx,y+2.73,z-2.67,.19,.22,.13,gold)
        tower(x+side*4.31,y,z+.61,.51,5.17,blue)
    tower(x,y,z,1.19,7.27,clay)
    box(x,y+1.11,z-2.46,1.52,2.31,.16,black)
    mould([(x-.88,y,z-2.56),(x-.88,y+1.98,z-2.56),(x,y+2.76,z-2.56),(x+.88,y+1.98,z-2.56),(x+.88,y,z-2.56)],.19,trim)

def bridge(x,y,z,endx,endz,n):
    dx=endx-x;dz=endz-z;length=sqrt(dx*dx+dz*dz)
    def pt(t,h,d):
        return x+t*dx-d*dz/length,y+h,z+t*dz+d*dx/length
    for i in range(n):
        spire(*pt(i/n,-.16,0),.43,-3.17,stone,8,.28)
        spire(*pt(i/n,-3.33,0),.28,-.88,blue)
        for side in [-1,1]:
            d=side*.45
            path=[pt((i+j/20)/n,-2.26+1.76*(sin(j*pi/20)**.64),d) for j in range(21)]
            mould(path,.109,trim,5)
            for j in range(20):
                face(stone,path[j],path[j+1],pt((i+(j+1)/20)/n,0,d),pt((i+j/20)/n,0,d))
            for j in range(8):
                rod(*pt((i+j/8)/n,0,d),.041,.47,trim,5)
            rod(*pt(i/n,0,d),.102,.71,tile,7)
            spire(*pt(i/n,.71,d),.156,.52,gold)
    for d in [-.45,.45]:
        for h in [0,.47]:
            mould([pt(0,h,d),pt(1,h,d)],.071,trim,5)
    face(stone,pt(0,0,-.45),pt(0,0,.45),pt(1,0,.45),pt(1,0,-.45))

group='Saint Aurelia'
bridge(10.2,.82,21,-14.5,28,7)
island(12,.81,19,5.83,49)
basilica(10.24,.82,19.37)
waterfall(12,.81,19,5.83,-2.81,1.66)
waterfall(12,.81,19,5.83,-1.67,.41)
group='Sunspire'
island(-15,-.68,26,7.47,59)
castle(-13.84,-.68,26.51)
waterfall(-15,-.68,26,7.47,3.36,2.23)
waterfall(-15,-.68,26,7.47,-2.7,.83)
group='Reaches'
for x,y,z,r in [(26,3,47,4.5),(-9,3,54,4.8),(-29,7,58,6),(36,6,58,7),(13,-3,57,6),(-32,-2,38,5),(3,-8,35,5)]:
    island(x,y,z,r,13)
    tower(x,y,z,.16*r,.86*r,blue,True)
for x,y,z,r in [(-11.2,-.99,6,3.46),(11.6,-2.08,7.17,3.81)]:
    island(x,y,z,r,19)
    for j in range(12):
        tree(x+R(-2,2),y-.13,z+R(-1,1),R(.94,3.44))
group='Swallows'
for i in range(20):
    x=R(-15,17);y=R(3,9.57);z=R(18,39)
    for d in [-1,1]:
        face(birds,(x,y,z),(x,y-.03,z+.21),(x+d*.33,y+.14,z))
# Export editable Blender objects, with each face referencing a named shader group.
for label,faces in parts.items():
    verts=[];inds=[];slots=[]
    for m,pts in faces:
        inds.append(list(range(len(verts),len(verts)+len(pts))))
        verts.extend((x,z,y) for x,y,z in pts)
        slots.append(m)
    mesh=bpy.data.meshes.new(label)
    mesh.from_pydata(verts,[],inds)
    for mat in mats:mesh.materials.append(mat)
    mesh.polygons.foreach_set('material_index',slots)
    obj=bpy.data.objects.new(label,mesh)
    bpy.context.collection.objects.link(obj)
    print('Hall',label,len(verts),len(inds))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name('SkyIsles.blend')),compress=True)

import runpy
runpy.run_path(str(Path(__file__).with_name('publish.py')))
