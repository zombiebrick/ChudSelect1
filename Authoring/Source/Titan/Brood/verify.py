"""Run with blender -b --factory-startup -P after publishing."""
from pathlib import Path
import bpy as b
d=Path(__file__).parent
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Hatchling.fbx'),colors_type='LINEAR')
o,=[x for x in b.context.scene.objects if x.type=='MESH']
m=o.data
assert m.color_attributes and len(m.vertices)==2198
assert len(m.loop_triangles)==4272
assert len(m.materials)==1
assert sum(1 for loop in m.uv_layers.active.data if loop.uv.x>.01 and loop.uv.y>.01)>600
for key in ('Twist','Roll','Left','Right','Gape','Breath','Coil','Strike','Flinch','Emerge','Burst'):
    k=m.shape_keys.key_blocks[key]
    assert abs(k.value)<.001
    assert max((v.co-w.co).length for v,w in zip(k.data,m.vertices))>.06
assert 1.4<o.dimensions.x<1.6 and .9<o.dimensions.z<1
print('PASS Blender hatchling channels, offsets, triangle count and scale')
