"""Re-solve the alternating cuts, Fault, Ascend and Guard on 11-Warden.blend. Run Blender -b ../11-Warden.blend -P bake.py -- save."""
from pathlib import Path
from math import *
from mathutils import Quaternion as Q, Vector as V, Matrix as M
import bpy as b, sys, json, struct, io, numpy as np
out=Path(__file__).resolve().parent
root=out.parent
s=b.context.scene
rig=b.data.objects['Regalia']
data=rig.data
weapon=b.data.objects['Kingsbane']
verts=[v.co for v in weapon.data.vertices]
groups={('Bell',1):[v.index for v in weapon.data.vertices if weapon.vertex_groups[v.groups[0].group].name=='Bell']}
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
changes=dict(SweepL=80,SweepR=80,Fault=40,Ascend=40,Guard=24)
src=(root/'RoyalWardenMotion.bytes').read_bytes()
stream=io.BytesIO(src)
def integer():return struct.unpack('<i',stream.read(4))[0]
def label():return stream.read(stream.read(1)[0]).decode()
nj,nc=integer(),integer()
names=[label() for _ in range(nj)]
bones={k:(j.head_local,j.tail_local,j.parent.name if j.parent else None) for k,j in data.bones.items() if k in names}
assert len(bones)==nj==60 and nc==26
bank=bytearray(src[:stream.tell()])
old={}
for i in range(nc):
 clip=label();frames=integer()
 old[clip]=np.frombuffer(stream.read(nj*frames*28),dtype='<f4').reshape(frames,nj,7)
assert stream.tell()==len(src)
old["Guard"]=None
struct.pack_into("<i",bank,4,len(old))

# Only bind-space math is shared with the studio rig. No existing take is
# sampled, retimed, blended into a pose or used as a source of keys.
geometry=(root/'royal_motion.py').read_text()
exec(geometry[:geometry.index('def solve(')])
exec(geometry[geometry.index('def local('):geometry.index('def show(')])

def curve(x,keys):
 # Shape-preserving cubic tangents, one set for each animator channel.
 times=np.asarray([row[0] for row in keys])
 values=np.asarray([row[1:] for row in keys])
 i=int(np.clip(np.searchsorted(times,x)-1,0,len(keys)-2))
 dt=times[i+1]-times[i]
 u=(x-times[i])/dt
 slopes=np.diff(values,axis=0)/np.diff(times)[:,None]
 def tangent(k):
  if k==0 or k==len(keys)-1:return 0
  a,b=slopes[k-1:k+1]
  return np.divide(2*a*b,a+b,where=a*b>0,out=np.zeros_like(a))
 return (values[i]+(values[i+1]-values[i])*u*u*(3-2*u)+
         dt*u*(1-u)*((1-u)*tangent(i)-u*tangent(i+1)))

# Shoulder yaw trails the hips on entry. The weight settles after contact.
# azimuth, elevation, hips XYZ, pitch, chest yaw, reach, hand height,
# trailing heel, pelvis yaw, ribcage roll, lead grip station, hand spacing.
READY=(-5,-19,.036,0,1.725,6,-6,0,2.26,0,0,0,0,1.17)
LOAD=(-54,0,-.271,-.067,1.452,16,-47,.928,2.405,0,-32,-6,-.431,.891)
CATCH=(167,0,.286,-.093,1.467,17,143,1,2.45,18,65,5,-.511,.792)
left=[
 (0,*READY),
 (.075,-18,-15,-.048,.083,1.52,19,-18,.38,2.21,0,-12,-2,-.124,1.081),
 (.175,*LOAD),
 (.255,-49,0,-.219,-.025,1.534,9,-36,.91,2.61,0,-3,-8,-.532,.84),
 (.33,-21,0,-.076,-.143,1.502,14,-11,1,2.537,2,12,-7,-.655,.714),
 (.39,19,0,.078,-.227,1.466,17,22,1,2.493,7,26,-5,-.656,.661),
 (.45,66,-3,.173,-.283,1.463,21,53,1,2.508,15,39,-1,-.552,.638),
 (.507,121,0,.266,-.245,1.401,25,95,1,2.639,22,57,5,-.641,.594),
 (.572,159,0,.326,-.185,1.383,21,132,1,2.581,24,63,7,-.699,.601),
 (.65,*CATCH),(.675,*CATCH),
 (.791,96,5,.126,-.118,1.588,15,76,1,2.436,11,29,4,-.599,.741),
 (.916,6,-12,.054,-.029,1.57,11,3,.46,2.286,0,1,1,-.244,.99),(1,*READY)]
