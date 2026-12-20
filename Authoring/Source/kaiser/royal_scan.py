import bpy,bmesh
obj=next(o for o in bpy.context.scene.objects if o.type=='MESH')
bm=bmesh.new();bm.from_mesh(obj.data)
g=bm.verts.layers.deform.active
S={v for v in bm.verts if obj.vertex_groups[list(v[g].keys())[0]].name=='Helm'}
parts=[]
while S:
 q=[S.pop()]
 for v in q:
  for e in v.link_edges:
   other=e.other_vert(v)
   if other in S:S.remove(other);q.append(other)
 parts.append((len(q),tuple(round(min(v.co[i] for v in q),3) for i in range(3)),tuple(round(max(v.co[i] for v in q),3) for i in range(3))))
print(sorted(parts,reverse=True)[:12])
