"""The Hall of Five. Artist coordinates are X right, Y up, Z forward."""
from pathlib import Path
import bpy,random,sys
from mathutils import Vector
from math import pi,cos,sin,sqrt
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(1745)
stone,trim,gold,black,glass,silk,wax,fire,tile,blue=range(10)
mats=[]
for name,rgb in zip(('Jade','Ivory','Bronze','Obsidian','Stained glass','Velvet','Wax','Fire','Marble','Enamel'),[(.08,.16,.19),(.34,.44,.49),(.94,.61,.23),(.03,.06,.08),(.1,.82,1),(.64,.04,.04),(.95,.77,.44),(1,.4,.1),(.15,.25,.33),(.1,.36,.54)]):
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
def arch(x,y,z,w,h,side=False):
    def pos(a,b):
        return (x,y+b,z+a) if side else (x+a,y+b,z)
    return [pos(w*k/16,h*sqrt(max(0,1-abs(k/16)**1.48))) for k in range(-16,17)]
def lance(x,z,r,y,h,side=False):
    f=lambda u,v: (x,v,z+u) if side else (x+u,v,z)
    y0=2
    path=arch(x,y,z,r,h,side)
    face(glass,f(-r,y0),f(r,y0),path[-1],path[0])
    for a,b in zip(path,path[1:]):face(glass,f(0,y),a,b)
    mould([f(-r,y0)]+path+[f(r,y0)],.14,trim)
    for sign in [-1,1]:
        mould([f(sign*r*.34,y0),f(sign*r*.34,y+h*.79)],.063,black)
        mould([f(-r,sign*1.41+5.12),f(r,sign*1.41+5.12)],.05,black)
    for i in [-1,0,1]:
        xx,yy,zz=f(i*r*2/3,y-.1)
        mould(arch(xx,yy,zz,r*.33,h*.53,side),.055,gold)
def wheel(x,y,z,r,m,t,n=64):
    mould([(x+r*cos(a*2*pi/n),y+r*sin(a*2*pi/n),z) for a in range(n+1)],t,m)
def column(x,z):
    rod(x,0,z,.62,14,stone,16)
    for k in range(8):
        a=k*pi/4;dx=.62*cos(a);dz=.62*sin(a)
        rod(x+dx,0,z+dz,.17,11.2,trim,8)
        for y in [1.5,7.43,10.8]:
            rod(x+dx,y,z+dz,.20,.088,gold,8)
    for y,r,h,m in [(0,1,.28,black),(.28,.91,.1,trim),(.38,.88,.05,gold),(.43,.84,.78,stone),(1.21,.91,.12,trim),(1.33,.85,.08,gold),(7.6,.86,.13,gold),(7.73,.9,.19,trim),(7.92,.94,.06,gold),(11,.91,.27,trim),(11.27,.99,.09,gold)]:
        rod(x,y,z,r,h,m,12)
def standard(x,z,top,h,w):
    # Woven back and raised border share a pleated hem.
    def pt(u,v,off=0):
        return (x+u*w*.5,top-h*v-.75*v**3*(1-abs(u)),z+(.09+.1*v)*cos(8*u+v*1.8)*min(1,abs(v-.47)*4)+.21*v*v+off)
    for j in range(10):
        for i in range(24):
            a=i/12-1;b=a+1/12
            face(silk,pt(a,j*.1),pt(b,j*.1),pt(b,j*.1+.1),pt(a,j*.1+.1))
    for s in (-.91,.91):
        mould([pt(s,j*.1,-.04) for j in range(11)],.022,gold,4)
    mould([pt(i/12-1,.962,-.04) for i in range(25)],.032,gold,4)
    # Five-point rose over an open lozenge.
    def emblem(r,n=40):
        return [pt(r*cos(k*2*pi/n),.47+r*w*.5/h*sin(k*2*pi/n),-.05) for k in range(n+1)]
    mould(emblem(.65),.032,gold,4)
    mould(emblem(.56,4),.026,gold,4)
    for k in range(10):
        def p(j):
            t=j*pi/5-pi*.5;r=.51 if j%2==0 else .19
            return pt(r*cos(t),.47+r*w*.5/h*sin(t),-.09)
        face(gold,pt(0,.47,-.115),p(k),p(k+1))
    mould([(x-w*.64,top,z),(x+w*.64,top,z)],.065,gold,8)
    for s in [-1,1]: rod(x+s*w*.44,top,z,.019,12,black,5)
