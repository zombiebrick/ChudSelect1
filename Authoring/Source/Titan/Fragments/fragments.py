"""Blender 5.3.1 -b -P fragments.py -- publish"""
import bpy as b, sys, math, random
from math import sin,cos
from pathlib import Path
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
src=Path(__file__).resolve().parent
out=src.parents[3]/'Assets/ChudSelect/Resources/Titan'
rng=random.Random(637)
# Folded strip of muscle narrowing into torn ends, with asymmetrical lobes.
b.ops.mesh.primitive_uv_sphere_add(segments=36,ring_count=22)
obj=b.context.object
obj.name='Meat'
for v in obj.data.vertices:
    x,y,z=v.co
    a=math.atan2(y,x)
    lobe=.92+.093*sin(5*a+4*z)+.09*sin(3*a-5*z)+.05*cos(7*a+7*z)
    crease=1-.14*(.5+.5*sin(17*z+4*x+3*y))**5
    v.co=(z*.7+.06*sin(6*y),y*lobe*crease*.41+.08*sin(z*5),max(-.23,x*lobe*crease*.37)+.08*z*z)
for f in obj.data.polygons:f.use_smooth=True
# Chitin laminate. Jagged torn edge, intact curved outer plane and sharp bevel.
o=[(-.58,-.19),(-.33,-.34),(.15,-.36),(.36,-.27),(.62,.24),(.14,.13),(.04,.31),(-.18,.2),(-.51,.36)]
verts=[(x,y,z-.55*y*y+.11*x+.25*x*x+rng.uniform(-.028,.028)) for z in (-.068,.068) for x,y in o]
n=len(o)
faces=[tuple(reversed(range(n))), tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
m=b.data.meshes.new('Shard')
m.from_pydata(verts,[],faces)
ch=b.data.objects.new('Shard',m)
b.context.scene.collection.objects.link(ch)
b.ops.object.select_all(action='DESELECT')
ch.select_set(True)
b.context.view_layer.objects.active=ch
bev=ch.modifiers.new('Sheared lamina','BEVEL')
bev.width=.027;bev.segments=2
b.ops.object.modifier_apply(modifier=bev.name)
b.ops.object.mode_set(mode='EDIT')
b.ops.mesh.select_all(action='SELECT')
b.ops.uv.smart_project(island_margin=.015)
b.ops.object.mode_set(mode='OBJECT')
for ob,paint in [(obj,'SystolePaint'),(ch,'ClawPaint')]:
    if ob==ch:
        for uv in ob.data.uv_layers.active.data:
            uv.uv=(.55+uv.uv.x*.086,.38+uv.uv.y*.16)
    mat=b.data.materials.new(paint)
    mat.use_nodes=True
    nd=mat.node_tree.nodes
    t=nd.new('ShaderNodeTexImage')
    t.image=b.data.images.load(str(out/(paint+'.png')))
    t.image.pack()
    mat.node_tree.links.new(t.outputs[0],nd['Principled BSDF'].inputs[0])
    nd['Principled BSDF'].inputs['Roughness'].default_value=.26
    ob.data.materials.append(mat)
    assert not ob.data.validate() and len(ob.data.uv_layers)==1
    print(ob.name,len(ob.data.loop_triangles))
    assert 50<len(ob.data.loop_triangles)<1800
if 'publish' in sys.argv or 'pack' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(src/'Fragments.blend'))
    if 'pack' in sys.argv:
        print('PASS repacked')
        sys.exit(0)
    b.ops.export_scene.fbx(filepath=str(out/'Fragments.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
    b.ops.wm.read_factory_settings(use_empty=True)
    b.ops.import_scene.fbx(filepath=str(out/'Fragments.fbx'))
    assert {ob.name for ob in b.context.scene.objects if ob.data.uv_layers.active}=={'Meat','Shard'}
    print('PASS')
else:
    from mathutils import Vector
    obj.location.x=-.77;ch.location.x=.77
    s=b.context.scene
    b.ops.object.camera_add(location=(.1,-3,2))
    cam=s.camera=b.context.object
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=39
    b.ops.object.light_add(type='SUN',rotation=(.5,.4,.1))
    b.context.object.data.energy=5
    s.render.engine='CYCLES';s.cycles.samples=4
    s.render.resolution_percentage=100;s.render.resolution_x=640;s.render.resolution_y=360
    s.render.filepath=str(src.parents[3]/'Library/FragmentPreview.png')
    b.ops.render.render(write_still=True)
