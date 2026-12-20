"""The Last Parish. Run via Blender 5.3 -b --factory-startup -P Authoring/Aram/parish.py [-- --publish]."""
import bpy, ast, random, json, shutil, sys
from pathlib import Path
from math import pi,tau,sin,cos,atan2,hypot
from mathutils import Vector
here=Path(__file__).resolve().parent
fallow=here.parent/'Champions/rat/Harbour/Fallow'
source=here.parent/'Source/Aram'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
rng=random.Random(414)
R=rng.uniform
pick=rng.choice
up=Vector((0,0,1))
V=[];F=[];C=[]
# Share the court masons' tools, never run the Fallow scene or texture generators.
for name in ('grove','spray','cathedral'):
    path=fallow/(name+'.py')
    module=ast.parse(path.read_text(encoding='utf8'))
    module.body=[a for a in module.body if isinstance(a,ast.FunctionDef)]
    exec(compile(module,str(path),'exec'))
leaves=bpy.data.images.load(str(fallow/'Autumn.png'))
leaves.pack()
def pt(x,y,z=0):return Vector((x,y,z))
def width(z):return 11+7*max(0,min(1,(30-abs(z))/18))
def block(p,w,d,h,c,a=0):
    u=xy(a,w/2);v=xy(a+pi/2,d/2)
    tube([[p+o+up*z for o in (-u-v,u-v,u+v,-u+v)] for z in (0,h)],c)
stoneware=['736f66','656568','565659','6e6b62','797970']
ivy=['596929','62803c','787e33','365432','839347']
branches=['503c32','463631','493b2e']
metal='302d29'; gold='bb8544'; trim='b2a286'
# The road shader lays ashlar, bronze compass insets and tide of moss on this unbroken bed.
block(pt(0,0,-.45),88,242,.45,'706d68')
finish('Paving')
glow=[];glass=[];brick=[];vine=[]
exec((here/'terrace.py').read_text(encoding='utf8'))
for rows,c in walls:tube(rows,c)
for args in brick:block(*args)
finish('Brick')
for args in glass:block(*args)
finish('Sash')

# Gothic skyline at the head and shattered transept looming over the square.
basilica(pi/2,169,1.35,.05,'Cathedral')
# Porch of Crickykaiser. Nested archivolts and twelve spoke wheel.
block(pt(0,126,0),23,29,24,'55505a')
tube([[pt(x,y,z) for x,z in [(-12,24),(0,34),(12,24)]] for y in (111,141)],'443c46')
for s in [-1,1]:
    stem(pt(s*12,110.85,24),pt(0,110.85,34),.49,.46,trim)
    for x in [6,11]:
        p=pt(x*s,110)
        block(p,2.1,4,21,'6c6360')
        for h in (1,4,13,21,25):
            block(p+up*h,2.64,4.5,.54,trim)
        stem(p+up*21,p+up*28,1.38,.82,'524b47')
        stem(p+up*28,p+up*37,1.33,.05,'393441')
    for k in range(6):
        p=pt(s*(3.1+k*.37),111.1-k*.31)
        tone=pick(stoneware)
        for j in range(10):pick(stoneware)
        rows=[]
        for j in range(-1,11):
            t=pi*max(0,j)/20
            q=pt(p.x*cos(t),p.y,6+(6+.45*k)*sin(t) if j>=0 else 0)
            u=pt(s*cos(t),0,sin(t))
            rows.append([q+u*.31*cos(l*tau/7)+pt(0,.31*sin(l*tau/7),0) for l in range(7)])
        tube(rows,tone)
    block(pt(s*1.48,111.33,0),2.95,.4,8,'392822')
    for k in range(8):
        block(pt(s*1.48,111.03,1+k*.82),2.99,.11,.16,metal)
    for k in range(3):
        x=s*(7.33+k*1.36)
        glass.append((pt(x,111.24,7),.88,.62,9,'f6a34a',0))
        for h in range(9):block(pt(x,110.91,7+h),1,.18,.12,metal)
centre=pt(0,111.12,20)
def wheel(t,r):return centre+pt(cos(t)*r,0,sin(t)*r)
for r in [4.22,4.69,1.1]:
    tube([[wheel(j*tau/36,r+.22*cos(k*tau/6))+pt(0,.22*sin(k*tau/6),0) for k in range(6)] for j in range(37)],trim)
