"""Run inside Blender with -b -P to sample the closed pincer at its gameplay angle."""
import bpy as b
from pathlib import Path
import json
here=Path(__file__).resolve().parent
b.ops.wm.open_mainfile(filepath=str(here.parent/'Claw/CathedralSweep.blend'))
mesh=next(o for o in b.context.scene.objects if o.type=='MESH' and o.data.shape_keys)
points=mesh.data.shape_keys.key_blocks['Close'].data
heights=[]
for run in range(31):
    # 0.16 is the same rounded tangent as the gameplay ramp. Sample over a boot radius.
    top=max(p.co.z for p in points if abs(p.co.x+29.98-run)<.24)
    heights.append(round(-.14-.57+.16*run+top*.987,2))
assert 0<heights[1]<1 and max(heights)<10 and heights[-1]>8
(here/'support.json').write_text(json.dumps(heights))
print('TineTop heights relative to AimY',heights)
# Verify Vespers.shader axial() on both jaws and the wrist, excluding UV cap gutters.
counts=[0]*8
error=0
for face in mesh.data.polygons:
    if len(face.vertices)!=4:continue
    for index in face.loop_indices:
        v=mesh.data.uv_layers.active.data[index].uv.y*3
        band=int(v)
        run=30-((v-band-.024)/.952*(19 if band else 11)+(11 if band else 0))
        real=29.98+points[mesh.data.loops[index].vertex_index].co.x
        error=max(error,abs(real-run))
        counts[min(7,max(0,int(run/4)))]+=1
print('4m section samples',counts,'maximum rest-space error in metres',error)
assert min(counts)>0 and error<.021
