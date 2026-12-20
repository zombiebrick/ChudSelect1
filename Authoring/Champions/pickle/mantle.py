"""Blender groups for a five-part hinged cuirass and sprouting dorsal ruff."""
import bpy,struct,random,math
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(548)
groups=[]
def vertex(v,c,g=0):
    points.append(Vector(v));colors.append((*c,g))
    return len(points)-1
def face(a,b,c):
    tris.append((a,b,c))
def link(a,b,n):
    for j in range(n):
        k=(j+1)%n
        face(a+j,b+j,a+k);face(a+k,b+j,b+k)
def spear(start,end,width,c,n=5,bulb=False,metal=0):
    direction=end-start
    u=direction.normalized().orthogonal().normalized()
    v=u.cross(direction).normalized()
    sections=[(0,.35,.33),(.48,1,.72),(.84,.79,1.18),(1,.14,1.31)] if bulb else [(0,.42,.38),(.35,1,.83),(1,.016,1.34)]
    for i,(t,r,value) in enumerate(sections):
        a=len(points)
        for j in range(n):
            rad=j*math.tau/n
            pt=start+t*direction+(u*math.cos(rad)+v*math.sin(rad))*width*r*rng.uniform(.84,1.08)
            vertex(pt,c*(value*rng.uniform(.73,1.16)),metal)
        if i:link(a-n,a,n)
    for j in range(1,n-1):face(a,a+j,a+j+1)
def finish(name,pivot):
    m=bpy.data.meshes.new(name)
    m.from_pydata([(p.x,-p.z,p.y) for p in points],[],tris)
    m.update()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
    attr=m.color_attributes.new(name="Rind",type="FLOAT_COLOR",domain="POINT")
    for k,c in enumerate(colors):attr.data[k].color=(*c[:3],1)
    groups.append((pivot,[(p,(v.normal.x,v.normal.z,-v.normal.y),c) for p,v,c in zip(points,m.vertices,colors)],tris))
for row,(y,w,z) in enumerate([(.044,.316,-.181),(-.067,.297,-.209),(-.17,.243,-.19),(-.277,.202,-.171),(-.38,.174,-.17)]):
    for side in (-1,1):
        points=[];colors=[];tris=[]
        steel=Vector((.028,.036,.038));brass=Vector((.156,.088,.034))
        for i,(t,d) in enumerate([(1,.046),(.91,.005),(.48,-.024),(.22,-.016),(0,.0)]):
            a=len(points)
            for j,(height,shade) in enumerate([(.08,.4),(.058,1.9),(-.036,.94),(-.061,1.32),(-.077,.65)]):
                x=side*(t*w+.008+.049*(j%2)*(1-t))
                v=Vector((x,y+height+.093*t-.061*(1-t)+rng.uniform(-.017,.017),z+d+.153*t*t))
                vertex(v,(brass if j==3 else steel)*shade,.82)
            if i:
                for j in range(4):
                    quad=[a-5+j,a-4+j,a+1+j,a+j]
                    if side>0:quad.reverse()
                    face(*quad[:3]);face(quad[2],quad[3],quad[0])
        stud=Vector((side*w*.76,y+.054,z+.072))
        spear(stud,stud+Vector((0,0,-.042)),.025,brass,5,True,.91)
        finish('Plate %s %s'%(row,side),(side*w,y,z+.15))
    points=[];colors=[];tris=[]
    pivot=Vector((0,y,z+.067))
    R=rng.uniform
    def tendon(path,radius,color):
        v=Vector((0,1,0))
        for i,p in enumerate(path):
            axis=(path[min(len(path)-1,i+1)]-path[max(i-1,0)]).normalized()
            u=axis.cross(v).normalized()
            v=u.cross(axis).normalized()
            a=len(points)
            t=i/(len(path)-1)
            for j in range(4):
                ang=j*math.tau/4
                spot=p+radius*(.014+(1-t)**1.27)*(u*math.sin(ang)+v*math.cos(ang))
                vertex(spot,color*(.46 if j==2 else R(.91,1.47)))
            if i:link(a-4,a,4)
    for k in (range(-2,3) if row==0 else range(-1,2)):
        scale=(1-.082*row)*R(.8,1.25)
        start=pivot+Vector((.062*k,0,.013*k*k))
        delta=Vector((k*(.27 if row==0 else .42)+R(-.13,.13),.71-.18*row+R(-.18,.17),-R(.56,1.01)))*scale
        wood=Vector((.158,.043,.011))*R(.66,1.23)
        path=[]
        for j in range(8):
            t=j/7
            twist=Vector((math.sin(6*t+row*1.76+k)*.128,math.cos(6*t+k)*.11,-.172))*math.sin(math.pi*t)
            path.append(start+delta*t+twist)
        tendon(path,.126*scale,wood)
        for j in [2,4]:
            direction=Vector((R(-.38,.38),R(-.26,.36),R(-.34,-.14)))*scale
            fork=path[j]+direction
            tendon([path[j],path[j]+direction*.38+Vector((0,.077,0)),fork,fork+Vector((.07,.121,.058))],.051*scale,wood*.81)
        # Clusters sit off centre on the knot, leaving hooked roots visible at the tips.
        for j in range(3 if k%2 else 2):
            axis=Vector((R(-.097,.097),R(-.08,.1),R(-.074,.054)))*scale
            c=Vector((.089,.181,.027)) if j==1 else Vector((.028,.087,.02))
            spear(path[1],path[3]+axis,.112*scale,c,4,True)
        spear(path[2],path[3]+Vector((.021,.08,-.047)),.041*scale,Vector((.36,.15,.012)),4,True)
    finish('Thorn broccoli %s'%row,pivot)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/pickle/ThornMantle.blend'))
with (root/'Assets/ChudSelect/Champions/pickle/Resources/ThornMantle.bytes').open('wb') as f:
    f.write(struct.pack('<ii',len(groups),sum(len(g[1]) for g in groups)))
    for pivot,vertices,tris in groups:
        f.write(struct.pack('<3fi',*pivot,len(vertices)))
        for p,n,c in vertices:f.write(struct.pack('<10f',*p,*n,*c))
        f.write(struct.pack('<i',len(tris)*3))
        for t in tris:f.write(struct.pack('<3i',*t))
print('Mantle triangles',sum(len(g[2]) for g in groups))
