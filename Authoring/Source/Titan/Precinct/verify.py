import bpy as b
from pathlib import Path
import json
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Precinct.fbx'))
report=json.loads((d/'audit6.json').read_text())
obs=[o for o in b.context.scene.objects if o.type=='MESH']
assert len(obs)==16
for o in obs:
    assert o.name in report and o.data.uv_layers and len(o.data.loop_triangles)==report[o.name][1]
    assert min((o.matrix_world@v.co).xy.length for v in o.data.vertices)>36
print('PASS',len(obs),'Precinct meshes, UVs, triangle totals, clearance')
