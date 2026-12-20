"""Blender 5.3 -b -noaudio 12-Warden.blend -P royal_stride.py -- save"""
from pathlib import Path
from math import *
from mathutils import Quaternion as Q, Vector as V, Matrix as M
from mathutils.bvhtree import BVHTree
import bpy as b, sys, struct, numpy as np
root=Path(__file__).resolve().parent
output=root.parents[2]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser/RoyalStride.bytes'
assert Path(b.data.filepath).name=='12-Warden.blend'
rig=b.data.objects['Regalia'];data=rig.data
weapon=b.data.objects['Kingsbane']
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
# No action or animation data is sampled. The bank's joint order is a wire contract.
names="""Root Body Spine Chest Neck Helm Gaze Cape CapeMid CapeEnd Tabard TabardMid TabardEnd""".split()
for side in ('-1','1'):
 names.extend(k+side for k in ('Hip','Knee','Foot','Toe','Clavicle','Guard','Arm','Elbow','Hand'))
 names.extend('Digit'+side+'_'+str(i)+end for i in range(5) for end in ('','Tip'))
names.extend('Mace Bell Impact Visor Eclipse Mantle-1 Infernal-1 Mantle1 Infernal1'.split())
bones={k:data.bones[k] for k in names}
durations=dict(Vigil=144,Crouch=96,Walk=46,Sprint=36,Left=46,Right=46,Retreat=46,Creep=52,
               ShoulderUp=28,ShoulderDown=30,Jump=40,Land=22,JumpCarry=40,LandCarry=22)
clips=list(durations)
bank=bytearray(struct.pack('<ii',len(names),len(clips)))
for k in names:bank+=bytes([len(k)])+k.encode()
rig.animation_data_clear()
rig.animation_data_create()
for action in list(b.data.actions):b.data.actions.remove(action)
def rot(x=0,y=0,z=0):
 return Q(Z,radians(z))@Q(Y,radians(y))@Q(X,radians(x))
def smooth(x):
 x=min(1,max(x,0));return x*x*(3-2*x)
def ease(a,b,x):return smooth((x-a)/(b-a))
def reach(start,goal,length):
 d=goal-start
 return start+d.normalized()*min(length,d.length)
def world(k,q,p):pose[k]=(q,V(p))
def point(k,p):return pose[k][1]+pose[k][0]@(V(p)-bones[k].head_local)
def attach(k,q=Q(),shift=V()):
 parent=bones[k].parent.name
 world(k,pose[parent][0]@q,point(parent,bones[k].head_local)+shift)
def local(k):
 # Rigid world displacements become local keys relative to the rest rig.
 bone=bones[k];q,p=pose[k]
 if bone.parent:
  r,h=pose[bone.parent.name]
  p=r.inverted()@(p-h)+bone.parent.head_local
  q=r.inverted()@q
 basis=bone.matrix_local.to_quaternion()
 return basis.inverted()@q@basis,basis.inverted()@(p-bone.head_local)
def chain(start,mid,a,end,pole):
 d=end-a;n=d.normalized()
 # Bone.vector is relative to its parent, while the target directions
 # are in armature space. Use the actual world-rest displacement.
 u=bones[start].tail_local-bones[start].head_local
 v=bones[mid].tail_local-bones[mid].head_local
 reach=(d.length_squared+u.length_squared-v.length_squared)/(2*d.length)
 elbow=a+n*reach+(pole-n*pole.dot(n)).normalized()*sqrt(max(0,u.length_squared-reach*reach))
 world(start,u.rotation_difference(elbow-a),a)
 # Avoid direct antipodal rest-to-target swings when the forearm
 # crosses horizontal during the transfer. Use the same rest pole.
 r=v.rotation_difference(end-elbow)
 if mid.startswith('Elbow'):
  r=(-Z).rotation_difference(end-elbow)@v.rotation_difference(-Z)
 world(mid,r,elbow)
 return elbow
