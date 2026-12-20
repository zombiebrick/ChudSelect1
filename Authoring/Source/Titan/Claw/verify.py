import bpy as b
from pathlib import Path
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(d/'Claw.fbx'))
m=[o for o in b.context.scene.objects if o.type=='MESH']
assert len(m)==1
o=m[0]
assert len(o.data.vertices)==37775
assert len(o.data.uv_layers)==1
k=o.data.shape_keys.key_blocks
assert list(k.keys())==['Basis','Close','Crush']
assert k['Close'].value==k['Crush'].value==0
for i in [89*96+47+151*96,89*96+47+303*96]:
    cap=sum((k["Close"].data[i+j].co for j in range(1,96)), k["Close"].data[i].co.copy())/96
    print("Closed tip",cap)
    assert abs(cap.x+29.98)<.001 and abs(cap.z-.14)<.09
print("PASS reimport")
