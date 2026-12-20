import bpy as b, bmesh, numpy as np
for name in ['Hoodie','Coat','Body','Hip1','Foot1','Head','Fist1']:
 o=b.data.objects[name]; m=bmesh.new();m.from_mesh(o.data)
 bmesh.ops.remove_doubles(m,verts=list(m.verts),dist=.00001)
 seen=set(); groups=[]
 for v in m.verts:
  if v in seen: continue
  queue=[v]; seen.add(v)
  for q in queue:
   for e in q.link_edges:
    t=e.other_vert(q)
    if t not in seen: seen.add(t);queue.append(t)
  p=np.array([o.matrix_world@q.co for q in queue])
  groups.append((len(p),p.min(0).round(2),p.max(0).round(2)))
 print(name,len(groups))
 for g in sorted(groups,key=lambda x:-x[0])[:11]:print(*g)
