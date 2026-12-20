"""Fallow Court. Blender 5.3.1. Editable closed meshes and grouped foliage."""
import bpy, random, json, bmesh
from pathlib import Path
from math import pi,tau,sin,cos
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
here=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
rng=random.Random(1721)
R=rng.uniform
pick=rng.choice
up=Vector((0,0,1))
def xy(a,r,z=0): return Vector((r*cos(a),r*sin(a),z))
def color(c): return tuple(int(c[i:i+2],16)/255 for i in (0,2,4))+(1,)
V=[];F=[];C=[]
def polygon(ids,c):
    F.append(tuple(ids))
    C.extend([color(c)]*len(F[-1]))
def tube(rows,c):
    n=len(rows[0]); start=len(V)
    for row in rows: V.extend(row)
    polygon(reversed(range(start,start+n)),c)
    for k in range(len(rows)-1):
        for i in range(n):
            a=start+k*n+i; b=start+k*n+(i+1)%n
            polygon([a,b,b+n,a+n],c)
    polygon(range(len(V)-n,len(V)),c)
def stem(p,q,r,s,c,n=6):
    axis=(q-p).normalized()
    u=axis.orthogonal().normalized(); v=axis.cross(u)
    tube([[pos+width*(u*cos(tau*i/n)+v*sin(tau*i/n)) for i in range(n)] for pos,width in [(p,r),(q,s)]],c)
def stone(p,w,d,h,a,c):
    # Eroded fieldstones, uneven arrises and a sloping bedding plane.
    a+=R(-.15,.15)
    u=xy(a,w*.54); v=xy(a+pi/2,d*.54)
    skew=R(-.18,.18)
    hull=[]
    for i in range(10):
        t=tau*(i+R(-.21,.21))/10
        hull.append((u*cos(t)+v*sin(t))*R(.85,1.17)+up*(h*skew*sin(t)))
    tube([[p+offset*k+up*(z+R(-.062,.062))*h for offset in hull] for z,k in [(-.03,.64),(.2,.97),(.69,1),(.99,.68)]],c)
def clump(p,w,h,c,n=6):
    ring=[xy(i*tau/n,R(.69,1.14)) for i in range(n)]
    tube([[p+v*w*k+up*(z+R(-.09,.09))*h for v in ring] for z,k in [(-.54,.36),(-.09,1),(.32,.72),(.58,.18)]],c)
exec((here/'spray.py').read_text())
def finish(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(V,[],F)
    attr=mesh.color_attributes.new(name='Color',type='BYTE_COLOR',domain='CORNER')
    for i,c in enumerate(C): attr.data[i].color_srgb=c
    mesh.update()
    ob=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(ob)
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    links=mat.node_tree.links
    bs=nodes.get('Principled BSDF')
    attr=nodes.new('ShaderNodeVertexColor')
    attr.layer_name='Color'
    links.new(attr.outputs['Color'],bs.inputs['Base Color'])
    if name.startswith(('Canopy','Fir0')):
        bind_leaves(mesh,bs,attr,nodes,links)
        if name.startswith('Fir0'): next(n for n in nodes if n.type=='TEX_IMAGE').image=fir
    if name.startswith(('Rampart','Abbey','Ridge')):
        tex=nodes.new('ShaderNodeTexNoise')
        tex.inputs['Scale'].default_value=4.4
        tex.inputs['Detail'].default_value=6
        links.new(nodes.new('ShaderNodeTexCoord').outputs['Object'],tex.inputs[0])
        bump=nodes.new('ShaderNodeBump')
        bump.inputs['Distance'].default_value=.19
        links.new(tex.outputs[0],bump.inputs['Height'])
        links.new(bump.outputs[0],bs.inputs['Normal'])
    if name=='Meadow':
        uv=mesh.uv_layers.new()
        for l in mesh.loops:
            p=mesh.vertices[l.vertex_index].co
            uv.data[l.index].uv=(p.x/44+.5,p.y/44+.5)
        tex=nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(here/'Moor.png'))
        tex.image.pack()
        links.new(tex.outputs[0],bs.inputs['Base Color'])
        bump=nodes.new('ShaderNodeBump')
        bump.inputs['Distance'].default_value=.062
        links.new(tex.outputs[0],bump.inputs['Height'])
        links.new(bump.outputs[0],bs.inputs['Normal'])
    if name=='Fireglass':
        bs.inputs['Emission Color'].default_value=(1,.23,.035,1)
        bs.inputs['Emission Strength'].default_value=9
    mesh.materials.append(mat)
    V.clear(); F.clear(); C.clear()
    return ob

