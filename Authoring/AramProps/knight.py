"""Blender 5.3 -b --factory-startup -P Authoring/AramProps/knight.py
After preview add -- --existing --publish. Vertex group names are pose codes.
"""
import bpy,struct,random,sys
from pathlib import Path
from mathutils import Vector as V, Matrix
from math import cos,sin,tau
here=Path(__file__).resolve().parent
root=here.parents[1]
blend=root/'Authoring/Source/AramProps/Knight.blend'
out=root/'Assets/ChudSelect/Frontend/Match/Resources/AramProps/knight.bytes'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
rng=random.Random(704)
pick=rng.choice
rand=rng.uniform
clay=['944939','a95236','743831','af6148','7d3c2c','b27951','80423b']
moss=['526329','7c912d','94ad33','384625','688139']
iron='34303a';steel='655953';rust='89462e';brass='cb9244';pale='ddbf89';black='120e19'
pts=[];faces=[];mats=[];flags=[]
flag=0
def skin(rows,c):
    n=len(rows[0]);k=len(pts)
    for r in rows:
        pts.extend(r);flags.extend([flag]*n)
    faces.append(tuple(k+j for j in reversed(range(n))))
    for i in range(len(rows)-1):
        for j in range(n):
            a=k+j;b=k+(j+1)%n
            faces.append((a,b,b+n,a+n))
        k+=n
    faces.append(tuple(k+j for j in range(n)))
    mats.extend([c]*(len(faces)-len(mats)))
def pole(a,b,r,t,c,n=6):
    d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
    skin([[p+s*(u*cos(tau*j/n)+v*sin(tau*j/n)) for j in range(n)] for p,s in ((a,r),(b,t))],c)
def ring(p,w,d,h,c,n=10):
    skin([[p+Z*z+X*w*cos(tau*j/n)+Y*d*sin(tau*j/n) for j in range(n)] for z in (0,h)],c)
def brick(p,w,d,h,c,a=0):
    u=X*cos(a)+Y*sin(a);v=Z.cross(u)
    cuts=[rand(.07,.34) for _ in range(4)]
    loop=[]
    for j,(x,y) in enumerate(((1,-1),(1,1),(-1,1),(-1,-1))):
        t=cuts[j]
        loop.extend([u*(x+y*t)*w*.5+v*y*d*.5,u*x*w*.5+v*(y-x*t)*d*.5])
    skin([[p+vtx*s+Z*h*z for vtx in loop] for z,s in ((0,.91),(.13,1),(.9,.99),(1,.89))],c)
def lichen(p,n=5):
    for j in range(n):
        a=p+X*rand(-.065,.065)+Y*rand(-.054,.054)
        pole(a-Z*.022,a+Z*.04,.064,.032,pick(moss),5)
        pole(a,a+Z*rand(.06,.17)+X*rand(-.081,.081)+Y*rand(-.086,.086),.029,.001,pick(moss[1:3]),3)
