"""Chuddle. Run with Blender 5.3.1 -b --factory-startup -P Authoring/AramProps/chuddle.py.
Preview to Authoring/AramProps/chuddle.png. Republish edits with -- --existing --publish."""
from pathlib import Path
import bpy,struct,sys,ast
from mathutils import Vector as V
from math import sin,cos,pi,tau
here=Path(__file__).resolve().parent
source=here.parent/'Source/AramProps/Chuddle.blend'
dest=here.parents[1]/'Assets/ChudSelect/Frontend/Match/Resources/AramProps/chuddle.bytes'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
points=[];faces=[];colors=[]
lib=ast.parse((here/'relics.py').read_text())
lib.body=[f for f in lib.body if isinstance(f,ast.FunctionDef) and f.name in ('tube','rod','lathe')]
exec(compile(lib,'relics.py','exec'))
emerald='398a62';olive='6a983e';deep='185746';kelp='21624b';mint='60b483';shadow='123c34'
lip='55875a';joint='213934';ink='11171d';lime='d5fa25';spark='fbff9e'
def ball(p,r,c,k=.93):
    lathe(p,[(r*sin(j*pi/8),r*cos(j*pi/8)) for j in (-3.9,-2,-1,0,1,2,3.9)],c,8,k)
def pin(p,q,r,c):
    rod(p,q,r,.002,c,6)
def line(ps,r,c):
    for a,b in zip(ps,ps[1:]):rod(a,b,r,r,c)