# Inner walkable surface stays level, with a fractured lip outside the motor limit.
radii=[R(21.76,22) for i in range(160)]
tube([[xy(i*tau/160,r*k,z) for i,r in enumerate(radii)] for z,k in [(-2.8,.99),(-.24,1),(0,.997)]],'ffffff')
finish('Meadow')
slate=['525450','5b5c54','464b4b','67685c','484849','616456']
iron='352c29'; brass='a67946'; bark='49362c'
flames=[]
for sector in range(8):
    ivy=[]
    angle=sector*pi/4+.24
    # Stagger headers, broken lintels, thin courses and irregular moss caps.
    for j in range(-5,6):
        t=angle+j*.062
        height=int(1.6+3.65*(.5+.5*cos(3*t+.3))**2+R(0,2.3))
        if j in (-5,5): height=1
        for k in range(-2,height):
            a=t+.014*(k%2)
            p=xy(a,23.15+R(-.18,.18),.46*k-.24+.26*sin(15*a))
            stone(p,1.68,1.55,.62,a,pick(slate))
            if k==height-1:
                stone(p+up*.50,1.52,1.43,.14,a,pick(['515132','484d32','6e683d']))
                if j%3!=2:
                    for m in range(6):
                        point=p-xy(a,.94)+up*.65+xy(a+pi/2,R(-.76,.76))
                        ivy.append((point,a))
        if j==3 and sector%3==0:
            p=xy(t,23.29,-1)
            crest=p+up*(height*.6+1.47)+xy(t+.74,R(-.58,.58))
            for k in range(3):
                off=xy(t+pi/2,(k-1)*.51)
                tip=crest+off+up*R(-.91,.81)
                stem(p+off,tip,.83,.46,pick(slate),9)
                ivy.append((tip-xy(t,.47),t))
    for j in range(22):
        t=angle+R(-.36,.36); w=R(.28,1.6)
        clump(xy(t,22.65+R(0,2.3),-.42),w,w*R(1.2,2.45),pick(slate))
    # Octagonal shrine lanterns. Fire coordinates also drive the ground shader.
    p=xy(angle,21.93)
    for z,w,h in [(-1,1.05,1.16),(.16,.73,.36),(.52,.61,.72),(1.24,.94,.17)]:
        stone(p+up*z,w,w,h,angle,pick(slate))
    for z,r,z2,s,c in [(1.41,.33,1.53,.45,iron),(1.53,.45,1.59,.46,brass),(2.25,.51,2.31,.47,brass),(2.31,.47,2.63,.105,iron),(2.63,.11,2.85,.032,brass)]:
        stem(p+up*z,p+up*z2,r,s,c,8)
    for k in range(4):
        q=p+xy(angle+k*pi/2+.69,.345)
        stem(q+up*1.56,q+up*2.27,.039,.039,iron)
    flames.append(p)
    # Crooked trunks and forks. Alternate red maple, gold birch and dark olive.
    crowns=[]
    for j in range(3):
        t=angle+[-.27,.07,.34][j]+R(-.13,.13)
        if 1.175<t<1.81 or (j==2 and sector%3==0): continue
        root=xy(t,R(24.8,29),-2.4)
        h=R(7,15)
        u=root+up*h*.42+xy(t+1.5,R(-.8,.8))
        v=root+up*h*.75+xy(t+1.5,R(-1.2,1.2))
        stem(root,u,.68,.36,bark,9);stem(u,v,.36,.24,bark,8)
        tones=pick([['a5451b','c45a1c','893022','d57f25'],['ce8120','986817','e8a333','bd5c15'],['49472a','757439','79601e']])
        for k in range(9):
            a=t+k*2.4
            base=u.lerp(v,k/9)
            mid=base+xy(a,R(1,2),R(.84,1.98))
            end=mid+xy(a+.44,R(.44,1.8),R(.87,2.54))
            stem(base,mid,.19,.116,bark)
            stem(mid,end,.12,.04,bark,5)
            crowns.append((end,tones))
            for s in (-1,1):
                tip=end+xy(a+s*1.26,R(.45,1.58),R(.24,1.39))
                stem(mid,tip,.084,.023,bark,4)
                crowns.append((tip,tones))
        for k in range(6):
            a=t+R(-1.12,1.12)
            start=root+up*R(2.6,4.74)
            end=xy(a*.13+t*.87,R(21.35,23.2),.01)
            mid=start.lerp(end,.79)+up*.36
            stem(start,mid,.27,.135,bark)
            stem(mid,end,.14,.023,bark)
    finish('Rampart%02d'%sector)
    for p,a in ivy:
        for j in range(rng.randint(2,5)):
            spray(p-up*(.29*j)-xy(a,.041*j),-up*R(.49,1.17)+xy(a+pi,R(.11,.42)),xy(a+pi/2,R(.29,.71)),pick(['577432','89913e','35481a']))
    for p,tones in crowns:
        for k in range(6):
            a=k*tau/6+R(-.28,.28)
            spray(p-up*.48,xy(a,R(.9,2.45),R(.7,2.62)),xy(a+pi/2,R(1.12,1.78)),pick(tones))
    for k in range(80):
        a=angle+R(-.37,.37)
        p=xy(a,R(20.5,22.1),-.05)
        for j in range(3):
            t=a+j*2.1
            spray(p,xy(t,R(.21,.59),R(.25,1.16)),xy(t+pi/2,R(.27,.78)),pick(['7c8128','ad862e','656923','4e602d','954c21']))
    finish('Canopy%02d'%sector)
for p in flames: stem(p+up*1.59,p+up*2.25,.31,.29,'ffb84b',8)
finish('Fireglass')
# Small details, all beneath ankle height within the combat radius.
for sector in range(4):
    for j in range(49):
        a=(sector+R(0,1))*pi/2
        p=xy(a,R(3,21))
        for _ in range(2):
            w=R(.026,.154)
            clump(p+xy(R(0,tau),R(.1,.9),.011),w,w*.56,pick(slate),4)
        for _ in range(6):
            q=p+xy(R(0,tau),R(.1,1.32),.015)
            d=xy(R(0,tau),R(.045,.14)); v=Vector((-d.y,d.x,.025))*.47
            c=pick(['b66214','a83713','c79221','704026'])
            tube([[q-d+up*z,q-v+up*z,q+d+up*z,q+v+up*z] for z in [-.004,.004]],c)
    finish('Scree%02d'%sector)
exec((here/'vale.py').read_text())
exec((here/'abbey.py').read_text())
exec((here/'cathedral.py').read_text())
exec((here/'render.py').read_text())