right=[
 (0,*READY),(.084,41,11,.072,-.108,1.561,11,31,.78,2.364,6,16,0,-.521,.798),
 (.20,*CATCH),(.225,*CATCH),
 (.288,165,0,.257,-.087,1.546,8,138,1,2.569,12,36,7,-.535,.746),
 (.355,142,0,.142,-.145,1.491,13,117,1,2.469,2,23,6,-.698,.637),
 (.404,111,-6,-.032,-.192,1.481,19,84,1,2.478,0,9,4,-.687,.627),
 (.45,71,-10,-.118,-.243,1.397,21,46,1,2.364,0,-6,1,-.523,.671),
 (.519,9,-11,-.206,-.226,1.368,24,-1,1,2.551,0,-23,-5,-.633,.627),
 (.593,-35,0,-.316,-.113,1.409,22,-27,1,2.514,0,-29,-8,-.706,.635),
 (.673,-52,0,-.303,-.068,1.425,17,-46,.98,2.494,0,-26,-6,-.598,.727),
 (.725,*LOAD),(.855,-34,2,-.069,.043,1.59,12,-23,.61,2.284,0,-9,-4,-.243,1.025),(1,*READY)]
# Each step is an airborne transfer between two fixed sole locations.
# At the strike the new supporting foot has already taken the load.
def stepPhase(t,clip,side):
 if clip=='SweepL':
  return weight(t,.193,.374,.734,.928) if side>0 else weight(t,0,.148,.405,.596)
 return weight(t,.01,.181,.424,.619) if side>0 else weight(t,.239,.398,.754,.959)


# Fault: independent weight transfer. The shoulder leads the hands down.
# hip X/Y/Z, pitch, twist, shoulder reach, spine share, stride, back heel
base=(.036,0,1.725,6,-6,0,.51,0,0)
faultBody=[
 (0,*base),(.105,-.068,.057,1.573,15,-15,0,.56,0,0),
 (.229,-.041,-.008,1.66,1,-2,0,.55,0,0),
 (.34,-.001,-.024,1.707,-17,-4,.04,.54,0,0),
 (.403,-.012,-.051,1.684,-21,-8,.33,.57,.016,.034),
 (.458,-.065,-.155,1.551,-7,-7,.952,.61,.293,.381),
 (.50,-.067,-.299,1.392,23,-2,1.53,.689,.686,.78),
 (.55,-.082,-.419,1.268,62,6,1.078,.783,.991,.98),
 (.60,-.054,-.492,1.107,82,13,1,.835,1,1),
 (.638,.002,-.482,1.036,85,14,1,.821,1,1),
 (.693,-.012,-.474,1.072,83,14,1,.82,1,1),
 (.725,-.03,-.475,1.107,81,14,1,.812,1,1),
 (.783,-.062,-.19,1.312,49,3,1,.659,.971,.862),
 (.848,-.085,.088,1.49,22,8,.723,.532,.554,.461),
 (.937,.01,.036,1.634,10,-11,.013,.51,.013,.027),(1,*base)]
# yaw, elevation, palm XYZ, shaft station, distance between palms
rest=(-5,-19,-.672,-.73,1.711,0,1.17)
socket=(90,0,-.05,-1.985,.618,-.998,.497)
faultHaft=[
 (0,*rest),(.106,-17,-19,-.749,-.722,1.577,-.058,1.16),
 (.20,-8,15,-.6,-.739,2.307,-.18,.916),
 (.261,20,57,-.36,-.832,3.061,-.412,.613),
 (.316,66,113,-.271,-.752,3.59,-.655,.509),
 (.384,94,146,-.22,-.595,3.787,-.831,.497),
 (.418,105,137,-.215,-.666,3.676,-.913,.497),
 (.45,97,102,-.236,-.978,3.621,-.943,.497),
 (.475,84,68,-.265,-1.32,3.032,-.978,.497),
 (.50,80,34,-.225,-1.76,2.276,-.998,.497),
 (.546,85,4,-.224,-2.067,1.21,-.998,.497),
 (.60,*socket),(.725,*socket),
 (.765,84,-5,-.186,-1.61,1.133,-.967,.511),
 (.819,54,10,-.274,-1.452,1.891,-.753,.542),
 (.872,14,16,-.409,-1.216,2.074,-.368,.818),
 (.95,-7,-16,-.69,-.786,1.693,-.071,1.088),(1,*rest)]
