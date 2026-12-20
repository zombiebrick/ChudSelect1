"""Reimport the actual Unity payload without launching Unity."""
import bpy,bmesh,json,math,sys
from pathlib import Path
here=Path(__file__).resolve().parent
res=here.parents[3]/'Assets/ChudSelect/Champions/rat/Resources/DanielHarbour'
if '--stage' in sys.argv: res=here
for f in ('LanternQuay.fbx','Patina.png'):
    assert (res/f).read_bytes()==(here/f).read_bytes()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(res/'LanternQuay.fbx'))
report={}
for obj in bpy.context.scene.objects:
    mesh=obj.data
    bm=bmesh.new()
    bm.from_mesh(mesh)
    boundaries=sum(1 for e in bm.edges if not e.is_manifold)
    winding=sum(1 for e in bm.edges if e.is_manifold and not e.is_contiguous)
    assert boundaries==0 and winding==0,obj.name
    assert all(len(f.verts)==3 and f.calc_area()>1e-9 for f in bm.faces),obj.name
    assert mesh.color_attributes
    report[obj.name]=dict(triangles=len(mesh.loop_triangles),boundaries=boundaries,winding=winding)
    bm.free()
assert len(report)==16
print(report)
print('Triangles',sum(item['triangles'] for item in report.values()))
for i in range(4):
    sx=1 if i in (0,3) else -1
    sy=1 if i in (0,1) else -1
    for j in range(36):
        a=(2*j/35-1)*1.345
        x=sx*6.25*math.sin(a)
        y=1.34+sy*1.09*math.sin(a)+.18*math.cos(2*a)
        z=6.25*math.cos(a)
        assert math.hypot(x,z)<6.4 and z>.22*6.25 and y>0
        if j==0: start=(x,y)
    assert abs(x-start[0])>12 and abs(y-start[1])>2
(here/'topology.json').write_text(json.dumps(report,indent=2))
