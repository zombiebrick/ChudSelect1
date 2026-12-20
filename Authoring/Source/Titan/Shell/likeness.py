"""Blender 5.3.1, run -P likeness.py [-- publish]. Only writes the Titan branch."""
import bpy as b,bmesh,sys,json,math
from mathutils import Vector as V
from pathlib import Path
d=Path(__file__).resolve().parent
root=d.parents[3]
assets=root/'Assets/ChudSelect/Resources/Titan'
b.ops.wm.open_mainfile(filepath=str(d.parents[1]/'AramProps/Chuddle3.blend'))
b.context.preferences.filepaths.save_version=0
sc=b.context.scene
ob=next(o for o in sc.objects if o.type=='MESH')
ob.modifiers.clear();ob.vertex_groups.clear();ob.parent=None
for o in list(sc.objects):
    if o!=ob:b.data.objects.remove(o,do_unlink=True)
ob.name='Chuddle • Cathedral'
m=ob.data
ob.matrix_world.identity()
# Registration of the two supplied paintings in pixels. Shape follows the
# original jaw and bridge. Never sample the blue background at the temples.
def inv(a,b,x):return min(1,max(0,(x-a)/(b-a)))
def lerp(a,b,t):return a+(b-a)*t
def project(p):
    x,h,z=p.x,p.z,-p.y
    w=abs(x)
    dx=(46 if x<0 else 26)*min(1,w/.045)+(145 if x<0 else 88)*max(0,w-.045)/.273
    u=314+(-1 if x<0 else 1)*lerp(dx,w*(606 if x<0 else 457),inv(.84,.63,h))
    v=(lerp(462,371,inv(.37,.62,h)) if h<.62 else lerp(371,291,inv(.62,.74,h)) if h<.74 else lerp(291,171,inv(.74,.915,h)) if h<.915 else lerp(171,12,inv(.915,1.207,h)))-x*80
    v=lerp(v,164+(0.897-h)*318-x*72,inv(.088,.048,abs(h-.901))*inv(.038,.085,w))
    mask=inv(.648,.797,z)*inv(.399,.316,w)*inv(.398,.473,h)*inv(1.212,1.103,h)
    if x>0:mask*=inv(.36,.282,x)
    return ((364+253*u/512)/716,1-(246+253*v/512)/710),mask
for l in list(m.uv_layers):m.uv_layers.remove(l)
uv=m.uv_layers.new(name='Original portrait')
cover=m.uv_layers.new(name='Mask and light')
uv=m.uv_layers[0];cover=m.uv_layers[1]
col=m.color_attributes['Color']
basis=[v.co.copy() for v in m.vertices]
for l in m.loops:
    i=l.vertex_index
    coord,a=project(basis[i])
    uv.data[l.index].uv=coord
    cover.data[l.index].uv=(a,1-col.data[i].color[3])
uv.active_render=True
m.uv_layers.active_index=0
mat=m.materials[0]
tree=mat.node_tree
tex=tree.nodes.new('ShaderNodeTexImage')
tex.image=b.data.images.load(str(assets/'ChuddlePortrait.png'));tex.image.pack()
mask=tree.nodes.new('ShaderNodeUVMap');mask.uv_map=cover.name
bs=tree.nodes.get('Principled BSDF')
face=tree.nodes.new('ShaderNodeEmission');tree.links.new(tex.outputs[0],face.inputs[0])
mix=tree.nodes.new('ShaderNodeMixShader')
split=tree.nodes.new('ShaderNodeSeparateXYZ')
tree.links.new(mask.outputs[0],split.inputs[0]);tree.links.new(split.outputs[0],mix.inputs[0])
tree.links.new(bs.outputs[0],mix.inputs[1]);tree.links.new(face.outputs[0],mix.inputs[2])
tree.links.new(mix.outputs[0],tree.nodes.get('Material Output').inputs[0])
# Center the new pivot between the eyes. +Y points toward the Unity camera.
for v,p in zip(m.vertices,basis):
    x,y,z=p
    horn=inv(.35,.75,abs(x))*inv(1.04,1.32,z)
    v.co=(-x*71*(1-.31*horn),-(y+.91)*60+horn*12,(z-.915)*67*(1-.20*horn)*(1+.14*inv(.17,.04,abs(z-.915))))
m.update()
ob.shape_key_add(name='Basis')
for name in ('Blink','Watch','Feelers'):ob.shape_key_add(name=name)
keys=m.shape_keys.key_blocks
keys['Watch'].slider_min=-1
for i,p in enumerate(basis):
    x,y,z=p
    f=inv(.345,.21,abs(x))*inv(.028,.095,abs(x))*inv(.083,.03,abs(z-.915))*inv(-.8,-.86,y)
    keys['Blink'].data[i].co.z*=1-.66*f
    keys['Watch'].data[i].co.x+=.44*f
    h=inv(1.03,1.55,z)*inv(.35,.7,abs(x))
    keys['Feelers'].data[i].co+=V((math.copysign(1.45,x),4,-2.6))*h
bm=bmesh.new();bm.from_mesh(m)
todo=set(bm.verts);islands=[]
while todo:
    q=[todo.pop()]
    for v in q:
        for e in v.link_edges:
            w=e.other_vert(v)
            if w in todo:todo.remove(w);q.append(w)
    islands.append(len(q))
audit=dict(vertices=len(m.vertices),triangles=sum(len(p.vertices)-2 for p in m.polygons),bad_edges=sum(not e.is_manifold for e in bm.edges),islands=islands,uv=[u.name for u in m.uv_layers],portrait=list(tex.image.size),keys=keys.keys())
print(audit)
bm.free()
assert len(islands)==1 and audit['bad_edges']==0 and audit['portrait']==[716,710]
(d/'Likeness.json').write_text(json.dumps(audit,indent=2))
sc.world=b.data.worlds.new('Dusk');sc.world.color=(.22,.31,.42)
b.ops.object.light_add(type='SUN',rotation=(-.7,-.49,-.3))
b.context.object.data.energy=3.4
b.ops.object.camera_add(location=(-12,240,27))
cam=sc.camera=b.context.object
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=154
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2
sc.render.resolution_x=900;sc.render.resolution_y=620;sc.render.resolution_percentage=100
sc.render.filepath=str(d/'Likeness.png')
b.ops.object.select_all(action='DESELECT');ob.select_set(True);b.context.view_layer.objects.active=ob
b.ops.wm.save_as_mainfile(filepath=str(d/'Likeness.blend'),compress=True)
if 'publish' in sys.argv:
    b.ops.export_scene.fbx(filepath=str(assets/'Shell.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_mesh_modifiers=False,colors_type='LINEAR',path_mode='STRIP')
else:b.ops.render.render(write_still=True)