def cut(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(points,[],faces)
    assert not mesh.validate()
    pal=list(dict.fromkeys(colors))
    for key in pal:
        mat=bpy.data.materials.get(key) or bpy.data.materials.new(key)
        rgb=[(x/255)**2.2 for x in bytes.fromhex(key)]+[1]
        mat.diffuse_color=rgb
        mat.use_nodes=True
        bs=mat.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=rgb
        bs.inputs['Roughness'].default_value=.64
        if key in [lime,spark]:
            bs.inputs['Emission Color'].default_value=rgb
            bs.inputs['Emission Strength'].default_value=.54
        mesh.materials.append(mat)
    for f,c in zip(mesh.polygons,colors):f.material_index=pal.index(c)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    points.clear();faces.clear();colors.clear()
def carapace():
    # Pointed rear fan and four overlapping keeled plates.
    for j in reversed(range(4)):
        dz=[0,.05,.014,-.056][j]
        base=-.61+j*.337
        w=[.59,.72,.673,.532][j]
        rings=[]
        for d,t in [(0,.72),(.11,.93),(.35,1),(.392,.86)]:
            ring=[]
            for i in range(16):
                a=tau*i/16
                fin=max(0,-sin(a))**2*abs(cos(a))*3
                ring.append(V((w*cos(a)*t*(1+.25*fin),base+d+.13*fin*t,.745+dz+t*.451*sin(a))))
            rings.append(ring)
        start=len(colors)
        tube(list(reversed(rings)),emerald)
        for b in range(3):
            for i in range(16):
                colors[start+1+b*16+i]=[olive if i in [9,10,13,14] else deep, 
                    mint if 2<=i<=5 else emerald if i<=7 else deep, kelp][b]
        for s in [-1,1]:
            p=V((w*.935*s,base+.29,.82+dz))
            pin(p,p+V((.139*s,.194,.019)),.082,olive)
    for s in [-1,1]:
        pin(V((s*.19,.72,.8)),V((s*.29,1.029,.96)),.116,olive)
    cut('00 Shell')
def head():
    # Sliced cheekbones, temples, jaw, cleft chin.
    profile=[(.365,.136,.843),(.487,.313,.896),(.674,.422,.879),(.815,.461,.903),(.968,.443,.844),(1.132,.323,.823),(1.208,.158,.679)]
    rings=[]
    for z,w,d in profile:
        rings.append([V((x*w,-y,z)) for x,y in [(0,d),(.64,d-.028),(1,d-.155),(.92,.46),(.5,.32),(-.5,.32),(-.92,.46),(-1,d-.155),(-.64,d-.028)]])
    tube(rings,emerald)
    for b in [0,1,2,3,4,5]:
        for i in range(9):
            colors[1+b*9+i]=deep if b==0 else (kelp if i in [2,6] else mint if b==5 else emerald)
    # Chiselled bridge and nostrils.
    tube([[V((x*w,-d+y,z)) for x,y in [(0,0),(1,.039),(.68,.123),(-.68,.123),(-1,.039)]]
        for z,w,d in [(.704,.054,.951),(.743,.119,1.021),(.961,.028,.91)]],mint)
    rod(V((-.066,-.96,.724)),V((.066,-.96,.724)),.022,.022,shadow)
    for s in [-1,1]:
        def f(x,y,z):return V((x*s,-y,z))
        ball(f(.162,.865,.914),.098,'cde6bb',.31)
        rod(f(.155,.895,.914),f(.155,.904,.914),.044,.045,ink,10)
        ball(f(.143,.91,.927),.011,spark)
        rod(f(.056,.911,.98),f(.277,.875,1.057),.028,.056,ink,5)
        pin(f(.261,.868,1.055),f(.365,.819,1.135),.054,ink)
        pin(f(.043,.855,1.013),f(.101,.802,1.16),.009,shadow)
        # Heavy black rectangular acetate frames and narrow bridge.
        rim=[f(.047,.937,.857),f(.062,.94,.846),f(.291,.897,.849),f(.314,.885,.871),f(.317,.891,.969),f(.294,.899,.98),f(.067,.947,.975),f(.043,.94,.964)]
        line(rim+[rim[0]],.016,ink)
        line([f(.31,.894,.955),f(.449,.716,.94),f(.48,.514,.909)],.015,ink)
        line([f(.049,.946,.951),f(0,.959,.955)],.015,ink)
        # Nasolabial creases, pursed lips and chin.
        pin(f(.087,.909,.776),f(.243,.872,.592),.012,shadow)
        pin(f(.311,.803,.729),f(.226,.885,.542),.01,deep)
        rod(f(0,.916,.583),f(.107,.91,.588),.039,.035,lip)
        pin(f(.092,.91,.593),f(.229,.872,.567),.035,lip)
        line([f(0,.957,.623),f(.089,.949,.636),f(.176,.918,.62),f(.237,.882,.574)],.009,ink)
        ball(f(.411,.689,.573),.069,olive)
        ball(f(.421,.736,.593),.039,lime)
    pin(V((0,-.879,.384)),V((0,-.905,.495)),.009,shadow)
    cut('00 Face')
def feelers(s):
    def f(x,y,z):return V((x*s,y,z))
    nodes=[f(.381,-.628,.991),f(.508,-.511,1.107),f(.661,-.43,1.198),f(.851,-.34,1.339)]
    for a,b in zip(nodes,nodes[1:]):
        rod(a,b,.046,.061,joint)
        ball(b,.058,joint)
    rod(nodes[-1],f(.916,-.322,1.397),.054,.075,lime)
    pin(f(.916,-.322,1.397),f(1.03,-.27,1.552),.074,lime)
    pin(f(.913,-.377,1.409),f(1.02,-.287,1.536),.025,spark)
    cut('00 Antenna '+str(s))
def limbs(s):
    def f(x,y,z):return V((x*s,y,z))
    for j in range(3):
        y=-.26+.35*j
        a=f(.34,y,.472);b=f(.635,y,.293);c=f(.823,y+(j-1)*.21,.214)
        rod(a,b,.112,.087,joint);rod(b,c,.062,.077,joint)
        ball(b,.084,shadow)
        t=f([.971,1.123,1.059][j],y+(j-1)*.387,.003)
        rod(c,c.lerp(t,.45),.069,.106,deep)
        pin(c.lerp(t,.43),t,.108,joint)
        cut(str(10+(j+(s>0))%2)+' Leg '+str((s,j)))
    a=f(.289,-.363,.461);b=f(.503,-.538,.319);c=f(.582,-.709,.331)
    rod(a,b,.113,.09,shadow)
    rod(b,c,.089,.066,joint)
    ball(b,.1,joint)
    ball(c,.156,deep)
    rod(c,f(.624,-.863,.269),.163,.157,kelp,7)
    pin(f(.626,-.852,.269),f(.529,-1.117,.167),.154,joint)
    pin(f(.474,-.827,.335),f(.412,-1.047,.219),.088,deep)
    cut(str(12+(s>0))+' Claw')
if '--existing' in sys.argv:bpy.ops.wm.open_mainfile(filepath=str(source))
else:
    carapace();head()
    for s in (-1,1):feelers(s);limbs(s)
    bpy.ops.wm.save_as_mainfile(filepath=str(source))
buf=bytearray()
bounds=[]
flags=set()
for ob in bpy.context.scene.objects:
    if ob.type!='MESH':continue
    mesh=ob.data
    mesh.calc_loop_triangles()
    for tr in mesh.loop_triangles:
        key=mesh.materials[tr.material_index].name
        flag=14 if key in [lime,spark] else int(ob.name[:2])
        flags.add(flag)
        buf.extend(bytes.fromhex(key)+bytes([flag]))
        for i in tr.vertices:
            p=ob.matrix_world@mesh.vertices[i].co
            bounds.append(p)
            buf.extend(struct.pack('<fff',p.x,p.z,-p.y))
n=len(buf)//40
print('Chuddle triangles',n,'bounds',[(min(d),max(d)) for d in zip(*bounds)],'flags',flags)
assert n<6500 and flags=={0,10,11,12,13,14}
assert 1.4<max(p.z for p in bounds)<1.6 and min(p.z for p in bounds)>-.025
if '--publish' in sys.argv:dest.write_bytes(struct.pack('<I',n)+buf)
else:
    sc=bpy.context.scene
    sc.world=bpy.data.worlds.new('Fog')
    sc.world.color=(.159,.218,.327)
    bpy.ops.object.light_add(type='SUN',rotation=(.65,-.42,-.33))
    bpy.context.object.data.energy=3.2
    bpy.ops.object.camera_add(location=(-3,-5.4,2.54))
    cam=sc.camera=bpy.context.object
    cam.rotation_euler=(Z*.78-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=2.83
    sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2
    sc.render.resolution_x=734;sc.render.resolution_y=570
    sc.render.filepath=str(here/'chuddle.png')
    bpy.ops.render.render(write_still=True)
