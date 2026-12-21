"""Blender -b Authoring/Source/burger/Ben_18_Supper.blend -P lean.py -- --preview
Tilt only the four sprint takes. Maintain hand pump, head horizon and stride contacts."""
import bpy as b,sys
from math import *
from mathutils import Vector as V, Matrix, Quaternion
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[2]
docs=root/'Docs/Champions/burger/Previews'
scene=b.context.scene
rig=b.data.objects['BenRig']
base,alt=[b.data.objects[k] for k in ('BenEveryday','BenGlider')]
bones=rig.pose.bones
assert Path(b.data.filepath).name=='Ben_18_Supper.blend'
previous=rig.animation_data.action
time=scene.frame_current
names=list(b.data.actions.keys())
shapes={o.name:list(o.data.shape_keys.key_blocks.keys()) for o in (base,alt)}
print('Preserving',len(names),'takes, shape keys',shapes)
edited=['Body','Spine','Chest','Neck','Head','Arm1','Arm-1']
for suffix,amount in [('',31),('Right',22),('Left',22),('Back',19)]:
 action=b.data.actions['BEN_Sprint'+suffix]
 rig.animation_data.action=action
 frames=range(1,34)
 originals=[]
 for frame in frames:
  scene.frame_set(frame)
  originals.append({k:bones[k].rotation_quaternion.copy() for k in bones.keys()})
 assert tuple(action.frame_range)==(1,33)
 for frame,pose in zip(frames,originals):
  phase=(frame-1)/32*tau
  # Drive through the hips into each push, ease the torso just before touchdown.
  pitch=amount-4.3*cos(phase*2-.32)
  offsets=[.84,.12,.04,-.5,-.4,-.78,-.82]
  for k,ratio in zip(edited,offsets):
   bone=bones[k]
   axis=bone.bone.matrix_local.to_3x3().inverted()@V((1,0,0))
   bone.rotation_quaternion=Quaternion(axis,radians(pitch*ratio))@pose[k]
   bone.keyframe_insert('rotation_quaternion',frame=frame)
 lean=[]
 for frame,pose in zip(frames,originals):
  scene.frame_set(frame)
  for k,v in pose.items():
   q=bones[k].rotation_quaternion
   if k not in edited and k.startswith(('Hip','Knee','Foot')):
    assert abs(v.dot(q))>.99999,(action.name,frame,k)
   if frame==1:pose[k]=q.copy()
   if frame==33:assert abs(originals[0][k].dot(q))>.99998,(action.name,frame,k)
  delta=bones['Neck'].head-bones['Body'].head
  lean.append(degrees(atan2(-delta.y,delta.z)))
 print(action.name,'pitch range',min(lean),max(lean))
rig.animation_data.action=previous
scene.frame_set(time)
assert names==list(b.data.actions.keys())
assert all(shapes[o.name]==list(o.data.shape_keys.key_blocks.keys()) for o in (base,alt))
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_19_Lean.blend'),copy=True)
if '--preview' in sys.argv:
 scene.render.engine='CYCLES';scene.cycles.samples=5 if '--quick' in sys.argv else 10
 scene.cycles.use_denoising=True;scene.cycles.max_bounces=3
 scene.render.resolution_percentage=60 if '--quick' in sys.argv else 100
 scene.world=b.data.worlds.new('Softbox');scene.world.color=(.19,.205,.25)
 scene.view_settings.view_transform='AgX'
 scene.view_settings.look='AgX - Medium High Contrast'
 def light(p,e,size,c):
  b.ops.object.light_add(type='AREA',location=p);o=b.context.object;o.data.energy=e;o.data.size=size;o.data.color=c
  o.rotation_euler=(V((0,0,1.32))-o.location).to_track_quat('-Z','Y').to_euler()
 light((-3,-4,5),510,3.3,(1,.86,.75));light((4,-2,3),290,3,(.65,.81,1));light((1,2,4),470,2.4,(.8,.91,1))
 b.ops.mesh.primitive_plane_add(size=200);floor=b.context.object
 m=b.data.materials.new('Slate');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.043,.06,.087,1);floor.data.materials.append(m)
 b.ops.object.camera_add();cam=scene.camera=b.context.object;cam.data.type='ORTHO'
 def render(name,yaw=17,frameNo=1,width=800,height=1040,span=3.04,center=(0,-.06,1.32),elev=.205):
  scene.frame_set(frameNo);scene.render.resolution_x=width;scene.render.resolution_y=height
  cam.location=V(center)+V((sin(radians(yaw)),-cos(radians(yaw)),elev))*8
  cam.rotation_euler=(V(center)-cam.location).to_track_quat('-Z','Y').to_euler()
  cam.data.ortho_scale=span;scene.render.filepath=str(docs/(name+'.png'));b.ops.render.render(write_still=True)
 for o in (base,alt):
  for key in list(o.data.shape_keys.key_blocks)[1:]:key.value=0
 base.hide_render=False;alt.hide_render=True

 for k,f,a in [('Sprint',1,77),('Sprint',9,77),('Sprint',16,-70),('SprintRight',3,20),('Sprint',12,175),('SprintLeft',18,-45),('SprintBack',6,80)]:
  rig.animation_data.action=b.data.actions['BEN_'+k]
  render('Lean'+k+str(f),a,f,420,520,3.28)
