"""Inspect the connected components in the editable sources before export."""
import bpy,bmesh,json
from pathlib import Path
folder=Path(__file__).resolve().parent
report={}
for name in ('Chuddle','Knight'):
    bpy.ops.wm.open_mainfile(filepath=str(folder.parent/'Source/AramProps'/(name+'.blend')))
    islands=[]
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    for o in meshes:
        bm=bmesh.new()
        bm.from_mesh(o.data)
        remaining=set(bm.verts)
        while remaining:
            stack=[remaining.pop()]
            size=0
            while stack:
                v=stack.pop()
                size+=1
                for edge in v.link_edges:
                    other=edge.other_vert(v)
                    if other in remaining:
                        remaining.remove(other)
                        stack.append(other)
            islands.append(size)
        bm.free()
    report[name]=dict(objects=len(meshes),islands=len(islands),largest=max(islands),vertices=sum(islands),armatures=len(bpy.data.armatures))
print(report)
(folder/'topology.json').write_text(json.dumps(report,indent=2))
