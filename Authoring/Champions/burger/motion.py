"""Run on Ben_08_Spaceglider.blend. 30 fps, in place. Gameplay owns travel."""
import bpy as b, sys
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
def turn(k,x=0,y=0,z=0):
 q=bones[k];axis=q.bone.matrix_local.to_3x3()
 q.rotation_quaternion=(axis.inverted()@Euler(tuple(map(radians,(x,y,z)))).to_matrix()@axis).to_quaternion()
def solve(side,target,pole):
 a,d,h=[bones[k+side] for k in ('Arm','Glove','Fist')]
 l=(d.head-a.head).length;r=(h.head-d.head).length
 delta=target-a.head;f=delta.normalized()
 length=min(l+r-.001,delta.length)
 t=(l*l-r*r+length*length)/(2*length)
 elbow=a.head+f*t+(pole-f*pole.dot(f)).normalized()*sqrt(max(0,l*l-t*t))
 for joint,tip,p in ((a,d,elbow),(d,h,target)):
  mat=joint.matrix.copy()
  rot=(tip.head-joint.head).rotation_difference(p-joint.head)
  joint.matrix=Matrix.Translation(joint.head)@rot.to_matrix().to_4x4()@Matrix.Translation(-joint.head)@mat
  b.context.view_layer.update()
 return (target-h.head).length

def brace(kick):
 b.context.view_layer.update()
 anchor=V((-.102,-.32+.036*kick,1.69+.028*kick))
 rot=Matrix.Rotation(radians(-6*kick),3,'X')
 error=solve('-1',anchor,V((-.6,.2,-1)))
 wrist=bones['Fist-1']
 wrist.matrix=Matrix.Translation(wrist.head)@(rot@wrist.bone.matrix_local.to_3x3()).to_4x4()
 b.context.view_layer.update()
 error=max(error,solve('1',anchor+rot@V((.024,-.386,-.012)),V((.75,.18,-1))))
 return error
def leg(side,swing,lift,bend,spread=0):
 knee=lift*48+bend
 turn('Hip'+side,-swing*34-knee*.55,spread)
 turn('Knee'+side,knee)
 turn('Foot'+side,swing*29-knee*.45,-spread)
