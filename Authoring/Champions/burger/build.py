import bpy as b,sys
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parent
out=root/'Build'
out.mkdir(exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
blend=root/'Source/Ben.blend'
if blend.exists():
 b.ops.wm.open_mainfile(filepath=str(blend))
else:
 b.ops.import_scene.gltf(filepath=str(root.parents[2]/'PortReference/Reference/app/assets/burgerPhoto.glb'))
objects=b.data.objects
for o in objects:
 print(o.name,tuple(round(x,2) for x in o.matrix_world.translation),o.data.color_attributes.keys() if o.type=='MESH' else '-')
print([(i.name,i.size[:]) for i in b.data.images])
import shutil
source=root/'Source'
source.mkdir(exist_ok=True)
scene=b.context.scene
scene.unit_settings.system='METRIC'
names={o.name:o.parent.name if o.parent else None for o in objects}
assert len(names)==31
im=b.data.images['ben']
im.file_format='PNG'
im.save(filepath=str(out/'Face.png'),save_copy=True)
if not blend.exists():
 b.ops.wm.save_as_mainfile(filepath=str(blend))
fbx=str(out/'Ben.fbx')
b.ops.export_scene.fbx(filepath=fbx,axis_forward='-Z',axis_up='Y',colors_type='LINEAR',bake_anim=False,add_leaf_bones=False)
for o in objects:
 o.hide_render=o.name.startswith(('Coat','Hat','Treat'))
 if o.name!='BenFace':
  m=o.active_material
  if not m.node_tree.nodes.get('Vertex Color'):
   v=m.node_tree.nodes.new('ShaderNodeVertexColor')
   v.layer_name='Color'
   m.node_tree.links.new(v.outputs[0],m.node_tree.nodes.get('Principled BSDF').inputs[0])
scene.render.engine='CYCLES'
scene.cycles.samples=5
scene.render.resolution_x=400
scene.render.resolution_y=480
scene.world=b.data.worlds.new('Studio')
scene.world.color=(.32,.38,.5)
b.ops.object.camera_add(location=(2,-7,3))
cam=scene.camera=b.context.object
cam.rotation_euler=(Vector((0,0,1.35))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=3.3
b.ops.object.light_add(type='AREA',location=(-2,-4,5))
light=b.context.object
light.rotation_euler=(Vector((0,0,1.5))-light.location).to_track_quat('-Z','Y').to_euler()
light.data.energy=450
light.data.size=4
scene.render.filepath=str(out/'Preview.png')
b.ops.render.render(write_still=True)
for o in objects:
 if o.type=='MESH':
  o.hide_render=o.name.startswith(('Hair','Hoodie','Sleeve','ArmCloth','Treat'))
for key in ['Arm1','Glove1','Hip1','Hip-1']:
 objects[key].rotation_mode='XYZ'
objects['Arm1'].rotation_euler.x=-1.15
objects['Glove1'].rotation_euler.x=-.55
objects['Hip1'].rotation_euler.x=-.42
objects['Hip-1'].rotation_euler.x=.42
scene.render.filepath=str(out/'Glide.png')
b.ops.render.render(write_still=True)
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=fbx,colors_type='LINEAR')
assert abs(b.data.objects['Head'].matrix_world.translation.z-2.1)<.02
for o in b.data.objects:
 assert (o.parent.name if o.parent else None)==names[o.name]
 assert o.data.uv_layers if o.name=='BenFace' else o.data.color_attributes
assert len(b.data.objects)==len(names)
if '--publish' in sys.argv:
 for f in ['Ben.fbx','Face.png']:
  shutil.copyfile(out/f,root.parents[2]/'Assets/ChudSelect/Champions/burger/Resources/Ben'/f)