# R. Lower the weight to the opposite hip, raise both gauntlets diagonally,
# hold the crown high through transformation, follow through with the hips.
ascendBody=[
 (0,*base),(.167,-.134,.083,1.481,17,-25,.19,.62,0,0),
 (.323,.039,-.108,1.595,11,20,.88,.54,0,0),
 (.544,.102,-.04,1.725,-14,31,.79,.49,0,0),
 (.686,.084,-.032,1.732,-18,29,.64,.49,0,0),
 (.862,-.061,-.011,1.559,14,2,.4,.59,0,0),(1,*base)]
ascendHaft=[
 (0,*rest),(.162,-23,-15,-.753,-.752,1.457,-.216,.948),
 (.295,15,14,-.314,-1.233,2.05,-.401,.713),
 (.431,34,49,-.19,-1.239,3.263,-.504,.664),
 (.585,42,68,-.132,-1.065,3.76,-.588,.63),
 (.667,39,73,-.141,-.919,3.777,-.561,.612),
 (.807,21,28,-.286,-1.291,2.661,-.226,.734),
 (.923,-12,-15,-.584,-.823,1.687,-.058,1.096),(1,*rest)]

guardBody=[(0,*base),(.35,-.074,.029,1.473,19,-11,.469,.58,.112,0),
 (.78,.062,-.117,1.244,26,8,.853,.53,.34,0),(1,.077,-.114,1.301,23,6,.82,.53,.34,0)]
guardHaft=[(0,*rest),(.327,-9,-12,-.702,-.89,1.602,-.098,1.014),
 (.774,6,10,-.478,-1.523,1.994,.203,.904),(1,5,8,-.48,-1.457,1.942,.194,.934)]

divine="divine" in sys.argv
actionNames={"SweepL":"DivineL","SweepR":"DivineR","Fault":"DivineQ"} if divine else {}
if divine:
 changes={k:changes[k] for k in actionNames}
 exec((out/"divine.py").read_text())
 struct.pack_into("<i",bank,4,len(changes))
