"""Split the 51 by 65 pleated grid from the coat for runtime cloth simulation."""
import bpy as b, bmesh,sys
from pathlib import Path
root=Path(__file__).resolve().parent
name=sys.argv[-1]
o=next(o for o in b.context.scene.objects if o.type=='MESH' and o.vertex_groups.get('CapeMid'))
b.ops.object.select_all(action='DESELECT')
o.select_set(True)
b.context.view_layer.objects.active=o
bm=bmesh.new();bm.from_mesh(o.data)
groups=bm.verts.layers.deform.active
queue=[next(v for v in bm.verts if o.vertex_groups['CapeMid'].index in v[groups])]
seen=set(queue)
for v in queue:
 for edge in v.link_edges:
  near=edge.other_vert(v)
  if near not in seen:seen.add(near);queue.append(near)
print('Cape vertices',len(seen))
assert len(seen)==51*65
for f in bm.faces:f.select_set(False)
for e in bm.edges:e.select_set(False)
for v in bm.verts:v.select_set(v in seen)
bm.select_mode={'VERT'};bm.select_flush_mode()
bm.to_mesh(o.data);bm.free()
before=set(b.data.objects)
b.ops.object.mode_set(mode='EDIT');b.ops.mesh.separate(type='SELECTED');b.ops.object.mode_set(mode='OBJECT')
cloth,=set(b.data.objects)-before
cloth.name='Brocade'
assert len(cloth.data.vertices)==3315
assert len(cloth.data.polygons)==3200
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(root/('13-'+name+'.blend')))
b.ops.export_scene.fbx(filepath=str(root/'Refined'/('Mantle'+name+'.fbx')),axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
 add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,colors_type='LINEAR',path_mode='STRIP')
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(root/'Refined'/('Mantle'+name+'.fbx')))
assert len(b.data.objects['Brocade'].data.vertices)==3315
assert len(next(x for x in b.data.objects if x.type=='ARMATURE').data.bones)==60
print('PASS mantle and rig',name)