def solve(clip,t):
 global pose,gripOffset,spacing
 pose={}
 stride=clip in ('Walk','Sprint','Creep','Left','Right','Retreat')
 run=clip=='Sprint';back=clip=='Retreat';sideways=clip in ('Left','Right')
 idle=clip in ('Vigil','Crouch');duck=clip in ('Crouch','Creep')
 air=clip.startswith('Jump');land=clip.startswith('Land')
 lift=clip=='ShoulderUp';lower=clip=='ShoulderDown'
 a=tau*t
 # Asymmetric inhalation and a second, shallower exhale.
 breath=.81*sin(a-.22)+.19*sin(2*a-.36) if idle else 0
 gaze=sin(a-.4)**3 if idle else 0
 turn=ease(.09,.91,t) if lift else 1-ease(.045,.93,t) if lower else float(stride or clip.endswith('Carry'))
 release=ease(.012,.42,t) if lift else 1-ease(.58,.99,t) if lower else turn
 heave=sin(pi*turn)
 pushOff=sin(pi*min(1,t/.21))**2 if air else 0
 tuck=ease(.065,.41,t)*(1-ease(.55,.96,t)) if air else 0
 absorb=ease(0,.22,t)*(1-ease(.27,1,t)) if land else 0
 recoil=ease(.08,.36,t)*(1-ease(.4,.94,t)) if land else 0
 # Weight travels onto the forward leg slightly after heel contact.
 rocking=sin(a+.068) if stride else 0
 drive=cos(a-.23)*(-1 if back else 1) if stride else 0
 beat=(1+cos(2*a-(1.18 if run else .47)))*.5 if stride else 0
 # Sole hits first. Pelvis gives way then the loaded shoulder dips.
 settle=beat**1.65 if stride else 0
 burden=((1+cos(2*a-(1.65 if run else 1.04)))*.5)**2 if stride else 0
 drift=.025*sin(a-.85) if idle else 0
 hips=.018+drift+(.061 if run else .095)*rocking-.048*heave-.046*tuck
 z=1.704-.041*turn-.39*duck+.031*breath-(.107 if run else .091)*settle-.052*heave-.143*tuck-.385*absorb-.082*run+.063*pushOff
 belt=-4*(1-turn)-(16 if run else 10.5)*drive-9*tuck
 lean=6.3-2.85*breath+1.9*turn+19*run+2.7*burden+13*duck+1.25*beat+14*tuck+16*recoil-3.1*heave-4*pushOff
 yaw=-6*(1-turn)+(7.6 if run else 5.5)*drive+3*gaze-8*heave-9*tuck
 world('Root',Q(),V())
 world('Body',rot(0,2.2*rocking,belt),(hips,.058*duck+.102*absorb,z))
 attach('Spine',rot(.46*lean,-1.2*rocking,.47*(yaw-belt)))
 attach('Chest',rot(.54*lean,-2.7*turn-2.4*rocking-2*burden,.53*(yaw-belt)),V((0,-.033,.046))*breath)
 attach('Neck',rot(-.39*lean,0,-.31*yaw))
 attach('Helm',rot(-.49*lean+5*recoil-2*tuck,1.2*gaze,7*gaze-.59*yaw))
 attach('Gaze');attach('Eclipse',rot(0,2*rocking))
 for i,k in enumerate(('Cape','CapeMid','CapeEnd')):
  ripple=sin(2*a-.83*i)*turn if stride else breath
  attach(k,rot((-.74*lean+11*turn if i==0 else 4*turn)+7*tuck+2*ripple+4*absorb,rocking,-.22*yaw))
 for i,k in enumerate(('Tabard','TabardMid','TabardEnd')):
  attach(k,rot((-11*turn-13*tuck-8*absorb if i==0 else -2*turn),rocking))
 for side in (-1,1):
  tag=str(side)
  attach('Clavicle'+tag,rot(0,side*.7*breath))
  attach('Guard'+tag,rot(-5*turn,side*(2*beat+3*heave)))
  attach('Mantle'+tag,rot(0,side*(3*rocking+4*tuck)));attach('Infernal'+tag)
  ankle=V((side*(.39+.063*duck),-side*.144,.18));toe=0
  if stride:
   f=(t+(.5 if side<0 else 0))%1
   stance=.36 if run else .515
   length=5.68 if run else 2.72 if duck else 3.46
   push=31 if run else 16;heel=-11 if run else -10
   foot=f/stance;fly=max(0,(f-stance)/(1-stance))
   # Stationary sole, ball release, trailing ankle and soft return.
   path=length*(stance*.5-f)
   toe=heel*(1-ease(0,.22,foot))+push*ease(.64,1,foot)
   if fly:
    path=length*(stance*(smooth(fly)-.5)-(1-stance)*sin(tau*fly)/(tau*(1+6*sin(pi*fly))))
    toe=push+(heel-push)*ease(.15,.84,fly)+5*sin(pi*min(1,fly/.45))**2
   ankle.x=side*(.31 if run else .293)
   if sideways:
    lateral=1 if clip=='Left' else -1
    ankle.x=side*max(.204,side*(ankle.x+lateral*path))
    ankle.y=-side*lateral*.19;toe=0
   else:
    ankle.y=path if back else .054-path
    if back:toe*=-.6
   pivot=V((0,-.51 if toe>=0 else .18,-.18))
   ankle+=pivot-rot(toe)@pivot
   ankle.z+=(.49 if run else .139)*sin(pi*fly)**2
  elif air:
   # One boot folds beneath the hip while its mate reaches for the ground.
   knee=ease(0,.35 if side==1 else .52,t)*(1-ease(.47 if side==1 else .65,.98,t))
   ankle+=V((side*.089,-.386 if side==1 else .746,.805 if side==1 else .511))*knee
   ankle+=V((0,.15,.084))*pushOff
   toe=(11 if side==1 else 43)*knee+16*pushOff
  h=point('Body',bones['Hip'+tag].head_local)
  h.z=min(h.z,ankle.z+sqrt(1.597**2-(ankle.xy-h.xy).length_squared))
  chain('Hip'+tag,'Knee'+tag,h,ankle,V((side*(.12 if stride else .22),-1,0)))
  world('Foot'+tag,rot(toe,0,side*(5 if stride else 10)),ankle)
  attach('Toe'+tag)
 # Establish the weapon from its grip and direction before bending either arm.
 lag=sin(a-.91)+sin(.91) if idle else 0
 follow=sin(a-1.43)+sin(1.43) if idle else 0
 floatUp=sin(pi*t)**2 if air else 0
 rest=V((-.672+.019*lag,-.73-.028*lag-.058*tuck,1.711+.046*lag-.33*duck-.21*absorb+.12*floatUp))
 swing=sin(a-.31) if stride else 0
 elevation=(21.4 if run else 18.35)+(.84*sin(2*a-.47) if stride else 0)+2.35*tuck-1.25*recoil
 azimuth=(-34 if run else -78)+2.45*swing-3*tuck
 direction=rot(0,elevation-90,azimuth)@Z
 saddle=pose['Guard-1'][1]-.096*X
 seat=saddle+(Z-direction*direction.z).normalized()*(.464 if run or duck else .485)-.078*X-direction*(.969+.02*swing)
 if run:
  # Bring the shaft across the chest and keep both wrists on the same axis.
  normal=V((-.18,-.55,.39))
  normal=(normal-direction*normal.dot(direction)).normalized()
  seat=pose['Guard-1'][1]+normal*.57-direction*(.57+.04*swing)
 grip=rest.lerp(seat,turn)+Z*heave*(.273 if lift else .259)
 base=-19+2.04*follow+6*duck+11*floatUp+4*absorb
 angle=base+(elevation-base)*turn+(26 if lift else 29)*heave
 az=-5+lag*.9+5*tuck
 shaft=rot(0,angle-90,az+(azimuth-az)*turn)
 axis=shaft@Z
 gripOffset=-.226*turn
 shoulders={k:point('Clavicle'+k,bones['Arm'+k].head_local) for k in ('-1','1')}
 if run:release=0
 spacing=.54 if run else 1.17
 for _ in range(8):
  if not release:grip=reach(shoulders['1'],grip-spacing*axis,1.212)+spacing*axis
  grip=reach(shoulders['-1'],grip,1.212)
 world('Mace',shaft,grip-axis*gripOffset);attach('Bell');attach('Impact')
 world('Visor',pose['Body'][0]@rot(-21+6*rocking,-14,4*drive),point('Body',(1.14+.065*sideways,-.162+.054*rocking,1.38+.034*beat)))
 for side in (-1,1):
  tag=str(side)
  h=shoulders[tag];free=release if side==1 else 0
  delay=cos(a-.72)*(-1 if back else 1) if stride else 0
  loose=point('Chest',(1.12+.044*delay+.18*tuck,-.424+(.436 if run else .346)*drive-.26*tuck,1.934+.089*delay**2-.125*delay+.32*tuck+.08*absorb))
  palm=grip if side<0 else reach(h,(grip-axis*spacing).lerp(loose,free),1.212)
  elbow=chain('Arm'+tag,'Elbow'+tag,h,palm,V((side*.86,.55,-.99)))
  fore=(elbow-palm).normalized()
  across=fore.cross(axis).normalized()
  wrist=M((across,axis.cross(across),axis)).transposed().to_quaternion()
  if free:
   openX=fore.cross(Y-.14*X).normalized()
   wrist=wrist.slerp(M((openX,fore,openX.cross(fore))).transposed().to_quaternion(),free)
  world('Hand'+tag,wrist,palm)
  for i in range(5):
   digit='Digit'+tag+'_'+str(i)
   attach(digit,rot(0,0,-free*(16+i+4*tuck)))
   attach(digit+'Tip',rot(0,0,free*3))
