"""Quick rigid-surface check for the right guard and pommel, in armature space."""
from mathutils.bvhtree import BVHTree
def makeRegion(obj,key):
 group=obj.vertex_groups[key].index
 pts={v.index:v.co[:] for v in obj.data.vertices if any(g.group==group for g in v.groups)}
 remap={k:j for j,k in enumerate(pts)}
 faces=[[remap[i] for i in p.vertices] for p in obj.data.polygons if all(i in pts for i in p.vertices)]
 coords=np.array(list(pts.values()))
 def region():
  q,d=pose[key]
  return BVHTree.FromPolygons((coords@np.array(q.to_matrix()).T+np.array(d)).tolist(),faces)
 return region
guard=makeRegion(b.data.objects["Crick"],"Guard1")
shaft=makeRegion(weapon,"Mace")
for alternate in (False,True):
 for clip in ("SweepL","SweepR"):
  hits=[]
  for i in range(81):
   solve(clip,i/80)
   if guard().overlap(shaft()):hits.append(i)
  print(alternate,clip,hits,flush=True)