alternate=False
def solve(clip,t):
 global pose
 pose={}
 lean=0
 sweep=clip in ('SweepL','SweepR')
 if sweep:
  az,el,x,y,z,pitch,yaw,reach,high,heel,roll,lean,station,gap=curve(t,left if clip=='SweepL' else right)
  if alternate:
   power=weight(t,.249,.372,.49,.612)
   sign=1 if clip=="SweepL" else -1
   roll+=4.2*sign*power
   lean-=1.2*sign*power
   x+=.036*sign*power
   z-=.046*power
   pitch+=1.1*power
   station-=.046*power
   gap+=.044*power
   az+=sign*4.5*power*(.45-t)*6
  # Commit the shoulder before impact and let the chin follow the cut.
  sign=1 if clip=='SweepL' else -1
  drive=weight(t,.28,.423,.44,.545) if sign>0 else weight(t,.304,.458,.501,.621)
  az-=sign*drive*(3 if sign>0 else 0)
  yaw+=sign*drive*(6 if sign>0 else 14)
  roll+=sign*drive*7
  pitch+=drive*8
  lean+=sign*drive*9
  z-=.044*drive
  split=.55;stride=brace=0
  lag=heel/22
  mantle=6*lag
 else:
  body,weapon={'Fault':(faultBody,faultHaft),'Ascend':(ascendBody,ascendHaft),'Guard':(guardBody,guardHaft)}[clip]
  x,y,z,pitch,yaw,reach,split,stride,brace=curve(t,body)
  az,el,gx,gy,gz,station,gap=curve(t,weapon)
  # Guide the counterweight outside the breastplate and the left shoulder.
  if clip=="Fault":gy-=.131*weight(t,.761,.795,.803,.838)

  grip=V((gx,gy,gz))
  heel=36*brace
  roll=.28*(yaw+6)
  lag=brace
  mantle=13*brace+9*min(0,pitch/20)
 world('Root',Q(),V())
 world('Body',rot(0,0,roll),(x,y,z))
 child('Spine',rot(split*pitch,.58*lean,(yaw-roll)*.43))
 child('Chest',rot((1-split)*pitch,.42*lean,(yaw-roll)*.57))
 lead=0
 if sweep:
  # Track the bell with the eyes through a fraction of its arc.
  lead=(yaw+6)*.26+sign*drive*14
 child('Neck',rot(-.397*pitch,0,-yaw*.278+.42*lead))
 child('Helm',rot(-.356*pitch+9*brace,0,-yaw*.559+.58*lead))
 child('Gaze');child('Eclipse',rot(0,8*lag))
 for i,k in enumerate(('Cape','CapeMid','CapeEnd')):
  bow=(-.686*pitch+mantle if i==0 else 7*brace)
  if clip=='Fault':bow+=9*weight(t,.436+i*.052,.582+i*.053,.701+i*.043,.951+i*.016)
  child(k,rot(bow+2*sin(3*lag-.66*i),-2*lag,-yaw*(.35 if i==0 else .189)))
 for i,k in enumerate(('Tabard','TabardMid','TabardEnd')):
  child(k,rot(-16*brace if i==0 else -3*brace,0,-2*lag))
 for side in (-1,1):
  tag=str(side);k='Clavicle'+tag
  child(k)
  r,o=pose[k]
  if clip=="Ascend" and side<0:o+=V((-.06,.13,0))*weight(t,.296,.341,.356,.402)
  pose[k]=r,o+pose['Chest'][0]@V((-.056*side,-.247,0))*reach
  child('Guard'+tag,rot(4*brace+min(0,pitch)*.72,side*11*min(1,reach)))
  if sweep and side>0:
   # Lift the shoulder bell as the short end of the mace passes underneath.
   q,d=pose["Guard1"]
   pose["Guard1"]=q,d+pose["Chest"][0]@V((.025,.138+.095*drive,.168+.105*drive+.096*max(0,min(1,(yaw-118)/25))))*reach
  child('Mantle'+tag,rot(0,side*3.6*lag))
  child('Infernal'+tag)
  ankle=V((side*.425,-side*.121,.18))
  toe=0
  if side<0:
   toe=heel*(1-stepPhase(t,clip,side)) if sweep else heel
   pivot=V((0,-.55,-.171))
   ankle+=rot(0,0,-12)@(pivot-rot(toe)@pivot)
   ankle.y+=.286*brace
   ankle.z+=.091*sin(pi*brace)**2
  else:
   ankle.y-=.843*stride
   ankle.z+=.14*sin(pi*stride)**2
  if sweep:
   f=stepPhase(t,clip,side)
   ankle.x+=side*(.187 if divine else .153)*f
   ankle.y-=(.402 if side>0 else .597)*f*(1.105 if divine else 1)
   ankle.z+=(.209 if divine else .147)*sin(pi*f)**2
   if side>0:
    toe=13*max(0,-roll/24)*(1-f)
    pivot=V((0,-.55,-.171))
    ankle+=rot(0,0,12)@(pivot-rot(toe)@pivot)
  hip='Hip'+tag
  ik(hip,'Knee'+tag,point('Body',bones[hip][0]),ankle,V((side*.26,-1,0)))
  world('Foot'+tag,rot(toe,0,12*side),ankle);child('Toe'+tag)
 if sweep:
  grip=V(rest[2:5]).lerp(point('Chest',(-.24,-1.35,high)),reach)
  # A shallow cutting plane keeps the bell below the chest despite the deep weight shift.
  if clip=="SweepL":
   h=curve(t,[(0,1.125),(.175,1.86),(.273,1.895),(.45,1.646),(.566,1.28),(.65,1.167),(.675,1.167),(.827,1.414),(1,1.125)])[0]
  else:
   h=curve(t,[(0,1.125),(.20,1.167),(.225,1.167),(.31,1.118),(.45,1.304),(.635,1.793),(.725,1.86),(1,1.125)])[0]
  if alternate:
   h+=.054*power
   grip.y-=.04*power
  grip.z+=(1.798+.081*lean/8-grip.z)*reach
  el=degrees(asin((h-grip.z)/(1.8-station)))

 turn=rot(0,el-90,az)
 axis=turn@Z
 support=-float((head@np.array(turn.to_matrix()[2])).min())+station*axis.z
 grip.z=max(support,grip.z)
 if clip=='Fault' and .60<=t<=.725:grip.z=support
 h0,h1=(point('Clavicle'+s,bones['Arm'+s][0]) for s in ('-1','1'))
 for _ in range(24):
  grip=limit(h1,grip-axis*gap,1.215)+axis*gap
  grip=limit(h0,grip,1.215)
 world('Mace',turn,grip-axis*station);child('Bell');child('Impact')
 flare=max(0,(point('Hip1',(.313,0,1.155))-point('Body',(.313,0,1.155))).x-.063)
 bowl=point('Body',(1.079+flare+.157*brace+.149*min(1,max(0,-yaw-6)/23),-.204-.055*brace,1.37))
 world('Visor',pose['Body'][0]@rot(-22+12*brace,-13,2),bowl)
 for side in (-1,1):
  suffix=str(side)
  palm=grip if side<0 else grip-axis*gap
  key=clip,round(t*changes[clip]),suffix
  pole=poles.get(key,V((.95*side,.438,-.936)))
  mid=ik('Arm'+suffix,'Elbow'+suffix,h0 if side<0 else h1,palm,pole)
  across=(mid-palm).cross(axis).normalized()
  wrist=M((across,axis.cross(across),axis)).transposed().to_quaternion()
  world('Hand'+suffix,wrist@twists.get(key,Q()),palm)
  for i in range(5):
   k='Digit'+suffix+'_'+str(i)
   give=0
   if sweep and side>0:
    give=weight(t,.593,.647,.68,.769) if clip=="SweepL" else weight(t,.1,.196,.233,.305)
    give+=weight(t,.103,.17,.182,.264) if clip=="SweepL" else weight(t,.65,.72,.733,.819)
   child(k,rot(0,0,-give*(5 if i<2 else 12)));child(k+'Tip')
 return pose

