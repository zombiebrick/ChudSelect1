import bpy as b
from pathlib import Path
import json
from mathutils.bvhtree import BVHTree
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Precinct.fbx'))
report=json.loads((d/'audit7.json').read_text())
obs=[o for o in b.context.scene.objects if o.type=='MESH']
assert len(obs)==16
for o in obs:
    assert o.name in report and o.data.uv_layers and len(o.data.loop_triangles)==report[o.name][1]
    assert min((o.matrix_world@v.co).xy.length for v in o.data.vertices)>36
    if o.name.startswith('Panorama'):
        mesh=o.data
        points=[o.matrix_world@v.co for v in mesh.vertices]
        rock=BVHTree.FromPolygons(points,[p.vertices[:] for p in mesh.polygons if mesh.materials[p.material_index].name=='Castle'])
        roots=[p for p in mesh.polygons if mesh.materials[p.material_index].name=='Pines'
               and p.normal.z<-.99 and points[p.vertices[0]].xy.length>86]
        assert len(roots)==240,(o.name,len(roots))
        for face in roots:
            for i in face.vertices:
                point=points[i]
                top=rock.ray_cast((point.x,point.y,40),(0,0,-1))[0]
                assert top and top.z>point.z,(o.name,point,top)
print('PASS 960 pine bases beneath stone')
print('PASS',len(obs),'Precinct meshes, UVs, triangle totals, clearance')
