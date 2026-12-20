# City • pass 1–6, optionally --publish before the pass number
import bpy, math, random, sys, json
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi,exp
base=Path(__file__).resolve().parent
stage=int(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
col=[('FarCrag',(.25,.184,.20)),('Castle',(.14,.082,.089)),('Spire',(.062,.043,.067)),('Pines',(.05,.055,.05)),('Votive',(1,.43,.09))]
materials=[]
for label,rgb in col:
    m=bpy.data.materials.new(label)
    m.diffuse_color=(*rgb,1)
    materials.append(m)
    if label=='Votive':
        m.use_nodes=True
        bs=m.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Emission Color'].default_value=(*rgb,1)
        bs.inputs['Emission Strength'].default_value=5
v=[];f=[];mi=[]
def face(a,i): f.append(a);mi.append(i)
def lathe(x,y,z,knots,k,n=8,ys=1):
    a=len(v)
    for h,r in knots:
        v.extend((x+r*cos(2*pi*(i+.5)/n),y+ys*r*sin(2*pi*(i+.5)/n),z+h) for i in range(n))
    face(tuple(reversed(range(a,a+n))),k)
    for j in range(len(knots)-1):
        for i in range(n):
            q=(i+1)%n
            face((a+i,a+q,a+q+n,a+i+n),k)
        a+=n
    face(tuple(range(a,a+n)),k)
def block(x,y,z,w,d,h,k):
    lathe(x,y,z,[(0,w*.707107),(h,w*.707107)],k,4,d/w)
R=random.uniform
def ground(x,y):
    return (5+1.6*sin(x*.08+y*.165)+1.3*sin(.175*x-.05*y)
        +sum(h*exp(-((x-u)/w)**2-((y-t)/18)**2) for u,t,w,h in [(-64,0,29,18),(79,-6,34,15),(134,1,23,11),(-137,0,26,9)]))
for j in [0,1]:
    random.seed(742+j)
    for a in range(141):
        x=a*2.5-175
        for b in range(14):
            y=b*4-26
            z=ground(x,y)+R(-1,.9)
            if j==0:
                y-=43
                z=(17+sin(x*.084)*6+cos(x*.175)*4+R(-2,2)+min(16,abs(x)*.17))*exp(-((y+43)/13)**2)
            if b==13 or b==0:z=-15
            if stage>=5 and j==1 and b>=12:
                y+=R(13,18) if b==13 and stage>=6 else R(4,9) if stage>=6 else R(4,18)
                z=R(-12,-4) if b==13 else R(-2,3)
            idx=len(v)
            v.append((x,y,z))
            if a and b:face((idx-15,idx-1,idx,idx-14),j)
def turret(x,y,z,h,r):
    lathe(x,y,z,[(0,r),(h-.8,r),(h-.55,r*1.18),(h,r*1.18)],1)
    lathe(x,y,z+h,[(0,r*1.24),(r*.76,r*.68),(r*3.45,.035)],2)
    if stage>=3:
        lathe(x,y,z+h+r*2.65,[(0,r*.35),(.29,r*.27),(r*1.15,.03)],2,6)
        for i in (-1,0,1):
            a=pi*.25*i
            block(x+sin(a)*r*.97,y+cos(a)*r*.97,z+h-2.15,.31,.36,.77,4)
if stage>=2:
    random.seed(24)
    for x,y in [(-67,-2),(72,-8),(-123,1),(144,-5),(38,1),(-34,0)]:
        z=ground(x,y)-3
        main=abs(x)>50
        h=13 if main else 8
        block(x,y,z,12,7,h,1)
        lathe(x,y,z+h,[(0,8.7),(4,5.5)],2,4,.2)
        for i in (-1,1):
            for j in (-1,1):
                turret(x+6*i,y+3*j,z,h+R(-2,4),R(1.3,2))
        turret(x+2,y-2,z,h+6,2.4)
        if stage>=3:
            for i in range(9):
                for j in range(2):
                    block(x-5+i*1.22,y+3.5,z+h-2-j*3,.42,.3,1.15,4 if R(0,1)<.33 else 2)
if stage>=3:
    random.seed(765)
    for i in range(400):
        x=R(-165,165);y=R(-16,15)
        if abs(x)<25:continue
        z=ground(x,y)-1.7;w=R(2,5);h=R(2.8,7.8)
        block(x,y,z,w,3,h,1)
        lathe(x,y,z+h,[(0,w*.77),(2,w*.51)],2,4,3/w*.18)
        if R(0,1)<.27:block(x,y+1.5,z+h-1,.43,.15,.64,4)
        if i%12==0:turret(x,y,z,h+4,1.3)
if stage>=4:
    random.seed(124)
    for i in range(810):
        x=R(-168,168);y=R(12,23)
        z=ground(x,y)-1
        h=R(2.6,6.3)
        lathe(x,y,z,[(0,h*.22),(.44*h,h*.13),(.41*h,h*.17),(h,.025)],3,5)
mesh=bpy.data.meshes.new('Citadel')
mesh.from_pydata(v,[],f)
for m in materials:mesh.materials.append(m)
mesh.polygons.foreach_set("material_index",mi)
uv=mesh.uv_layers.new()
for p in mesh.polygons:
    axis=max(range(3),key=lambda i:abs(p.normal[i]))
    for i in p.loop_indices:
        co=v[mesh.loops[i].vertex_index]
        uv.data[i].uv=co[(axis+1)%3]/4,co[(axis+2)%3]/4
mesh.update()
o=bpy.data.objects.new('Citadel',mesh)
s.collection.objects.link(o)
bpy.context.view_layer.update()
print('Dims',o.dimensions)
audit=dict(dimensions=list(o.dimensions),vertices=len(v),triangles=len(mesh.loop_triangles),materials=[m.name for m in materials])
(base/f'Audit{stage}.json').write_text(json.dumps(audit,indent=2))
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(0,138,3))
s.camera=c=bpy.context.object
c.data.lens=18
aim(c,(0,0,21))
bpy.ops.object.light_add(type='SUN',location=(15,-2,12))
sun=bpy.context.object
sun.data.color=(1,.66,.37)
sun.data.energy=4
aim(sun,(0,0,0))
s.world=bpy.data.worlds.new('Dusk')
s.world.color=(.83,.59,.4)
s.world.use_nodes=True
s.world.node_tree.nodes.get("Background").inputs[0].default_value=(.35,.25,.27,1)
s.render.engine='CYCLES'
s.cycles.samples=9 if stage>=5 else 3
s.cycles.use_denoising=False
s.render.resolution_percentage=100
s.render.resolution_x=1000
s.render.resolution_y=260
s.render.filepath=str(base/f'Pass{stage}.png')
bpy.ops.render.render(write_still=True)
if '--publish' in sys.argv:
    assert len(v)<65000 and 45<o.dimensions.z-15<56 and not mesh.validate()
    bpy.ops.wm.save_as_mainfile(filepath=str(base/'City.blend'))
    bpy.ops.export_scene.fbx(filepath=str(base.parents[3]/'Assets/ChudSelect/Resources/Titan/City.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)


