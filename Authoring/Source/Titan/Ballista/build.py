"""Chuddle hunt artillery • Blender 5.3.1 -- [publish]. 
Test bolt clearance in plan, rear and release views. Unlit silhouettes and pedestal legibility at arena zoom.
"""
from pathlib import Path
from math import sin,cos,pi,tau
from mathutils import Vector as P
import bpy as b,bmesh,json,sys
base=Path(__file__).resolve().parent
dest=base.parents[3]/'Assets/ChudSelect/Resources/Titan'
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
colors={}
A='Ashlar';L='Limestone';K='Slate';G='Brass';R='Damask';W='Bronze';V='Votive';I='Obsidian';F='Ivory'
for k,c in {A:'897365',L:'C5AB8E',K:'463D48',G:'B48649',R:'9B1B22',W:'BA703E',V:'FF9226',I:'161627',F:'FBD796'}.items():
    col=tuple((n/255)**2.2 for n in bytes.fromhex(c))+(1,)
    m=b.data.materials.new(k);colors[k]=m
    m.diffuse_color=col
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=col
    if k==V:
        p.inputs['Emission Color'].default_value=col
        p.inputs['Emission Strength'].default_value=6
    if k in (K,G,W,I):p.inputs['Metallic'].default_value=.47
v=[];f=[];slot=[];stats={}
def face(ids,m):f.append(tuple(ids));slot.append(m)
def loft(rings,m):
    a=len(v);n=len(rings[0])
    for ring in rings:v.extend(ring)
    face(reversed(range(a,a+n)),m)
    for j in range(len(rings)-1):
        for i in range(n):
            l=a+i;h=a+(i+1)%n
            face((l,h,h+n,l+n),m)
        a+=n
    face(range(a,a+n),m)
def rod(a,h,r,m,n=12,end=None):
    a=P(a);h=P(h);axis=(h-a).normalized()
    x=axis.cross(P((0,0,1) if abs(axis.z)<.9 else (1,0,0))).normalized()
    y=axis.cross(x)
    loft([[p+t*(cos(tau*(j+.5)/n)*x+sin(tau*(j+.5)/n)*y) for j in range(n)] for p,t in [(a,r),(h,end or r)]],m)
def box(x,y,z,w,d,h,m):
    loft([[(x+u*w*.5,y+q*d*.5,z+e*h*.5) for u,q in [(-1,-1),(1,-1),(1,1),(-1,1)]] for e in (-1,1)],m)
def plank(poly,z,t,m):
    loft([[(x,y,z+a*t*.5) for x,y in poly] for a in (-1,1)],m)
def finish(name,origin):
    mesh=b.data.meshes.new(name)
    mesh.from_pydata([P(a)-P(origin) for a in v],[],f)
    names=list(dict.fromkeys(slot))
    for k in names:mesh.materials.append(colors[k])
    mesh.polygons.foreach_set('material_index',[names.index(k) for k in slot])
    assert not mesh.validate()
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(mesh);bm.free()
    ob=b.data.objects.new(name,mesh);s.collection.objects.link(ob);ob.location=origin
    b.context.view_layer.objects.active=ob
    mod=ob.modifiers.new('Forged chamfer','BEVEL')
    mod.width=.009 if name=='Quarrel' else .014
    mod.segments=1;mod.angle_limit=.87;mod.harden_normals=False
    b.ops.object.modifier_apply(modifier=mod.name)
    mesh.update()
    uv=mesh.uv_layers.new(name='Alloy')
    for p in mesh.polygons:
        axis=max(range(3),key=lambda i:abs(p.normal[i]))
        for i in p.loop_indices:
            co=mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv=co[1 if axis==0 else 0]/3,co[1 if axis==2 else 2]/3
    stats[name]=[len(mesh.vertices),len(mesh.loop_triangles),names]
    f.clear();v.clear();slot.clear()
    return ob
for h,t,r,q,m,n in [(-.12,.31,1.33,1.33,L,12),(.19,.26,1.19,1.04,A,12),(.45,.11,1.08,1.08,L,12),(.56,.14,.86,.75,K,16),(.7,.12,.79,.79,G,16),(.82,.22,.64,.55,I,16),(1.04,.09,.66,.66,G,16)]:
    rod((0,0,h),(0,0,h+t),r,m,n,q)
for j in range(12):
    a=j*tau/12
    x,y=.91*cos(a),.91*sin(a)
    rod((x,y,.44),(x,y,.61),.077,G,6)
    rod((.71*cos(a),.71*sin(a),.88),(.84*cos(a),.84*sin(a),.88),.089,V,4)
for q in (-1,1):
    box(.48*q,0,1.33,.21,.58,.68,K)
    box(.48*q,0,1.15,.28,.67,.14,G)
    rod((0,0,1.65),(.61*q,0,1.65),.33,K,12)
