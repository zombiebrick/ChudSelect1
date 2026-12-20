import bpy as b, sys, math, json
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector
base=Path(__file__).resolve().parent
arg=sys.argv[sys.argv.index('--')+1:]
stage=int(arg[0])
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
cols={'Bronze':(.44,.148,.042),'Votive':(1,.43,.04),'Jade':(.024,.65,.45),'Obsidian':(.023,.039,.063),'Ivory':(.92,.75,.54),'Brass':(.82,.47,.159)}
mats={}
for n,c in cols.items():
    m=b.data.materials.new(n);m.diffuse_color=(*c,1)
    m.use_nodes=True
    bs=m.node_tree.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=(*c,1)
    bs.inputs['Metallic'].default_value=.48
    bs.inputs['Roughness'].default_value=.28
    if n in ('Jade','Votive'):
        bs.inputs['Emission Color'].default_value=(*c,1)
        bs.inputs['Emission Strength'].default_value=1.25
    mats[n]=m
def decorate(n,smooth=False):
    o=b.context.object;o.data.materials.append(mats[n])
    if smooth:
        for p in o.data.polygons:p.use_smooth=True
def ring(r,t,z,n,y=0):
    b.ops.mesh.primitive_torus_add(major_segments=64,minor_segments=8,location=(0,y,z),rotation=(pi/2,0,0),major_radius=r,minor_radius=t)
    decorate(n,True)
def gem(x,z,w,h,d,n,y=0,a=0):
    vertices=[(x+u*cos(a)-v*sin(a),y+t,z+u*sin(a)+v*cos(a)) for u,v,t in ((0,h,0),(w,0,0),(0,-h,0),(-w,0,0),(0,0,d),(0,0,-d))]
    mesh=b.data.meshes.new(n)
    mesh.from_pydata(vertices,[],[(j,(j+1)%4,4) for j in range(4)]+[((j+1)%4,j,5) for j in range(4)])
    o=b.data.objects.new(n,mesh);s.collection.objects.link(o);mesh.materials.append(mats[n])
ring(.067,.02,.463,'Brass')
ring(.36,.03,.045,'Bronze')
ring(.313,.024,.045,'Brass')
ring(.249,.016,.045,'Bronze')
b.ops.mesh.primitive_cylinder_add(vertices=64,radius=.331,depth=.065,location=(0,0,.045),rotation=(pi/2,0,0))
decorate('Obsidian')
gem(0,.045,.17,.27,.16,'Brass')
gem(0,-.413,.092,.137,.053,'Bronze')
for sign in (-1,1):
    gem(0,.045,.137,.23,.085,'Jade',.093*sign)
    gem(0,-.413,.056,.096,.034,'Jade',.037*sign)
    ring(.282,.012,.045,'Brass',.04*sign)
    if stage>=2:
        ring(.369,.011,.045,'Brass',.025*sign)
        for j in range(12):
            a=j*pi/6
            gem(-.32*sin(a),.045+.32*cos(a),.044,.071,.023,'Votive' if j%3==0 else 'Brass',.045*sign,a)
    if stage>=3:
        for side in (-1,1):
            for j in range(3):
                gem(side*(.291-.021*j),.132-j*.09,.184-.023*j,.052,.032,'Brass',.055*sign,.42*side)
        gem(0,.045,.041,.093,.014,'Ivory',.168*sign)
b.ops.object.select_all(action='SELECT')
b.ops.object.join()
o=b.context.object;o.name='Holy Crick'
b.ops.object.origin_set(type='ORIGIN_CURSOR')
b.ops.object.transform_apply(location=False,rotation=True,scale=True)
b.ops.object.editmode_toggle()
b.ops.mesh.select_all(action='SELECT')
b.ops.mesh.normals_make_consistent(inside=False)
b.ops.uv.smart_project(island_margin=.003)
b.ops.object.editmode_toggle()
o.data.calc_loop_triangles()
audit={'size':list(o.dimensions),'triangles':len(o.data.loop_triangles),'slots':[m.name for m in o.data.materials],'uv':len(o.data.uv_layers)}
assert abs(o.dimensions.z-1.1)<.005 and audit['uv'] and not o.data.validate()
(base/f'Audit{stage}.json').write_text(json.dumps(audit,indent=2))
def aim(o):o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(.53,-3,.25))
cam=b.context.object;aim(cam);s.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=1.32
b.ops.object.light_add(type='AREA',location=(1,-2,3))
lamp=b.context.object;lamp.data.energy=300;lamp.data.size=3;aim(lamp)
s.world=b.data.worlds.new('Vespers')
s.world.color=(.11,.095,.078)
s.render.engine='CYCLES';s.cycles.samples=5;s.cycles.use_denoising=False
s.render.resolution_percentage=100
s.render.resolution_x=s.render.resolution_y=400
s.render.filepath=str(base/f'Pass{stage}.png')
b.ops.render.render(write_still=True)
if '--publish' in arg:
    assert set(audit['slots'])==set(cols)
    b.ops.wm.save_as_mainfile(filepath=str(base/'Relic.blend'))
    b.ops.export_scene.fbx(filepath=str(base.parents[3]/'Assets/ChudSelect/Resources/Titan/Relic.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)

