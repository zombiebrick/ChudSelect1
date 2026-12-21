"""Blender 5.3 -b Ben_12_Handling.blend -P stride.py -- --preview
Works on later versions of the same BenRig. Travel, foot height and flight are resolved in BenView."""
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
def setrot(k,m):
 q=bones[k];axis=q.bone.matrix_local.to_3x3()
 q.rotation_quaternion=(axis.inverted()@m@axis).to_quaternion()
def rot(x=0,y=0,z=0):
 return Euler(tuple(map(radians,(x,y,z)))).to_matrix()
def turn(k,*a):setrot(k,rot(*a))
def smooth(t):
 x=max(0,min(1,t))
 return x*x*(3-2*x)
def stride(name,u,side,dx,dz):
 # Each contact traces back along the direction of travel. During
 # recovery, drive the heel up before throwing the knee forward.
 low=name=='Low';fast=name=='Sprint';skate=name=='Skate'
 stride={'Walk':4.1,'Sprint':5.25,'Low':2.9,'Skate':6}[name]
 dur=.24 if fast else .29 if not low else .39
 if dx:dur=.185
 if skate:dur=.34
 t=(u+.5*(side==1))%1
 swing=max(0,(t-dur)/(1-dur))
 throw=sin(pi*swing)
 # Late reach, short loading response, longer suspension when running
 push=max(0,sin(pi*t/dur)) if t<dur else 0
 reach=.58 if fast else .47 if low else .60
 length=min(reach*2,dur*stride)
 along=length*(.5-min(t/dur,1)+smooth((swing-.205)/.77))
 if skate:along*=.72
 rise=(.34 if fast else .15 if low else .08 if skate else .19)*throw**2
 rise+=max(0,sin(swing*tau))**2*(.37 if fast else .03 if low or skate else .095)
 lead=max(0,sin((swing-.5)*tau))**2
 rise+=lead*(.29 if fast else .04 if low or skate else .075)
 if dx:rise*=.48
 # Ankle in hip space. Shuffle on lateral steps without crossing the knee poles.
 travel=dz*along
 across=side*(.045+.065*low+.085*skate)
 if dx:
  across+=dx*along*.65+side*.196
  travel+=side*dx*.12
 if skate:across+=side*.22*(1-smooth(swing))
 if fast and dz:travel-=.172*dz*throw
 down=(.72 if low else .884 if skate else .926 if fast else .943)-rise-push*(.064 if fast else .053)
 toe=(17 if fast else 10)*smooth((t-.76)/.24)-throw*(42 if fast else 16)
 if t<dur:toe=(17 if fast else 10)*(1-smooth(t/.063))
 if dx:toe*=.3
 if dz<0:toe*=-.25
 leg(side,V((across,-travel,-down)),toe,side*(8+low*6+skate*11)+dx*15)
def leg(side,end,toe,yaw):
 s=str(side)
 # Closed-form two segment IK in armature space. Bound reach and use
 # the knee-forward half plane to avoid twist flips near full extension.
 thigh=V((0,-.055,-.555));shin=V((0,.055,-.526))
 f=end.normalized();l=thigh.length;r=shin.length;d=min(l+r-.003,end.length)
 a=(l*l-r*r+d*d)/(2*d)
 pole=rot(0,0,yaw)@V((0,-1,0))
 knee=f*a+(pole-f*pole.dot(f)).normalized()*sqrt(max(0,l*l-a*a))
 hip=thigh.rotation_difference(knee).to_matrix()
 calf=(hip@shin).rotation_difference(f*d-knee).to_matrix()@hip
 setrot('Hip'+s,hip);setrot('Knee'+s,hip.transposed()@calf)
 setrot('Foot'+s,calf.transposed()@rot(-toe,0,yaw))