def animate(name,frames):
 action=b.data.actions.new('BEN_'+name);action.use_fake_user=True
 rig.animation_data.action=action
 worst=0
 for frame in range(frames+1):
  for q in bones:q.matrix_basis=Matrix.Identity(4)
  u=frame/frames;t=u*tau;s=sin(t);c=cos(t);w=sin(pi*u)
  turn('Arm-1',-10);turn('Glove-1',12);turn('Glove1',-8)
  if name in ('SideStep','SideRun'):
   fast=name=='SideRun'
   turn('Body',10 if fast else 6,-6 if fast else -3,5*s)
   turn('Spine',1,2,-7*s);turn('Head',-5,2,2*s)
   turn('Arm1',14*s-8,-8);turn('Glove1',-32-15*fast)
   turn('Arm-1',-12-5*s,4);turn('Glove-1',17+3*s)
   for sign in (-1,1):
    side=str(sign)
    # Right foot leads, left foot gathers. Reverse time to travel left.
    lift=max(0,-sign*c)
    knee=16+10*fast+lift*(26+14*fast)
    spread=-sign*(7+(14+5*fast)*s)
    turn('Hip'+side,-knee*.54+sign*5,spread,-sign*7)
    turn('Knee'+side,knee)
    turn('Foot'+side,-knee*.46-sign*5+lift*5,-spread)
  elif name in ('Walk','Sprint','Low','Skate'):
   sprint=name=='Sprint';low=name=='Low';skate=name=='Skate'
   swing=s*(1.02 if sprint else .43 if low else .76)
   turn('Body',19 if low else 13 if sprint else 5,3*s,8*s)
   turn('Spine',-5 if low else 1,3*s,-12*s)
   turn('Chest',1.6*cos(2*t),0,-5*s)
   turn('Neck',-3,-2*s,5*s);turn('Head',-8 if low or sprint else -3,-2*s,4*s)
   turn('Arm1',24*swing-9*sprint,7*s);turn('Glove1',-20-30*sprint)
   turn('Arm-1',-13-9*swing,-6*s);turn('Glove-1',13+5*swing)
   for sign in (-1,1):
    side=str(sign);turn('Clavicle'+side,0,sign*3*c,sign*4*s)
    leg(side,sign*swing,max(0,c*sign)*(.4 if low else 1),72 if low else 23 if skate else 11 if sprint else 7,sign*(9+8*s*sign) if skate else 0)
  elif name in ('Fire','Sixth'):
   kick=sin(min(1,u*2.7)**.65*pi)*(.7 if name=='Fire' else 1.3)
   turn('Body',5-4*kick,1,-9);turn('Spine',-3*kick,0,-12)
   turn('Chest',2-4*kick,0,-13+4*kick);turn('Neck',0,0,17);turn('Head',-3+3*kick,4,17)
   turn('Clavicle1',0,-4,-8);turn('Clavicle-1',0,5*kick,6)
   leg('1',.24,0,18+9*kick);leg('-1',-.24,0,18+5*kick)
   worst=max(worst,brace(kick))
  elif name=='Chud':
   turn('Body',18+2*s,3,-22);turn('Spine',10+2*c,5,-9);turn('Chest',5+2*s,0,4)
   turn('Neck',8+3*sin(t*2),-5,12);turn('Head',10+4*c,4,8*s)
   turn('Clavicle1',0,0,-19);turn('Clavicle-1',0,0,12)
   turn('Arm1',-48+4*c,10,22);turn('Glove1',-89+7*sin(3*t),-16,-21)
   turn('Arm-1',-44-4*c,2,10);turn('Glove-1',14+6*cos(2*t),0,13)
   turn('Fist1',-12+8*s,0,7*c);turn('Fist-1',4,0,-6)
   leg('1',.16,0,40);leg('-1',-.14,0,47)
  elif name=='Pull':
   lean=max(0,min(1,(.36-u)*8))
   tug=sin(t*3-2.8)*max(0,min(1,(u-.20)*10))
   turn('Body',22*lean+4*tug,4*tug,6*lean);turn('Spine',12*lean,2*tug)
   turn('Neck',-16*lean);turn('Head',-18*lean-6*tug,6*lean,12*tug)
   turn('Arm1',12*lean+5*tug,-12);turn('Glove1',-28+12*tug)
   turn('Arm-1',-66+48*lean+32*tug,12,4);turn('Glove-1',12-12*tug)
   turn('Fist-1',3*tug);turn('Clavicle-1',0,7*tug);turn('Chest',0,0,-7*tug)
   leg('1',.14,0,18+10*tug);leg('-1',-.14,0,15+9*tug)
  elif name=='Jump':
   turn('Body',14*c-5,4*s,8*s);turn('Spine',-6*s);turn('Chest',-9*w)
   turn('Head',-6*c-9*s);turn('Arm1',23*s-21*w,-43*w);turn('Glove1',-23*w)
   turn('Arm-1',-14-20*w,22*w);turn('Glove-1',12+12*w)
   leg('1',.78*w,0,63*w);leg('-1',-.65*w,0,72*w)
  elif name=='Land':
   turn('Body',24*w,0,-8*w);turn('Chest',6*w);turn('Head',-16*w)
   turn('Arm1',-34*w,-24*w);turn('Glove1',-28*w);turn('Glove-1',-12*w)
   for side in ('1','-1'):leg(side,0,0,59*w)
  else:
   toss=name=='Toss';slam=name=='Stomp';bell=name=='Alarm';launch=name=='Launch';death=name=='Fall'
   wind=sin(pi*min(1,u*2.5));snap=sin(pi*max(0,(u-.4)/.6))
   if death:wind=0;snap=w=u
   bend=(28*wind+54*snap if slam else 34*wind if launch else 80*w if death else 12*w)
   twist=(22*wind-32*snap) if toss else 14*s
   turn('Body',bend*.34-13*launch*snap,6*s,twist*.43)
   turn('Spine',-8*wind+6*snap,4*w,twist*.32);turn('Chest',-4*s,0,twist*.25)
   turn('Neck',-5*w,0,-twist*.4);turn('Head',-bend*.27+25*death*u,5*s,-twist*.53)
   turn('Clavicle1',0,-9*w,-8*snap);turn('Clavicle-1',0,6*w,4*snap)
   turn('Arm1',36*wind-102*snap if toss else (-87 if bell else -70 if slam else -40)*w,-(55 if launch else 15)*w)
   turn('Glove1',-56*wind-8*snap if toss else -44*w,0,26*bell*sin(3*t))
   turn('Arm-1',-10-(70 if launch else 22)*wind+19*snap,20*w)
   turn('Glove-1',12-28*wind+11*snap);turn('Fist-1',-6*snap,0,10*s)
   leg('1',.34*w,wind if slam else 0,bend);leg('-1',-.25*w,0,bend)
  for q in bones:
   if q.name not in ('Root','Meal','Vintage'):
    q.keyframe_insert('rotation_quaternion',frame=1+frame)
 print(name,'Grip residual',worst,flush=True)
handling='--handling' in sys.argv
takes=dict(Walk=30,Sprint=22,SideStep=30,SideRun=24,Fire=8,Sixth=10)
if not handling:takes.update(Low=36,Skate=36,Jump=24,Land=10,Toss=17,Chud=27,Pull=90,Alarm=21,Launch=20,Fall=13)
for name,frames in takes.items():
 if handling and 'BEN_'+name in b.data.actions:b.data.actions.remove(b.data.actions['BEN_'+name])
 animate(name,frames)
for q in bones:q.matrix_basis=Matrix.Identity(4)
rig.animation_data.action=b.data.actions['BEN_Idle'];scene.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger'/('Ben_12_Handling.blend' if handling else 'Ben_10_Encore.blend')),copy=True)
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
def show(coat):
 base.hide_render=coat;alt.hide_render=not coat


if handling:
 show(False)
 for k,f in [('SideRun',7),('SideStep',16),('Fire',2)]:
  rig.animation_data.action=b.data.actions['BEN_'+k]
  render('Handling'+k,15,f,520,640,3.25)
 raise SystemExit
for k,f in [('Chud',10),('Pull',38)]:
 show(k=='Launch')
 rig.animation_data.action=b.data.actions['BEN_'+k]
 render('Pose'+k,40 if k=='Fire' else -36,f,500,600,3.12)
