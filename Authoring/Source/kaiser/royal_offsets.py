import bpy as b,numpy as np,json
from mathutils.bvhtree import BVHTree
from pathlib import Path
root=Path(__file__).resolve().parent
s=b.context.scene
obj=b.data.objects['Crick'];rig=obj.find_armature();weapon=b.data.objects['Kingsbane']
def region(ob,match):
 m=ob.data
 allowed=set(g.index for g in ob.vertex_groups if match(g.name))
 verts=set(v.index for v in m.vertices if any(g.group in allowed for g in v.groups))
 faces=[list(p.vertices) for p in m.polygons if all(i in verts for i in p.vertices)]
 idx,flat=np.unique([i for f in faces for i in f],return_inverse=True)
 polys=[];n=0
 for f in faces:polys.append(flat[n:n+len(f)].tolist());n+=len(f)
 def bvh(data):return BVHTree.FromPolygons(data[idx].tolist(),polys)
 return bvh
helmet=region(obj,lambda k:k=='Visor')
dress=region(obj,lambda k:k in ('Hip1','Knee1'))
lion=region(obj,lambda k:k=='Guard-1')
pole=region(weapon,lambda k:k=='Mace')
def coords(ob):
 data=ob.evaluated_get(b.context.evaluated_depsgraph_get()).data
 a=np.empty(len(data.vertices)*3,'f');data.vertices.foreach_get('co',a)
 return a.reshape(-1,3)
audit={}
for clip,frames in [('Vigil',[0,30,60,90]),('Walk',range(0,39,4)),('Sprint',range(0,27,4)),('Fault',range(0,41,4)),('Left',range(0,38,3)),('Right',range(0,38,3))]:
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 notes={}
 for i in frames:
  s.frame_set(i+1);v=coords(obj)
  count=len(helmet(v).overlap(dress(v)))
  clash=len(lion(v).overlap(pole(coords(weapon))))
  h=helmet(v);l=lion(v);m=coords(weapon)
  if count:count=next((j for j in range(2,25,2) if not h.overlap(dress(v-[j*.01,0,0]))),99)
  if clash:clash=next((j for j in range(2,29,2) if not l.overlap(pole(m+[0,0,j*.01]))),99)
  notes[i]=[count,clash]
 audit[clip]=notes
 print(clip,notes,flush=True)
(root/'RoyalOffsets.json').write_text(json.dumps(audit,indent=2))


