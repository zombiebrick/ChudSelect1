import bpy as b,numpy as np
for o in b.data.objects:
 p=np.array([o.matrix_world@v.co for v in o.data.vertices])
 a=o.data.color_attributes.active_color
 print(o.name,len(p),p.min(0).round(3),p.max(0).round(3),np.mean([c.color[:3] for c in a.data],0).round(3) if a else '-')
print([(i.name,bool(i.packed_file)) for i in b.data.images])