for j in range(36):
    if j%3==0:
        stem(wheel(j*tau/36,0),wheel(j*tau/36,4.22),.145,.145,'493834')
        for s in [-1,1]:stem(wheel(j*tau/36,2.3),wheel((j+1.5*s)*tau/36,4.22),.128,.128,'594e43')
finish('Porch')
stem(centre+pt(0,.12,0),centre+pt(0,.5,0),4.2,4.2,'ff9d52',36)
for args in glass[-6:]:block(*args)
finish('SashRose')
basilica(.45,72,1.05,-.4,'Transept')
for side in [-1,1]:
    for i in range(31):
        p=pt(side*R(87,114),R(-162,4),-6)
        stone(p,R(17,40),R(13,28),R(14,48),R(0,pi),'363f48')
    finish('Fells'+str(side))
for i in range(13):stone(pt(R(-45,45),R(-182,-153),-6),25,29,R(18,46),0,'475052')
finish('Cirque')
def lamp(p):
    tube([[p+xy(k*tau/8,r,z) for k in range(8)] for z,r in [(0,.38),(.65,.22),(.77,.14),(2.96,.12),(3.19,.43),(3.26,.41)]],metal)
    tube([[p+xy(k*tau/8,r,z) for k in range(8)] for z,r in [(4.07,.52),(4.23,.46),(4.63,.09),(4.83,.02)]],metal)
    for j in range(4):
        stem(p+up*3.21+xy(j*pi/2,.37),p+up*4.14+xy(j*pi/2,.48),.046,.051,metal)
    glow.append(p)
for side in (-1,1):
    for z in range(0,97,12):lamp(pt(side*(width(z)+.71),z))
    tube([[pt(side*(width(z)+x),z,h) for x,h in ((0,0),(.54,0),(.54,.18),(0,.16))] for z in range(0,103)],'64625d')
    finish('Parapet'+str(side))
for p in glow:stem(p+up*3.22,p+up*4.12,.33,.432,'ffb03d',8)
finish('Fireglass')
# A lone arc marooned in the trees.
rows=[]
for angle in [0]+[pi*j/20 for j in range(21)]+[pi]:
    y=-41+4.45*cos(angle)
    h=0 if len(rows) in (0,22) else 5.5
    p=pt(-21,y,h+4.45*sin(angle))
    v=pt(0,.69*cos(angle),.69*sin(angle))
    u=pt(.71,0,0)
    rows.append([p-u-v,p+u-v,p+u+v,p-u+v])
    if h:vine.append((p+u,0,R(2.2,6.2)))
tube(rows,'4c5144')
finish('Cloister')
exec((here/'woodland.py').read_text(encoding='utf8'))
for section in range(6,11):
    for j in range(280):
        z=-105+section*19+R(0,19)
        x=width(z)+R(-1.72 if z<0 else -.17,4)
        p=pt(pick([-1,1])*x,z,-.053)
        H=R(.29,1.56) if x>width(z) else R(.12,.43)
        if z>5 and (min(abs(z-v) for v in [46,51,77,82])<2 or R(0,1)<.36):continue
        for k in range(3):
            a=R(0,tau)
            spray(p,xy(a,H*R(.22,.76),H),xy(a+pi/2,.72*H),pick(ivy))
    finish('Canopy'+str(section))
exec((here/'bracken.py').read_text(encoding='utf8'))
shopState=rng.getstate()
exec((here/'merchants.py').read_text(encoding='utf8'))
exec((here/'shop.py').read_text(encoding='utf8'))
rng.setstate(shopState)
before=len(vine)
exec((here/'verge.py').read_text(encoding='utf8'))
for p,a,h in vine[before:]:
    if p.y<0 and p.z>1:
        for j in range(14):
            t=j*2.4
            spray(p-up*.54,xy(t,R(.46,1.82),R(.81,1.77)),xy(t+pi/2,R(.61,1.51)),pick(['53892f','7a9739','96af54','497321']))
    for j in range(int(h*2.65)):
        spray(p-up*(j*.38),xy(a+pi/2,.18,-1.05),xy(a,R(.3,.71)),pick(ivy))
