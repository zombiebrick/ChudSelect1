import bpy as b,sys,json
from pathlib import Path
from mathutils import Vector
from math import pi
root=Path(__file__).resolve().parent
b.context.preferences.filepaths.save_version=0
b.context.preferences.filepaths.file_preview_type='NONE'
for name in ['Warden','Mog']:
 b.ops.wm.open_mainfile(filepath=str(root/('10-'+name+'.blend')))
 s=b.context.scene;rig=b.data.objects['Regalia'];p=rig.pose.bones
 def update():b.context.view_layer.update()
 s.frame_set(4)
 results={}
 for k in ('Elbow-1','Elbow1','Knee-1','Knee1'):
  joint=p[k]
  c=joint.constraints['IK override'];goal=p[c.subtarget]
  update();loc=joint.head.copy()
  c.influence=1;update()
  best=(100,0)
  for i in range(-16,17):
   c.pole_angle=pi*i/16;update()
   best=min(best,((joint.head-loc).length,c.pole_angle))
  c.pole_angle=best[1];update()
  init=(joint.tail-goal.head).length
  off=goal.location.copy();goal.location+=Vector((.012,0,.022));update()
  moved=(joint.tail-goal.head).length
  print(name,k,init,moved,best,flush=True)
  results[k]=[init,moved,*best]
  assert init<.003 and moved<.004
  goal.location=off;c.influence=0;update()
 s.frame_set(1)
 (root/('Royal'+name+'IK.json')).write_text(json.dumps(results,indent=2))
 b.ops.wm.save_as_mainfile(filepath=str(root/('11-'+name+'.blend')))