s=b.context.scene
def region(ob,name):
 g=ob.vertex_groups[name].index
 ids={v.index for v in ob.data.vertices if any(w.group==g for w in v.groups)}
 faces=[list(p.vertices) for p in ob.data.polygons if all(i in ids for i in p.vertices)]
 idx,flat=np.unique([i for p in faces for i in p],return_inverse=True)
 polys=[];n=0
 for p in faces:polys.append(flat[n:n+len(p)].tolist());n+=len(p)
 def evaluate():
  m=ob.evaluated_get(b.context.evaluated_depsgraph_get()).data
  a=np.empty(len(m.vertices)*3,'f');m.vertices.foreach_get('co',a)
  return BVHTree.FromPolygons(a.reshape(-1,3)[idx].tolist(),polys)
 return evaluate
guard=region(b.data.objects['Crick'],'Guard-1')
haft=region(weapon,'Mace')
bell=region(weapon,"Bell")
helmet=region(b.data.objects['Crick'],'Helm')
bad=0
for clip in (['Walk','Sprint'] if 'probe' in sys.argv else clips):
 count=durations[clip]
 key='Crick_'+clip
 if key in b.data.actions:b.data.actions.remove(b.data.actions[key])
 act=b.data.actions.new(key);act.use_fake_user=True;rig.animation_data.action=act
 frames=[];angles=[];errors=[];collisions=[]
 for i in range(count+1):
  solve(clip,i/count)
  frame=[]
  for k in names:
   r=pose[k][0];frame.append((*pose[k][1],r.x,r.y,r.z,r.w))
   p=rig.pose.bones[k]
   r,d=local(k)
   if p.rotation_quaternion.dot(r)<0:r.negate()
   p.rotation_mode='QUATERNION';p.rotation_quaternion=r;p.location=d
   for prop in ('rotation_quaternion','location'):p.keyframe_insert(data_path=prop,frame=i+1,group=k)
  for suffix in ('1','-1'):
   for start,end in (('Hip','Knee'),('Knee','Foot'),('Arm','Elbow'),('Elbow','Hand')):
    k=start+suffix
    assert (point(k,bones[k].tail_local)-pose[end+suffix][1]).length<.0001,(clip,i,k)
  frames.append(frame)
  shaft=pose['Mace'][0]@Z
  angles.append(degrees(asin(shaft.z)))
  assert (pose['Hand-1'][1]-point('Mace',V())-shaft*gripOffset).length<.0001
  if clip=='Sprint':
   assert (pose['Hand1'][1]-pose['Hand-1'][1]+shaft*spacing).length<.0002
 arr=np.array(frames,dtype='<f4')
 assert np.isfinite(arr).all()
 if not clip.startswith(('Shoulder','Jump','Land')):
  assert np.max(np.abs(arr[0,:,:3]-arr[-1,:,:3]))<.0001
  if clip not in ('Vigil','Crouch'):assert min(angles)>=15 and max(angles)<=25
 for i,frame in enumerate(arr):
  s.frame_set(i+1)
  errors.append(max((rig.pose.bones[k].head-V(p[:3])).length for k,p in zip(names,frame)))
  surface=guard()
  if (clip=='Sprint' and helmet().overlap(haft())) or surface.overlap(haft()) or surface.overlap(bell()):collisions.append(i)
 print(clip,len(frames),round(min(angles),2),round(max(angles),2),'err',max(errors),'overlap',collisions,flush=True)
 assert max(errors)<.0001
 bad+=len(collisions)
 bank+=bytes([len(clip)])+clip.encode()+struct.pack('<i',len(arr))+arr.tobytes()
assert bad==0,bad
if 'save' in sys.argv and 'probe' not in sys.argv:
 rig.animation_data.action=b.data.actions['Crick_Walk'];s.frame_set(1)
 b.context.preferences.filepaths.save_version=0
 b.ops.wm.save_as_mainfile(filepath=str(root/'RoyalStride.blend'))
 output.write_bytes(bank)
 print(output,len(bank))
