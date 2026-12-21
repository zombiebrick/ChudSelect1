"""Blender -b <rigged Ben source> -P eat.py -- --preview --quick
Adds only BEN_Eat. Overlay the upper body for 1.65 seconds (0 to 1 normalized).
The held prop shown in the preview is illustrative only. Unity owns the food."""
import bpy as b,sys
from math import *
from mathutils import Vector as V, Matrix, Euler
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[2]
docs=root/'Docs/Champions/burger/Previews'
scene=b.context.scene
rig=b.data.objects['BenRig']
base,alt=[b.data.objects[k] for k in ('BenEveryday','BenGlider')]
bones=rig.pose.bones
def ramp(t,a,z):
 k=min(1,max(0,(t-a)/(z-a)))
 return k*k*(3-2*k)
def smooth(u,a,b,c):
 return ramp(u,a,b)*(1-ramp(u,b,c))
def turn(k,x=0,y=0,z=0):
 q=bones[k];axis=q.bone.matrix_local.to_3x3()
 q.rotation_quaternion=(axis.inverted()@Euler(tuple(map(radians,(x,y,z)))).to_matrix()@axis).to_quaternion()

def palm(target,strength):
 arm,fore,hand=[bones[k+'1'] for k in ('Arm','Glove','Fist')]
 point=hand.head.lerp(target,strength)
 l=(fore.head-arm.head).length;r=(hand.head-fore.head).length
 delta=point-arm.head;f=delta.normalized()
 length=min(l+r-.003,delta.length)
 t=(l*l-r*r+length*length)/(2*length)
 pole=V((.95,.33,-.95))
 elbow=arm.head+f*t+(pole-f*pole.dot(f)).normalized()*sqrt(max(0,l*l-t*t))
 for joint,tip,p in ((arm,fore,elbow),(fore,hand,point)):
  mat=joint.matrix.copy()
  rot=(tip.head-joint.head).rotation_difference(p-joint.head)
  joint.matrix=Matrix.Translation(joint.head)@rot.to_matrix().to_4x4()@Matrix.Translation(-joint.head)@mat
  b.context.view_layer.update()
 palm=Euler((radians(80),0,radians(45))).to_matrix()
 neutral=hand.matrix.to_3x3().to_quaternion()
 posed=(palm@hand.bone.matrix_local.to_3x3()).to_quaternion()
 hand.matrix=Matrix.Translation(hand.head)@neutral.slerp(posed,strength).to_matrix().to_4x4()
 b.context.view_layer.update()
 return (point-hand.head).length

def bite(u):
 bring=ramp(u,.11,.31);draw=ramp(u,.39,.535);hold=ramp(u,0,.12)*(1-ramp(u,.52,.72))
 wind=smooth(u,.115,.28,.39)
 snap=smooth(u,.301,.395,.49)
 chew=sin(10*pi*(u-.4)/.38)*ramp(u,.38,.44)*(1-ramp(u,.72,.793))
 gulp=smooth(u,.758,.845,.96);settle=smooth(u,.85,.935,1)
 arc=sin(pi*bring)
 turn('Body',-7*wind+7*snap-4*gulp,2*hold,4*hold)
 turn('Chest',-4*wind+2*snap+1.8*chew-5*gulp,0,-7*hold)
 turn('Neck',-7*wind+4*snap+2*chew-6*gulp,2*chew,4*hold)
 turn('Head',-14*wind+9*snap+8*chew-14*gulp+9*settle,7*gulp+3*wind,6*hold)
 turn('Clavicle1',0,-9*bring*(1-draw),-10*hold)
 turn('Arm-1',-10+16*wind-9*snap,12*hold,8*hold)
 turn('Glove-1',12+13*wind-4*snap,0,0)
 turn('Fist-1',-5*hold,2*chew)
 turn('Glove1',-14)
 b.context.view_layer.update()
 mouth=bones['Head'].matrix@bones['Head'].bone.matrix_local.inverted()@V((0,-.231,2.16))
 carry=V((.36,-.53,1.54))
 bite=mouth+V((.055,-.14,-.14))
 pos=carry.lerp(bite,bring)
 pos.y-=.081*arc
 pos=pos.lerp(V((.45,-.37,1.61)),draw)
 error=palm(pos,hold)
 if abs(u-.26)<.0001 or abs(u-.3)<.0001 or abs(u-.38)<.0001:
  print('u',u,'Fist1',bones['Fist1'].head[:],'Mouth',mouth[:])
 return error

if 'BEN_Eat' in b.data.actions:b.data.actions.remove(b.data.actions['BEN_Eat'])
action=b.data.actions.new('BEN_Eat');action.use_fake_user=True
rig.animation_data.action=action
prior={};worst=0
for frame in range(51):
 for q in bones:q.matrix_basis=Matrix.Identity(4)
 worst=max(worst,bite(frame/50))
 for q in bones:
  if q.name.startswith(('Hip','Knee','Foot','Meal','Vintage','Root')):continue
  r=q.rotation_quaternion
  if frame and prior[q.name].dot(r)<0:r.negate()
  prior[q.name]=r.copy()
  q.keyframe_insert('rotation_quaternion',frame=frame+1)
print('Palm residual:',worst)
rig.animation_data.action=b.data.actions['BEN_Idle'];scene.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_17_Eat.blend'),copy=True)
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
 base.hide_render=False;alt.hide_render=True

 rig.animation_data.action=action
 treat=b.data.objects['Treat']
 for f in [7,14,16,20,26,42]:
  scene.frame_set(f)
  treat.hide_render=f>20
  treat.location=bones['Fist1'].head+V((-.055,.035,.14))
  render('Eat'+str(f),44,f,480,540,1.86,(0,-.14,1.84))