def build():
    global flag
    for s in (1,-1):
        flag=20 if s==1 else 21
        foot=X*.235*s+Y*.086*s
        knee=X*.198*s-Y*.113+Z*.417
        brick(foot-Y*.083,.27,.414,.115,iron,s*.22)
        brick(foot-Y*.119+Z*.108,.269,.356,.096,pick(clay),s*.22)
        pole(foot+Z*.144,knee,.095,.129,steel)
        pole(knee,knee-X*.036*s+Y*.12+Z*.344,.12,.156,iron)
        brick(knee-Y*.05-Z*.07,.259,.25,.175,pick(clay),s*.19)
        ring(foot-Y*.048+Z*.237,.134,.126,.054,brass,8)
        lichen(knee+Z*.108-Y*.103,3)
        flag+=2
        shoulder=X*s*.405+Z*(1.31-.055*s)
        elbow=X*s*.535+Y*.03+Z*(1.01-.06*s)
        wrist=X*s*.537-Y*.284+Z*(.964-.115*s)
        pole(shoulder,elbow,.149,.108,iron)
        pole(elbow,wrist,.119,.135,steel)
        ring(wrist-Z*.107,.133,.118,.223,iron,7)
        for j in range(3):
            brick(shoulder+Z*(j*.107-.097),.432-.04*j,.461-.032*j,.101,pick(clay),s*.19)
        lichen(shoulder+X*s*.061+Z*.21,10)
        for j in range(3):
            a=shoulder+X*s*.176+Y*rand(-.144,.13)+Z*.2
            pole(a,a+X*s*.076-Z*rand(.18,.391),.055,.009,pick(moss),4)
        if s==1:
            # Pointed heater shield, two-layer gilded edge, broken sun badge.
            p=wrist-Y*.095+Z*.061
            for i,c in enumerate((brass,iron,'772a24')):
                scale=1-i*.09
                skin([[p-Y*y+scale*(X*x+Z*z) for x,z in ((0,-.46),(.232,-.2),(.28,.226),(0,.34),(-.28,.226),(-.232,-.2))] for y in (i*.045,i*.045+.046)],c)
            a=p-Y*.147
            for i in range(8):
                axis=X*cos(i*tau/8)+Z*sin(i*tau/8)
                pole(a+axis*.095,a+axis*(.26 if i==6 else .173),.028,.003,brass,4)
            pole(a+Y*.03,a-Y*.036,.1,.064,pale,8)
            lichen(p+Z*.316-Y*.05,4)
        else:
            axis=(-Y+.59*Z-.27*X).normalized();v=axis.cross(X).normalized();u=v.cross(axis)
            pole(wrist-axis*.26,wrist+axis*.22,.047,.045,rust)
            pole(wrist-axis*.31,wrist-axis*.23,.074,.053,brass)
            p=wrist+axis*.197
            pole(p-v*.205,p+v*.205,.04,.04,brass,5)
            skin([[p+axis*z+t for t in (u*.026,v*w,-u*.026,-v*w)] for z,w in ((0,.07),(.126,.105),(.601,.087),(.772,.012))], 'b0a295')
            pole(p+v*.103+axis*.08,p+v*.089+axis*.49,.016,.008,rust)
    flag=0
    ring(Z*.63,.318,.205,.789,iron)
    for i in range(6):
        for j in range(9):
            a=tau*(j+.5*(i%2))/9
            p=X*(.266+i*.009)*cos(a)+Y*(.16*sin(a)-.011*i)+Z*(.697+.119*i)
            brick(p,.14,.185 if i<3 else .192,.113,pick(clay),a)
    ring(Z*.841,.371,.258,.077,iron)
    brick(-Y*.262+Z*.81,.164,.071,.129,brass)
    for j in range(5):
        p=X*(j-2)*.057-Y*.224+Z*.807
        pole(p,p-Z*rand(.21,.411)-Y*.061,.045,.026,'902e26' if j!=2 else brass,4)
    for s in (-1,1):
        pole(X*s*.267-Y*.232+Z*1.383,-Y*.295+Z*1.147,.023,.022,brass)
    pole(-Y*.301+Z*1.143,-Y*.343+Z*1.143,.079,.051,pale,4)
    lichen(Y*.122+Z*1.409)
    # Off-axis great helm with spalled mortar, visor, rusted finial and green crest.
    start=len(pts)
    p=V((-.044,-.134,1.363))
    ring(p,.274,.25,.499,black,12)
    ring(p,.291,.281,.059,brass)
    ring(p+Z*.057,.284,.276,.139,steel)
    for j in range(-2,3):
        pole(p+X*j*.052-Y*.267+Z*.09,p+X*j*.052-Y*.267+Z*.169,.014,.012,black,4)
    ring(p+Z*.193,.295,.304,.034,iron)
    flag=4
    for s in (-1,1):
        pole(p+X*.059*s-Y*.266+Z*.25,p+X*.148*s-Y*.233+Z*.286,.024,.035,'ffb45a',6)
    flag=0
    ring(p+Z*.303,.313,.312,.042,brass)
    brick(p-Y*.293+Z*.129,.059,.047,.221,brass)
    for i in range(10):
        a=tau*i/10
        brick(p+X*.219*cos(a)+Y*.219*sin(a)+Z*.343,.14,.159,.112,pick(clay),a)
    ring(p+Z*.45,.263,.258,.051,steel)
    pole(p+Z*.49,p+Z*.571,.236,.037,iron,10)
    lichen(p+X*.118+Z*.507,9)
    for i in range(5):
        a=p+Z*.535+X*rand(-.066,.066)
        b=a+Y*.198+Z*rand(.09,.191)
        pole(a,b,.059,.041,pick(moss),4)
        pole(b,b+Y*.21-Z*rand(.11,.23),.041,.003,pick(moss),4)
    for i in range(start,len(pts)):
        pts[i]=p+Matrix.Rotation(-.158,3,'Y')@(pts[i]-p)
    m=bpy.data.meshes.new('Old Watch')
    m.from_pydata(pts,[],faces)
    assert not m.validate()
    obj=bpy.data.objects.new('knight',m)
    bpy.context.collection.objects.link(obj)
    for f in set(flags):
        group=obj.vertex_groups.new(name=str(f))
        group.add([i for i,b in enumerate(flags) if b==f],1,'REPLACE')
    cols=list(dict.fromkeys(mats))
    for c in cols:
        mat=bpy.data.materials.new(c)
        mat.diffuse_color=(*[(k/255)**2.2 for k in bytes.fromhex(c)],1)
        mat.use_nodes=True
        bs=mat.node_tree.nodes.get("Principled BSDF")
        bs.inputs["Base Color"].default_value=mat.diffuse_color
        if c=="ffb45a":
            bs.inputs["Emission Color"].default_value=mat.diffuse_color
            bs.inputs["Emission Strength"].default_value=6
        m.materials.append(mat)
    for poly,c in zip(m.polygons,mats):poly.material_index=cols.index(c)
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
if '--existing' in sys.argv:bpy.ops.wm.open_mainfile(filepath=str(blend))
else: build()
obj=bpy.data.objects['knight'];m=obj.data
m.calc_loop_triangles()
n=len(m.loop_triangles)
print('Knight',obj.dimensions,n)
assert 1.98<obj.dimensions.z<2.25 and obj.dimensions.x<1.85 and n<10000 and min(v.co.z for v in m.vertices)==0
buf=bytearray(struct.pack('<I',n))
for tri in m.loop_triangles:
    code,={int(obj.vertex_groups[m.vertices[i].groups[0].group].name) for i in tri.vertices}
    buf.extend(bytes.fromhex(m.materials[tri.material_index].name)+bytes([code]))
    for i in tri.vertices:
        x,y,z=m.vertices[i].co
        buf.extend(struct.pack('<fff',x,z,-y))
if '--publish' in sys.argv:out.write_bytes(buf)
else:
    sc=bpy.context.scene
    sc.world=bpy.data.worlds.new('Fog')
    sc.world.color=(.29,.32,.36)
    bpy.ops.object.light_add(type='SUN',rotation=(.42,-.59,-.32))
    bpy.context.object.data.energy=3
    bpy.ops.object.camera_add(location=(3,-7,3.45))
    cam=sc.camera=bpy.context.object
    cam.rotation_euler=(Z*1.055-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=2.51
    sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2
    sc.render.resolution_x=sc.render.resolution_y=620
    sc.render.filepath=str(root/'Library/AramAugments/Knight.png')
    bpy.ops.render.render(write_still=True)