ped=finish('Turntable',(0,0,0))
for q in (-1,1):
    # Blackened iron winch, gold crown and opposing hand grips.
    def shaft(x,l,r,m,n=12):rod((q*x,0,1.65),(q*(x+l),0,1.65),r,m,n)
    shaft(.59,.19,.434,G,20);shaft(.78,.025,.336,I,16);shaft(.79,.089,.203,W,8)
    for j in range(12):
        a=tau*j/12
        rod((.68*q,.41*cos(a),1.65+.41*sin(a)),(.68*q,.505*cos(a),1.65+.505*sin(a)),.082,K,5)
        rod((.80*q,.27*cos(a),1.65+.27*sin(a)),(.832*q,.27*cos(a),1.65+.27*sin(a)),.036,G,6)
    rod((q*.888,0,1.65),(q*.888,.342*q,1.65),.068,G,8)
    rod((q*.888,.342*q,1.65),(q*1.16,.342*q,1.65),.079,R,8)
    # Laminated recurve with capstones and alternating strip inlay
    path=[(.19,-.95,.51),(.52,-1,.54),(.97,-.85,.46),(1.44,-.57,.33),(1.92,-.15,.26),(2.24,.05,.25),(2.55,.15,.21),(2.87,.015,.069)]
    def bow(z,w,h,m):
        loft([[(x*q,y+b*d*w*.5,z+c*h*.5) for b,c in [(-1,-1),(1,-1),(1,1),(-1,1)]] for x,y,d in path],m)
    bow(1.96,1,.31,K);bow(2.115,1.08,.057,G);bow(1.805,1.08,.057,G);bow(1.96,1.035,.12,R)
    for i in [1,2,4,6]:
        x,y,r=path[i]
        box(x*q,y,1.96,.126,r*1.23,.44,G)
        rod((x*q,y,2.17),(x*q,y,2.25),.093,I,6)
        rod((x*q,y,2.25),(x*q,y,2.31),.059,V,6,.012)
    x=2.55*q
    rod((x,.15,1.96),(x,.15,2.31),.096,G)
    for h in (1.927,2.053):rod((x,.15,h),(.036*q,1.94,h),.023,F,6)
    box(q*.236,0,1.794,.104,3.95,.21,G)
    box(q*.16,0,1.875,.062,3.84,.06,V)
    for y in (-1.71,-.98,.54,1.61):box(.28*q,y,1.67,.12,.172,.436,K)
    box(q*.19,1.91,1.936,.12,.193,.337,I)
    rod((q*.19,1.91,2.08),(q*.19,1.91,2.22),.081,V,6,.01)
box(0,0,1.63,.55,4,.41,R)
box(0,0,1.463,.35,4.13,.158,K)
for y in (-1.98,-1.71,-.98,.54,1.61,1.96):box(0,y,1.61,.66,.151,.45,G)
box(0,0,1.84,.30,3.81,.033,V)
gun=finish('Tiller',(0,0,1.65))
rod((0,1.965,0),(0,-1.32,0),.103,K)
for y in (-1.25,-.75,.55,1.37,1.85):rod((0,y,0),(0,y+.083,0),.124,G)
rod((0,-1.25,0),(0,-1.53,0),.166,G,8,.234)
rod((0,-1.53,0),(0,-2.19,0),.212,V,6,.012)
for q in (-1,1):
    plank([(0,-1.4),(q*.41,-1.18),(q*.08,-1.91)],0,.084,G)
    plank([(q*.056,1.08),(q*.341,1.71),(q*.31,1.932),(q*.056,1.71)],0,.059,R)
bolt=finish('Quarrel',(0,0,0))
bolt.hide_render=True
def aim(ob,target):ob.rotation_euler=(P(target)-ob.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(4.2,-7.1,5.18))
cam=s.camera=b.context.object;cam.data.lens=46
aim(cam,(0,0,1.31))
s.world=b.data.worlds.new('Sunset')
s.world.use_nodes=True
s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.21,.22,.29,1)
for x,y,z,en in [(2,-4,7,625),(-4,4,4,960)]:
    b.ops.object.light_add(type='AREA',location=(x,y,z))
    o=b.context.object;o.data.energy=en;o.data.size=5;o.data.color=(1,.72,.48);aim(o,(0,0,1.51))
s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.use_denoising=True
s.render.resolution_percentage=100;s.render.resolution_x=720;s.render.resolution_y=444
print(stats)
(base/'audit.json').write_text(json.dumps(stats,indent=2))
assert sum(a[1] for a in stats.values())<18000
if 'publish' in sys.argv:
    bolt.hide_render=False
    for name,objects in [('Ballista',[ped,gun]),('Bolt',[bolt])]:
        b.ops.object.select_all(action='DESELECT')
        for o in objects:o.select_set(True)
        b.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
    bolt.location.z=1.99
    b.ops.wm.save_as_mainfile(filepath=str(base/'Ballista.blend'))
else:
    for label in ('Loose','Loaded'):
        if label=='Loaded':
            bolt.hide_render=False;bolt.location.z=1.99
            cam.location=(-3.26,6.96,5.1);aim(cam,(0,0,1.42))
        s.render.filepath=str(base/(label+'.png'))
        b.ops.render.render(write_still=True)