# Plan elbow swivel and smooth roll about the rigid grip axis.
durations=changes;twists={}
swivel=(root/'royal_swivel.py').read_text()
exec(swivel[:swivel.index('for c in (')])
exec(swivel[swivel.index('def soften('):swivel.rindex('for c in (')])
for clip,n in changes.items():
 planSwivel(clip,n)
 soften(clip,n)

for side in ("1","-1"):
 for clip,i,take,jobs in [("SweepL",52,"SweepR",[16,17,18]),("SweepL",14,"SweepR",[58])]:
  if i==52:
   for j in (53,54):
    twists[clip,j,side]=twists[clip,i,side]
    poles[clip,j,side]=poles[clip,i,side]
  for j in jobs:
   poles[take,j,side]=poles[clip,i,side]
   twists[take,j,side]=twists.get((clip,i,side),Q())
alternate="variation" in sys.argv
if alternate:
 changes={"SweepL":80,"SweepR":80}
 actionNames={k:actionNames.get(k,k)+"2" for k in changes}
 struct.pack_into("<i",bank,4,2)
new={}
save='save' in sys.argv
for clip,count in changes.items():
 frames=[]
 if save:
  act=b.data.actions.get('Crick_'+actionNames.get(clip,clip))
  if act:b.data.actions.remove(act)
  act=b.data.actions.new('Crick_'+actionNames.get(clip,clip));act.use_fake_user=True;rig.animation_data.action=act
 for i in range(count+1):
  solve(clip,i/count)
  frame=[]
  for k in names:
   r=pose[k][0]
   frame.append((*point(k,bones[k][0]),r.x,r.y,r.z,r.w))
   if save:
    p=rig.pose.bones[k]
    r,d=local(k)
    if p.rotation_quaternion.dot(r)<0:r.negate()
    p.rotation_mode='QUATERNION';p.rotation_quaternion=r;p.location=d
    for prop in ('rotation_quaternion','location'):
     p.keyframe_insert(data_path=prop,frame=i+1,group=k)
  frames.append(frame)
 new[clip]=np.array(frames,dtype='<f4')