group='Nave'
box(0,9,21,25,20,1,black)
box(0,18,8,24,1,32,black)
for s in [-1,1]:
    box(s*10,9,8,.8,18,31,black)
    for z in [0,5,10,15,20]:
        column(s*6,z)
        if z<20:
            for i in [-.28,0,.28]:mould(arch(s*6+i,8,z+2.5,2.5,3.9,True),.15 if i else .24,trim if i else stone)
            lance(s*9.34,z+2.5,2.16,10,4,True)
            box(s*8,.8,z+2.5,3.6,1.6,5,stone)
            box(s*8,1.63,z+2.5,3.65,.11,5,gold)
        if z in [5,15]:
            standard(s*4.34,z-.3,8.15,5.45,1.65)
    for x in [2.42,4.97]:
        column(s*x,19.9)
        spire(s*x,11.38,19.9,.92,4,black)
    lance(s*4.1,19.5,.85,10.7,3.21)
for z in [0,5,10,15,20]:
    for dz,r,m in [(-.41,.1,gold),(-.2,.19,trim),(0,.36,stone),(.39,.13,trim)]:
        mould(arch(0,11.2,z+dz,6,6.6),r,m,9)
    if z<20:
        for s in [-1,1]:
            mould([(x,y,z+2.5+s*x*2.5/6) for x,y,_ in arch(0,11.2,z,6,6.6)],.13,trim)
group='Rose'
cy=10.8
for j in range(120):
    def pt(k,r=3.86):return (r*cos(k*pi/60),cy+r*sin(k*pi/60),18.54)
    face(glass,(0,cy,18.54),pt(j),pt(j+1))
for r,t,m in [(.48,.064,gold),(.79,.11,black),(2.83,.12,black),(2.96,.06,gold),(3.68,.09,gold),(3.9,.22,trim),(4.17,.09,gold),(4.34,.14,stone)]:
    wheel(0,cy,18.29,r,m,t,96)
for j in range(20):
    a=j*pi/10
    wheel(3.32*cos(a),cy+3.32*sin(a),18.32,.34,black,.048,16)
    mould([(r*cos(a),cy+r*sin(a),18.29) for r in [.79,2.83]],.045,black)
    a+=pi/20
    path=[]
    for k in range(33):
        b=k*pi/16;r=1.81+cos(b)*.96
        path.append((r*cos(a)-.249*sin(a)*sin(b),cy+r*sin(a)+.249*cos(a)*sin(b),18.27))
    mould(path,.038,gold if j%2==0 else trim,5)
for x in [-1.41,0,1.41]:lance(x,18.5,.63,5.4,1.39)
group='Choir'
for i in range(7):
    box(0,.12*i,13+i*.46,11.2,.22,1.22,stone)
    box(0,.12*i+.11,12.4+i*.46,11.22,.032,.065,gold)
box(0,.4,17.65,11.2,.82,4,stone)
box(0,1.26,16,3.48,.94,1.23,black)
box(0,1.78,16,3.87,.13,1.42,gold)
for s in [-1,1]:
    for i in range(15):
        x=s*(2.3+i*.20)
        h=1.2+(i%5)*.51
        rod(x,.8,16.82,.1,h,gold)
        spire(x,.8+h,16.82,.1,.35,trim)
    for z in range(1,13,2):
        box(4.66*s,.45,z,2.9,.08,.51,black)
        box(4.66*s,.72,z+.22,2.9,.66,.11,stone)
        box(4.66*s,1.06,z+.22,2.96,.04,.14,gold)
        for dx in [-1.35,1.35]:
            box(4.66*s+dx,.53,z,.11,1.06,.6,stone)
            spire(4.66*s+dx,1.06,z+.22,.13,.38,gold)
group='Lights'
for s in [-1,1]:
    for z in [1,6,11,15]:
        x=s*2.84
        rod(x,0,z,.07,1.75,black)
        for step in [.44,.53,1.17,1.29]:
            spire(x,step,z,.105,.066,gold,10,.084)
        spire(x,0,z,.33,.45,black,8,.11)
        for k in range(5):
            dx=k*.19-.38;h=1.73+.21*(2-abs(k-2))
            mould([(x,1.3,z),(x+dx,1.53,z),(x+dx,h,z)],.038,gold)
            spire(x+dx,h-.055,z,.034,.065,gold,8,.092)
            rod(x+dx,h,z,.047,.31,wax)
            spire(x+dx,h+.31,z,.048,.177,fire)
for k in range(140):
    x=random.choice([-1,1])*random.uniform(2.2,3.14)
    z=random.uniform(-.5,11.4)
    h=random.uniform(.09,.41)
    rod(x,0,z,.061,h,wax,6)
    spire(x,h,z,.042,.13,fire,6)
group='Floor'
face(tile,(-11,0,-9),(-11,0,22),(11,0,22),(11,0,-9))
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
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name('Hall.blend')),compress=True)

import runpy
runpy.run_path(str(Path(__file__).with_name('publish.py')))

