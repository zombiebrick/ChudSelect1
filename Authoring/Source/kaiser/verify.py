import bpy as b, numpy as np,json
from pathlib import Path
root=Path(__file__).resolve().parent
def test(mesh,first):
 s=b.context.scene
 def coords(frame):
  s.frame_set(frame)
  m=mesh.evaluated_get(b.context.evaluated_depsgraph_get())
  data=np.empty(len(m.data.vertices)*3,dtype='f')
  m.data.vertices.foreach_get('co',data)
  matrix=np.array(m.matrix_world)
  return data.reshape(-1,3) @ matrix[:3,:3].T+matrix[:3,3]
 initial=coords(first);mask=initial[:,2]<.13
 assert mask.sum()>200
 drift=delta=jump=0;previous=initial
 for i in range(1,121):
  current=coords(first+i)
  assert np.isfinite(current).all()
  drift=max(drift,float(np.max(np.abs(current[mask]-initial[mask]))))
  delta=max(delta,float(np.linalg.norm(current-initial,axis=1).max()))
  jump=max(jump,float(np.linalg.norm(current-previous,axis=1).max()))
  previous=current
 result=dict(footDrift=drift,maxExcursion=delta,maxFrameStep=jump,closure=float(np.max(np.abs(current-initial))))
 print(result,flush=True)
 assert drift<.0001 and delta>.1 and jump<.08 and result['closure']<.0001
 return result
for name in ['Warden','Mog']:
 b.ops.wm.read_factory_settings(use_empty=True)
 b.context.scene.render.fps=30
 b.ops.import_scene.fbx(filepath=str(root/(name+'.fbx')),colors_type='LINEAR',anim_offset=0)
 obj,=[o for o in b.context.scene.objects if o.type=='MESH']
 rig=obj.find_armature()
 first,last=rig.animation_data.action.frame_range
 assert last-first==120
 result=test(obj,int(first))
 (root/(name+'Loop.json')).write_text(json.dumps(result,indent=2))