for clip,a in old.items():
 if (divine or alternate) and clip not in changes:continue
 frames=new.get(clip,a)
 clip=actionNames.get(clip,clip)
 bank+=bytes([len(clip)])+clip.encode()+struct.pack('<i',len(frames))+frames.tobytes()
prefix='RoyalDivine' if divine else 'RoyalMotion'
if alternate:prefix+='Pair'
(out/(prefix+'.bytes')).write_bytes(bank)
if save:
 err=0
 for clip,arr in new.items():
  rig.animation_data.action=b.data.actions['Crick_'+actionNames.get(clip,clip)]
  for i,frame in enumerate(arr):
   s.frame_set(i+1)
   for k,p in zip(names,frame):
    err=max(err,(rig.pose.bones[k].head-V(p[:3])).length)
 print('Bake max position error',err)
 assert err<.0001
 rig.animation_data.action=b.data.actions['Crick_'+actionNames.get('SweepL','SweepL')];s.frame_set(37)
 b.context.preferences.filepaths.save_version=0
 b.ops.wm.save_as_mainfile(filepath=str(out/(prefix+'.blend' if alternate else 'RoyalDivine.blend' if divine else 'RoyalChain.blend')))
def sample(arr,t):
 p=t*(len(arr)-1);i=int(p)
 return arr[i,:]*(1-p+i)+arr[i+1,:]*(p-i)
def report(bank):
 details={}
 for clip in changes:
  frames=bank[clip]
  if frames is None:continue
  heel=0;when=None;clearance=999;above=0;minZ=100
  for i,frame in enumerate(frames):
   def loc(k):return V(frame[names.index(k),:3])
   def quat(k):return Q(frame[names.index(k),[6,3,4,5]])
   for side in ('1','-1'):
    angle=degrees((quat('Hand'+side)@Y).angle(loc('Elbow'+side)-loc('Hand'+side)))
    if bank is new and angle>46:print("angle",clip,i,side,round(angle,1))
    if angle>heel:heel=angle;when=(i,side)
   for z in [2.,2.27,2.54,2.78]:
    chest=loc('Chest')+quat('Chest')@(V((0,0,z))-bones['Chest'][0])
    delta=chest-loc('Mace');axis=quat('Mace')@Z
    gap=(delta-axis*max(-1.65,min(1.5,delta.dot(axis)))).length

    clearance=min(clearance,gap)
   heights=head@np.array(quat('Mace').to_matrix()[2])+loc('Mace').z
   minZ=min(minZ,float(heights.min()));above=max(above,float(heights.max()))
  if bank is new:
   for tag in ("-1","1"):
    d=np.linalg.norm(frames[:,names.index("Hip"+tag),:3]-frames[:,names.index("Knee"+tag),:3],axis=1)
    if d.max()>.817:print("leg",clip,tag,d.argmax(),d.max())
   print(clip, "Bell",np.round(frames[:,names.index("Bell"),:3].min(0),2),np.round(frames[:,names.index("Bell"),:3].max(0),2),"Knee",np.round(frames[:,names.index("Knee-1"),2].min(),2))
  details[clip]=dict(heel=round(heel,3),when=when,chestGap=round(clearance,3),floor=round(minZ,4),highest=round(above,3),hit=np.round(sample(frames,.45 if clip.startswith('Sweep') else .6)[names.index('Bell'),:3].astype(float),3).tolist())
 for c1,t1,c2,t2 in [('SweepL',.655,'SweepR',.206),('SweepR',.725,'SweepL',.175)]:
  f=sample(bank[c1],t1);g=sample(bank[c2],t2);d=np.linalg.norm(f[:,:3]-g[:,:3],axis=1)
  details[c1+'->'+c2]=dict(bell=float(d[names.index('Bell')]),max=float(d.max()),bone=names[d.argmax()])
 if bank is new:print(details,flush=True)
 return details
(out/(prefix+'_audit.json' if alternate else 'divine_audit.json' if divine else 'audit.json')).write_text(json.dumps(dict(before=report(old),after=report(new)),indent=2))









