def locomotion(name,u,dx,dz):
 t=tau*(u+.036);s=sin(t);c=cos(t)
 fast=name=='Sprint';low=name=='Low';skate=name=='Skate'
 for side in [-1,1]:stride(name,u,side,dx,dz)
 # Lead hip opens against the opposite shoulder. Let the head lag the sternum.
 drive=c*dz+.53*dx*s
 bob=cos(2*t-1)
 lean=6*dx+(3 if low else 6 if fast else 4)*s
 twist=(17 if fast else 9)*drive
 tilt=22 if low else 14 if skate else -8 if fast else -4
 turn('Body',tilt+2*bob,lean,-twist)
 turn('Spine',-5 if low else 3,-lean*.2,1.32*twist)
 turn('Chest',2-3*bob,-lean*.22,.6*twist)
 turn('Neck',-.44*tilt, -lean*.25,-twist*.47)
 turn('Head',-.46*tilt-3+2*sin(2*t),-lean*.25,-twist*.43-29*fast)
 arm=cos(t-.10)*dz+dx*.46*sin(t-.46)
 for side in (-1,1):
  turn('Clavicle'+str(side),0,-side*(2+4*fast)*sin(t-.4),-side*5*arm)
 # Gun arm already has a ninety degree elbow in the rest pose.
 turn('Arm-1',6+arm*(35 if fast else 11 if low else 24),8,4)
 turn('Glove-1',7-10*fast-5*arm,2,5)
 turn('Fist-1',21-13*fast-14*arm,3,6)
 turn('Arm1',-arm*(59 if fast else 22 if low else 44)-4,-8,-4)
 turn('Glove1',(-67-14*arm) if fast else -21 if low else -9-10*arm,-4,-5)
 turn('Fist1',12*fast-5*s,-6,4)

def flight(name,u):
 if name=='Jump':
  w=sin(pi*u);rise=sin(pi*min(1,u*1.65));reach=smooth((u-.6)/.4)
  turn('Body',-7+20*reach, -5*w,17*w)
  turn('Spine',8*w,0,-22*w);turn('Head',-6*reach+7*w)
  turn('Arm1',-38*rise+21*reach,-58*w,-12);turn('Glove1',-40*rise)
  turn('Arm-1',29*rise-12*reach,14*w,7);turn('Glove-1',-12*rise)
  leg(-1,V((-.06,-.12-.25*rise,-.89+.5*w)),8-36*w,-12)
  leg(1,V((.08,.17+.34*rise,-.91+.34*w)),-45*w,8)
 else:
  w=sin(pi*u**.6)**2
  turn('Body',10*(1-u)+23*w,3*w,-11*w);turn('Chest',5*w)
  turn('Head',-23*w);turn('Arm1',-32*w,-34*w);turn('Glove1',-24*w)
  turn('Arm-1',-11-14*w,8*w);turn('Glove-1',12-10*w)
  for side in (-1,1):leg(side,V((side*(.08+.06*w),side*.14*(1-u),-.985+.32*w)),0,side*13)

def bake(name,kind,dx=0,dz=0):
 key='BEN_'+name
 if key in b.data.actions:b.data.actions.remove(b.data.actions[key])
 action=b.data.actions.new(key);action.use_fake_user=True
 rig.animation_data.action=action
 count=32 if kind!='Land' else 12
 joints=[q for q in bones if q.name not in ('Root','Meal','Vintage')]
 prior={};first={}
 for frame in range(count+1):
  for q in bones:q.matrix_basis=Matrix.Identity(4)
  u=frame/count
  if kind in ('Jump','Land'):flight(kind,u)
  else:locomotion(kind,u,dx,dz)
  for q in joints:
   r=q.rotation_quaternion
   if frame==0:first[q.name]=r.copy()
   if frame and prior[q.name].dot(r)<0:r.negate()
   prior[q.name]=r.copy()
   if frame==count and kind not in ('Jump','Land'):assert abs(first[q.name].dot(r))>.99999,(name,q.name)
   q.keyframe_insert('rotation_quaternion',frame=frame+1)
for old in ['SideStep','SideRun']:
 if 'BEN_'+old in b.data.actions:b.data.actions.remove(b.data.actions['BEN_'+old])
for kind in ['Walk','Sprint','Low','Skate']:
 for suffix,x,z in [('',0,1),('Back',0,-1),('Right',-1,0),('Left',1,0)]:bake(kind+suffix,kind,x,z)
for kind in ['Jump','Land']:bake(kind,kind)
rig.animation_data.action=b.data.actions['BEN_Idle'];scene.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_14_Stride.blend'),copy=True)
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
 for k,f,a in [('Walk',1,77),('Walk',6,77),('Sprint',5,77),('WalkBack',7,15),('Skate',8,30),('Sprint',1,77),('Sprint',9,77),('Sprint',16,-70),('Walk',12,35),('SprintRight',3,20),('Sprint',12,175),('Jump',13,30),('Land',6,30)]:
  rig.animation_data.action=b.data.actions['BEN_'+k]
  render('Stride'+k+str(f),a,f,420,520,3.28)
