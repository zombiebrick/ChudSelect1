from pathlib import Path
import bpy as b, json
from mathutils import Vector
d=Path(__file__).resolve().parent
def load(asset):
    b.ops.wm.read_factory_settings(use_empty=True)
    b.ops.import_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan'/(asset+'.fbx')))
load('Keystone')
k=b.data.objects['Keystone']
assert k.location.length<.001
assert (k.dimensions-Vector((2.7,2.4,1.5))).length<.001
assert len(k.data.loop_triangles)==1796 and k.data.uv_layers
print('PASS Keystone bounds, pivot and UV')
load('Ward')
audit=json.loads((d/'audit.json').read_text())
assert len(audit)==51 and sum(key.startswith('Fracture_') for key in audit)==42
assert sum(item[1] for item in audit.values())==150996
for key,data in audit.items():
    m=b.data.objects[key].data
    assert len(m.loop_triangles)==data[1] and len(m.uv_layers)==1
    assert set(material.name for material in m.materials)==set(data[2])
for k in range(4):assert any(name.startswith(f'Fracture_{k}_') for name in audit)
print('PASS Ward meshes',len(audit),'triangles',sum(i[1] for i in audit.values()))
deps=b.context.evaluated_depsgraph_get()
count=0
def sample(x,z,h):
    global count
    ok,p,*_=b.context.scene.ray_cast(deps,Vector((x,-z,18)),Vector((0,0,-1)))
    assert ok and abs(p.z-h)<.05,(x,z,h,p)
    count+=1
for a in (-1.7,.08,1.7):
    for i in range(24):sample(40+a,-33.75+i*.5,.125+i*.25)
    for i in range(48):sample(40+a,-5.75+i*.5,6+(.5+i)/12)
    for i in range(40):sample(14.25+i*.5,24+a,.125+i*.25)
    for i in range(11):sample(23.24+i,-14+a,6)
    for z,h in ((-14,6),(24,10)):
        for u in (-3.39,-1.7,1.7,3.39):sample(40+u,z+a,h)
print('PASS Ward route rays',count)
