import bpy as b,json
from pathlib import Path
from mathutils import Vector
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Keep.fbx'))
for key,data in json.loads((d/'audit.json').read_text()).items():
    obj=b.data.objects[key]
    assert key.startswith('Fracture_') and len(obj.data.loop_triangles)==data[1] and len(obj.data.uv_layers)>0
def surface(x,z,h):
    scene=b.context.scene
    found,location,*_=scene.ray_cast(b.context.evaluated_depsgraph_get(),Vector((x,-z,12)),Vector((0,0,-1)))
    assert found and abs(location.z-h)<.05,(x,z,h,location)
for i in range(20):
    for x in (-2,-.7,1.8):
        surface(x,-13.75+.5*i,.15+i*.3)
for x in (-3.75,-.3,3.75):
    for z in (-3.5,.4,3.5):surface(x,z,6)
print('PASS 30 fractures, 69 walk surface rays')
