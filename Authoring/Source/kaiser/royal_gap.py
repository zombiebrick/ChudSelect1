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
for clip in ['Walk','Sprint','Left']:
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 indices=[v.index for v in weapon.data.vertices if .23<v.co.z<1.24]
 for i in (0,7,13,21):
  s.frame_set(i+1);v=coords(obj);l=lion(v);m=coords(weapon)
  print(clip,i,min(l.find_nearest(tuple(p))[-1] for p in m[indices]),flush=True)