finish('CanopyFalls')
rng.setstate(gardenState)
for p,a,h in vine[:before]:
    for j in range(int(h*2.5)):
        spray(p-up*(j*.4),xy(a+pi/2,.19,-1.05),xy(a,R(.33,.72)),pick(ivy))
finish('CanopyIvy')
# Fingers of growth follow the seams to the transept threshold.
for j in range(440):
    z=R(-101,-1);x=R(-1,1)*width(z)
    if (abs(x)<4 and j%4) or abs(z+79)<4:continue
    for k in range(4):
        p=pt(x+R(-.35,.35),z,.004)
        a=R(0,tau)
        spray(p,xy(a,R(.13,.49),R(.08,.28)),xy(a+pi/2,R(.14,.33)),pick(ivy))
finish('CanopyMoss')
# Scattered small orchard trees in gaps and rolling parkland beyond the choir.
gardenState=rng.getstate()
for s in [-1,1]:
    buds=[]
    for j,z in enumerate([25,38,69,95,104,107,108,112,116,118]):
        x=[20,16,16,15,14,19,24,28,35,46][j]
        if j<4 and s==-1:z-=5
        root=pt(s*x,z,-.18)
        h=R(5.8,8.4) if j<4 else R(8,17)
        crowns.clear()
        tree(root,h,s)
        buds.extend((p,h,pick([ivy,greens])) for p in crowns)
    for j in range(19):
        pos=pt(s*R(16,78),R(118,139),-6)
        stone(pos,R(18,35),R(19,28),R(12,33),0,pick(['363b31','474f40','464837']))
    finish('Orchard'+str(s))
    for p,h,tones in buds:
        for k in range(7):
            a=k*2.4
            spray(p+xy(a,.21*h*R(0,.65),-.11*h),xy(a,R(.13,.23)*h,R(.13,.31)*h),xy(a+pi/2,h*.142),pick(tones))
    finish('CanopyOrchard'+str(s))
rng.setstate(gardenState)
exec((here/'refine.py').read_text(encoding='utf8'))
exec((here/'footings.py').read_text(encoding='utf8'))
path=here/'Parish.fbx'
names={o.name:len(o.data.loop_triangles) for o in scene.objects if o.type=='MESH'}
print(sum(names.values()),flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(source/'Parish.blend'))
bpy.ops.export_scene.fbx(filepath=str(path),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True,colors_type='SRGB')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(path))
objects={o.name:o for o in bpy.context.scene.objects}
assert set(objects)==set(names)
for name,o in objects.items():
    assert len(o.data.loop_triangles)==names[name]>0 and len(o.data.color_attributes)
    if name in ('Toadstool','RuinShop'):
        assert {round(v.uv.x) for v in o.data.uv_layers[0].data}==set(range(6))
    if name.startswith('Canopy'):assert len(o.data.uv_layers)
assert abs(objects['Paving'].dimensions.y-242)<.01
assert objects['Brick'].bound_box[0][1]>0
(here/'audit.json').write_text(json.dumps(names,indent=2))
def components(mesh):
    groups=list(range(len(mesh.vertices)))
    def root(i):
        while groups[i]!=i:
            groups[i]=groups[groups[i]]
            i=groups[i]
        return i
    for edge in mesh.edges:
        a,b=edge.vertices
        groups[root(a)]=root(b)
    return len(set(root(i) for i in range(len(groups))))
counts={name:components(obj.data) for name,obj in objects.items() if not name.startswith('Canopy')}
import bmesh
for name in ('MossKeeper','AshKeeper'):
    ob=objects[name]
    assert counts[name]==1
    if name=='AshKeeper':
        assert len(ob.data.uv_layers)==2
        assert {round(uv.uv.x,3) for uv in ob.data.uv_layers[0].data}=={0,.25,.5,.75,1}
    assert len(ob.data.shape_keys.key_blocks)==4
    bm=bmesh.new()
    bm.from_mesh(ob.data)
    assert all(edge.is_manifold for edge in bm.edges)
    bm.free()
for j in range(6):assert counts['Yew'+str(j)]==18
(here/'components.json').write_text(json.dumps(counts,indent=2))
if '--publish' in sys.argv:
    shutil.copyfile(path,here.parents[1]/'Assets/ChudSelect/Frontend/Resources/Aram/Parish.fbx')














