import bpy as b
m=b.data.objects['Mogkaiser']
r=m.find_armature()
print(len(m.data.polygons),m.data.color_attributes[0].domain)
for i in m.vertex_groups:
 v=[p for p in m.data.vertices if any(g.group==i.index for g in p.groups)]
 if v:print(i.name,len(v),[tuple(round(f(p.co[k] for p in v),3) for k in range(3)) for f in (min,max)],tuple(round(x,3) for x in r.data.bones[i.name].head_local))
