"""Check lane clearances against authored scenery. Run with Parish.blend open."""
import bpy
import json
from pathlib import Path
def width(z):
    return 11+7*max(0,min(1,(30-abs(z))/18))
report={}
for ob in bpy.context.scene.objects:
    if ob.type!="MESH":continue
    if ob.name in ('Toadstool','RuinShop'):
        report[ob.name]=round(min(abs(v.co.y)-100 for v in ob.data.vertices if v.co.z<2.5),4)
    if not ob.name.startswith(('Arcade','FungalBank','GableIron','Escarpment','Branchlets','Scarp','Belfry','Hazel','Fells','Glen','Cirque','Yew','Cloister','Parapet','Brick','Slate','Cottage','Wynd','Terrace','Orchard')):continue
    offsets=[abs(p.x)-width(p.y) for p in (v.co for v in ob.data.vertices) if abs(p.y)<100 and p.z<2.5 and p.z>-.2]
    if offsets:report[ob.name]=round(min(offsets),3)
print(report)
Path(__file__).with_name('clearance.json').write_text(json.dumps(report,indent=2))




