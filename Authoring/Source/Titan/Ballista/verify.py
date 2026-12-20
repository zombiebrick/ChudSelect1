import bpy as b,json
from pathlib import Path
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
for name in ['Ballista','Bolt']:
    b.ops.import_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan'/(name+'.fbx')))
for key,data in json.loads((d/'audit.json').read_text()).items():
    obj=b.data.objects[key]
    assert len(obj.data.loop_triangles)==data[1] and len(obj.data.uv_layers)>0
    print(key,obj.matrix_world.translation,obj.dimensions)
assert abs(b.data.objects['Tiller'].matrix_world.translation.z-1.65)<.001
assert b.data.objects['Quarrel'].matrix_world.translation.length<.001
print('PASS ballista and bolt reimport')
